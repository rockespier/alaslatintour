using AlasApp.Domain.Entities;

namespace AlasApp.Application.Rankings;

public static class RankingScoreCalculator
{
    /// <summary>
    /// Marca que resultados suman al total: los <paramref name="resultsToCount"/> mejores.
    /// Los puntos marcados siempre suman el total del ranking. Ante empate cuenta el primero de la
    /// lista, por lo que <paramref name="results"/> debe venir ordenado por fecha de evento.
    /// </summary>
    public static List<RankingEventScore> MarkCounted(
        IEnumerable<(Guid EventId, int Points)> results,
        int resultsToCount)
    {
        var ordered = results.ToList();
        var counted = Enumerable.Range(0, ordered.Count)
            .OrderByDescending(i => ordered[i].Points)
            .Take(resultsToCount)
            .Where(i => ordered[i].Points > 0)
            .ToHashSet();

        // El ranking agrupa por nombre y pais, asi que un evento puede repetirse (homonimos).
        return ordered
            .Select((x, i) => new { x.EventId, x.Points, Counts = counted.Contains(i) })
            .GroupBy(x => x.EventId)
            .Select(g =>
            {
                var counts = g.Any(x => x.Counts);
                return new RankingEventScore(g.Key, g.Where(x => x.Counts == counts).Sum(x => x.Points), counts);
            })
            .ToList();
    }
}
