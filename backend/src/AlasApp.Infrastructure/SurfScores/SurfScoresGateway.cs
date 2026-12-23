using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.AdminSettings;
using AlasApp.Application.Rankings;
using AlasApp.Application.Rankings.Models;
using AlasApp.Domain.Entities;
using AlasApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AlasApp.Infrastructure.SurfScores;

public sealed class SurfScoresGateway(
    AlasAppDbContext dbContext,
    IAdminSettingsRepository settingsRepository) : ISurfScoresGateway
{
    public async Task<IReadOnlyCollection<SurfScoresRankingSnapshotDto>> BuildCircuitRankingCacheAsync(
        Guid circuitId,
        CancellationToken cancellationToken)
    {
        var settingsJson = await settingsRepository.GetJsonAsync(AdminSettingsDefaults.SettingsKey, cancellationToken);
        var settings = AdminSettingsSerializer.DeserializeOrDefault(settingsJson);
        var bestResultsCount = settings.Ranking.BestResultsCount;

        var rawEventRows = await dbContext.EventResults
            .AsNoTracking()
            .Where(x => x.Event != null && x.Event.CircuitId == circuitId)
            .Select(x => new
            {
                x.CategoryId,
                CategoryName = x.Category != null ? x.Category.Nombre : string.Empty,
                BestResultsCount = x.Category != null ? x.Category.BestResultsCount : bestResultsCount,
                EventId = x.EventId,
                EventYear = x.Event != null ? x.Event.FechaInicio.Year : 0,
                EventDate = x.Event != null ? x.Event.FechaInicio : default,
                EventName = x.Event != null ? x.Event.Nombre : string.Empty,
                EventCity = x.Event != null ? x.Event.Ciudad : string.Empty,
                EventCountry = x.Event != null ? x.Event.Pais : string.Empty,
                x.CompetitorId,
                CompetitorName = x.Competitor != null ? x.Competitor.Nombre + " " + x.Competitor.Apellido : string.Empty,
                Country = x.Competitor != null ? x.Competitor.Pais : string.Empty,
                Points = x.Event != null ? x.Event.ApplyRankingBonus(x.LigaPoints) : x.LigaPoints
            })
            .ToListAsync(cancellationToken);

        // Membresia pagada: si el toggle esta activo, un competidor que no pago la membresia en su
        // inscripcion de un evento especifico recibe 0 puntos SOLO para ese evento (no se lo excluye
        // del ranking ni se afectan sus otros eventos con membresia si paga).
        var paidMembershipByEvent = settings.Ranking.ExcludeCompetitorsWithoutMembership
            ? (await dbContext.Inscriptions.AsNoTracking()
                .Where(x => x.Event != null && x.Event.CircuitId == circuitId
                    && x.EstadoAdmin == Domain.Enums.InscriptionStatusAdmin.Pagado
                    && x.MembershipPlan != null && x.MembershipFeeUsd > 0)
                .Select(x => new { x.CompetitorId, x.EventId })
                .ToListAsync(cancellationToken))
                .Select(x => (x.CompetitorId, x.EventId))
                .ToHashSet()
            : null;

        // Ordenado por fecha: define el orden de las columnas y que evento cuenta ante un empate.
        var eventRows = rawEventRows
            .OrderBy(x => x.EventDate)
            .ThenBy(x => x.EventName, StringComparer.Ordinal)
            .ThenBy(x => x.EventId)
            .Select(x => new ResultRow(
                x.CategoryId,
                x.CategoryName,
                x.BestResultsCount,
                x.EventId,
                x.EventYear,
                x.EventName,
                x.EventCity,
                x.EventCountry,
                x.CompetitorId,
                x.CompetitorName,
                x.Country,
                paidMembershipByEvent is not null && !paidMembershipByEvent.Contains((x.CompetitorId, x.EventId))
                    ? 0
                    : x.Points))
            .ToList();

        var rankings = eventRows
            .Where(x => x.CategoryId != Guid.Empty && x.EventYear > 0)
            .GroupBy(x => new { x.CategoryId, x.CategoryName, x.EventYear })
            .Select(group =>
            {
                var rankedEvents = group
                    .DistinctBy(x => x.EventId)
                    .Select(x => new RankedEvent(x.EventId, x.EventName, $"{x.EventCity}, {x.EventCountry}"))
                    .ToList();

                var useStageDropFormula = settings.Ranking.UseStageDropPercentageFormula;
                var lastEventId = rankedEvents[^1].Id;
                var entries = WithVariation(
                    RankCompetitors(group.ToList(), useStageDropFormula),
                    RankCompetitors(group.Where(x => x.EventId != lastEventId).ToList(), useStageDropFormula));

                return new SurfScoresRankingSnapshotDto(
                    group.Key.CategoryId,
                    string.IsNullOrWhiteSpace(group.Key.CategoryName) ? "Categoria" : group.Key.CategoryName,
                    group.Key.EventYear,
                    entries,
                    rankedEvents);
            })
            .Where(x => x.Entries.Count > 0)
            .ToList();

        return rankings;
    }

    /// <summary>
    /// Posiciones ganadas (+) o perdidas (-) respecto al ranking sin el ultimo evento.
    /// Null si no hay evento anterior o si el competidor debuta en el ultimo.
    /// </summary>
    private static List<RankingEntryDto> WithVariation(List<RankingEntryDto> current, List<RankingEntryDto> previous)
    {
        var previousPositions = previous.ToDictionary(x => (x.Name, x.Country), x => x.Pos);

        return current
            .Select(x => x with
            {
                Variation = previousPositions.TryGetValue((x.Name, x.Country), out var position) ? position - x.Pos : null
            })
            .ToList();
    }

    private static List<RankingEntryDto> RankCompetitors(IReadOnlyCollection<ResultRow> rows, bool useStageDropFormula)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var categoryBestResultsCount = rows.Max(x => x.BestResultsCount);
        var stageCount = rows.Select(x => x.EventId).Distinct().Count();
        var resultsToCount = useStageDropFormula
            ? Math.Max(1, stageCount - (int)Math.Floor(stageCount * 0.30m + 0.5m))
            : categoryBestResultsCount;

        List<RankingEntryDto> entries;
        if (useStageDropFormula)
        {
            // Desempate por recuento progresivo: si dos o mas compiten con los mismos puntos
            // usando "resultsToCount" mejores resultados, se recalcula con una etapa menos, luego
            // dos menos, etc. hasta 1; si persiste, se prueba hacia arriba hasta considerar todas
            // las etapas. Nota: el fallback final al ranking de la temporada anterior descrito en
            // el plan NO esta implementado todavia (requiere resolver el circuito correspondiente
            // a year-1, fuera del alcance resuelto en esta sesion) — se documenta como pendiente.
            var tieBreakKs = new List<int>();
            for (var k = resultsToCount; k >= 1; k--) tieBreakKs.Add(k);
            for (var k = resultsToCount + 1; k <= stageCount; k++) tieBreakKs.Add(k);

            var perCompetitor = rows
                .GroupBy(x => new { x.CompetitorName, x.Country })
                .Select(c => new
                {
                    c.Key.CompetitorName,
                    c.Key.Country,
                    CompetitorId = c.Select(x => x.CompetitorId).FirstOrDefault(),
                    SortedPoints = c.Select(x => x.Points).OrderByDescending(p => p).ToList(),
                    Events = c.Select(x => x.EventId).Distinct().Count(),
                    EventPoints = RankingScoreCalculator.MarkCounted(c.Select(x => (x.EventId, x.Points)), resultsToCount)
                })
                .Select(c => new
                {
                    c.CompetitorName,
                    c.Country,
                    c.CompetitorId,
                    c.Events,
                    c.EventPoints,
                    Points = c.SortedPoints.Take(resultsToCount).Sum(),
                    TieBreakSums = tieBreakKs.Select(k => c.SortedPoints.Take(k).Sum()).ToList()
                })
                .ToList();

            perCompetitor.Sort((a, b) =>
            {
                for (var i = 0; i < tieBreakKs.Count; i++)
                {
                    var cmp = b.TieBreakSums[i].CompareTo(a.TieBreakSums[i]);
                    if (cmp != 0) return cmp;
                }

                var eventsCmp = b.Events.CompareTo(a.Events);
                return eventsCmp != 0 ? eventsCmp : string.Compare(a.CompetitorName, b.CompetitorName, StringComparison.Ordinal);
            });

            entries = perCompetitor
                .Select((x, index) => new RankingEntryDto(
                    index + 1,
                    x.CompetitorName,
                    x.Country,
                    x.Points,
                    x.Events,
                    null,
                    x.EventPoints,
                    x.CompetitorId))
                .ToList();
        }
        else
        {
            entries = rows
                .GroupBy(x => new { x.CompetitorName, x.Country })
                .Select(competitor => new
                {
                    competitor.Key.CompetitorName,
                    competitor.Key.Country,
                    CompetitorId = competitor.Select(x => x.CompetitorId).FirstOrDefault(),
                    Points = competitor
                        .OrderByDescending(x => x.Points)
                        .Take(resultsToCount)
                        .Sum(x => x.Points),
                    Events = competitor.Select(x => x.EventId).Distinct().Count(),
                    EventPoints = RankingScoreCalculator.MarkCounted(competitor.Select(x => (x.EventId, x.Points)), resultsToCount)
                })
                .OrderByDescending(x => x.Points)
                .ThenByDescending(x => x.Events)
                .ThenBy(x => x.CompetitorName)
                .Select((x, index) => new RankingEntryDto(
                    index + 1,
                    x.CompetitorName,
                    x.Country,
                    x.Points,
                    x.Events,
                    null,
                    x.EventPoints,
                    x.CompetitorId))
                .ToList();
        }

        return entries;
    }

    private sealed record ResultRow(
        Guid CategoryId,
        string CategoryName,
        int BestResultsCount,
        Guid EventId,
        int EventYear,
        string EventName,
        string EventCity,
        string EventCountry,
        Guid CompetitorId,
        string CompetitorName,
        string Country,
        int Points);
}
