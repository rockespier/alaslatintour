using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.AdminSettings;
using AlasApp.Application.AdminSettings.Models;
using AlasApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class RankingsEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RankingsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task SyncAndReadRankings_Works_EndToEnd()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);

        var circuitId = await CreateCircuitAsync();
        var categoryId = await CreateCategoryAsync();
        var eventId = await CreateEventAsync(circuitId);

        await AssignCategoryToEventAsync(eventId, categoryId);

        var competitor1 = await CreateCompetitorAsync("Sofia", "Perez", "Peru");
        var competitor2 = await CreateCompetitorAsync("Ana", "Gomez", "Chile");

        await CreatePaidInscriptionAsync(competitor1, eventId, categoryId);
        await CreatePaidInscriptionAsync(competitor2, eventId, categoryId);
        await UpsertEventResultsAsync(
            eventId,
            categoryId,
            (competitor1, "1", 400),
            (competitor2, "2", 320));

        var syncResponse = await _client.PostAsync($"/v1/surfscores/sync/{circuitId}", null);
        var syncBody = await syncResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        using var syncJson = JsonDocument.Parse(syncBody);
        Assert.Equal("ALAS-RANK-26", syncJson.RootElement.GetProperty("circuitCode").GetString());
        Assert.True(syncJson.RootElement.GetProperty("recordsUpdated").GetInt32() >= 0);

        var rankingResponse = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&page=1&limit=10");
        var rankingBody = await rankingResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, rankingResponse.StatusCode);

        using var rankingJson = JsonDocument.Parse(rankingBody);
        Assert.Equal("Results by SurfScores.com", rankingJson.RootElement.GetProperty("attribution").GetString());
        Assert.Equal(categoryId, rankingJson.RootElement.GetProperty("categoryId").GetString());
        Assert.Equal(2026, rankingJson.RootElement.GetProperty("year").GetInt32());
        Assert.Equal(2, rankingJson.RootElement.GetProperty("data").GetArrayLength());

        var categoriesResponse = await _client.GetAsync("/v1/rankings/categories");
        var categoriesBody = await categoriesResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, categoriesResponse.StatusCode);

        using var categoriesJson = JsonDocument.Parse(categoriesBody);
        var categories = categoriesJson.RootElement.GetProperty("data");
        Assert.True(categories.GetArrayLength() >= 1);
        Assert.Contains(categories.EnumerateArray(), x => x.GetProperty("id").GetString() == categoryId);
    }

    [Fact]
    public async Task GetRanking_ShouldUseCurrentSeasonCircuitOnly()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);

        var currentCircuitId = await CreateCircuitAsync("Ranking Current", "ALAS-RANK-CURRENT-26", "Activo");
        var archivedCircuitId = await CreateCircuitAsync("Ranking Archived", "ALAS-RANK-ARCHIVE-26", "Archivado");
        var categoryId = await CreateCategoryAsync();

        var currentEventId = await CreateEventAsync(currentCircuitId, "Current Event", "RANK-CURRENT-26");
        var archivedEventId = await CreateEventAsync(archivedCircuitId, "Archived Event", "RANK-ARCHIVE-26");

        await AssignCategoryToEventAsync(currentEventId, categoryId);
        await AssignCategoryToEventAsync(archivedEventId, categoryId);

        var currentCompetitor = await CreateCompetitorAsync("Lucia", "Current", "Peru");
        var archivedCompetitor = await CreateCompetitorAsync("Maria", "Archived", "Chile");

        await CreatePaidInscriptionAsync(currentCompetitor, currentEventId, categoryId);
        await CreatePaidInscriptionAsync(archivedCompetitor, archivedEventId, categoryId);
        await UpsertEventResultsAsync(currentEventId, categoryId, (currentCompetitor, "1", 500));
        await UpsertEventResultsAsync(archivedEventId, categoryId, (archivedCompetitor, "1", 900));

        var syncCurrentResponse = await _client.PostAsync($"/v1/surfscores/sync/{currentCircuitId}", null);
        Assert.Equal(HttpStatusCode.OK, syncCurrentResponse.StatusCode);

        var syncArchivedResponse = await _client.PostAsync($"/v1/surfscores/sync/{archivedCircuitId}", null);
        Assert.Equal(HttpStatusCode.OK, syncArchivedResponse.StatusCode);

        var rankingResponse = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&page=1&limit=10");
        Assert.Equal(HttpStatusCode.OK, rankingResponse.StatusCode);

        using var rankingJson = JsonDocument.Parse(await rankingResponse.Content.ReadAsStringAsync());
        var data = rankingJson.RootElement.GetProperty("data");
        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal("Lucia Current", data[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetRanking_ShouldRespectCategoryBestResultsCount()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);

        var circuitId = await CreateCircuitAsync("Ranking Best Results", "ALAS-RANK-BEST-26", "Activo");
        var categoryId = await CreateCategoryAsync(bestResultsCount: 1);
        var firstEventId = await CreateEventAsync(circuitId, "Best Event 1", "BEST-EV-1-26");
        var secondEventId = await CreateEventAsync(circuitId, "Best Event 2", "BEST-EV-2-26");

        await AssignCategoryToEventAsync(firstEventId, categoryId);
        await AssignCategoryToEventAsync(secondEventId, categoryId);

        var competitorId = await CreateCompetitorAsync("Julia", "Top", "Peru");
        var runnerUpId = await CreateCompetitorAsync("Laura", "Ride", "Chile");

        await CreatePaidInscriptionAsync(competitorId, firstEventId, categoryId);
        await CreatePaidInscriptionAsync(competitorId, secondEventId, categoryId);
        await CreatePaidInscriptionAsync(runnerUpId, firstEventId, categoryId);

        await UpsertEventResultsAsync(
            firstEventId,
            categoryId,
            (competitorId, "2", 250),
            (runnerUpId, "1", 300));
        await UpsertEventResultsAsync(
            secondEventId,
            categoryId,
            (competitorId, "1", 500));

        var syncResponse = await _client.PostAsync($"/v1/surfscores/sync/{circuitId}", null);
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        var rankingResponse = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&page=1&limit=10");
        Assert.Equal(HttpStatusCode.OK, rankingResponse.StatusCode);

        using var rankingJson = JsonDocument.Parse(await rankingResponse.Content.ReadAsStringAsync());
        var winner = rankingJson.RootElement.GetProperty("data")[0];
        Assert.Equal("Julia Top", winner.GetProperty("name").GetString());
        Assert.Equal(500, winner.GetProperty("points").GetInt32());
    }

    [Fact]
    public async Task GetRanking_ShouldExposePointsPerEvent_AndMarkWhichOnesCount()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);

        var circuitId = await CreateCircuitAsync("Ranking Event Points", "ALAS-RANK-EVPTS-26", "Activo");
        var categoryId = await CreateCategoryAsync(bestResultsCount: 1);
        // Se crean en orden inverso a la fecha: las columnas deben ordenarse por fecha.
        var laterEventId = await CreateEventAsync(circuitId, "Later Event", "EVPTS-2-26", "2026-09-10", "2026-09-12");
        var earlierEventId = await CreateEventAsync(circuitId, "Earlier Event", "EVPTS-1-26", "2026-03-10", "2026-03-12");
        await CreateEventAsync(circuitId, "Without Results", "EVPTS-3-26", "2026-10-10", "2026-10-12");

        await AssignCategoryToEventAsync(laterEventId, categoryId);
        await AssignCategoryToEventAsync(earlierEventId, categoryId);

        var winnerId = await CreateCompetitorAsync("Elena", "Points", "Peru");
        var absentId = await CreateCompetitorAsync("Rosa", "Absent", "Chile");

        await CreatePaidInscriptionAsync(winnerId, earlierEventId, categoryId);
        await CreatePaidInscriptionAsync(winnerId, laterEventId, categoryId);
        await CreatePaidInscriptionAsync(absentId, earlierEventId, categoryId);

        await UpsertEventResultsAsync(earlierEventId, categoryId, (winnerId, "2", 250), (absentId, "1", 300));
        await UpsertEventResultsAsync(laterEventId, categoryId, (winnerId, "1", 500));

        var response = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&page=1&limit=10&circuitId={circuitId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var events = json.RootElement.GetProperty("rankedEvents").EnumerateArray().ToList();
        Assert.Equal([earlierEventId, laterEventId], events.Select(x => x.GetProperty("id").GetString()));
        Assert.Equal("Earlier Event", events[0].GetProperty("name").GetString());
        Assert.Equal("Lima, Perú", events[0].GetProperty("location").GetString());

        var data = json.RootElement.GetProperty("data");
        Assert.Equal("Elena Points", data[0].GetProperty("name").GetString());
        Assert.Equal(500, data[0].GetProperty("points").GetInt32());
        Assert.Equal(
            [(earlierEventId, 250, false), (laterEventId, 500, true)],
            ReadEventPoints(data[0]));
        Assert.Equal([(earlierEventId, 300, true)], ReadEventPoints(data[1]));
    }

    [Fact]
    public async Task GetRanking_EventPoints_FollowStageDropFormulaAndPrimeBonus()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        await SaveRankingSettingsAsync(x => x with { UseStageDropPercentageFormula = true });
        try
        {
            var (circuitId, categoryId, eventIds) = await SeedThreeEventsAsync("DROP");

            var entry = await ReadFirstEntryAsync(circuitId, categoryId);

            // 3 etapas menos el 30% = cuentan 2. Prime: 400 + 10% = 440.
            Assert.Equal([(eventIds[0], 440, true), (eventIds[1], 100, false), (eventIds[2], 300, true)], ReadEventPoints(entry));
            Assert.Equal(740, entry.GetProperty("points").GetInt32());
        }
        finally
        {
            await SaveRankingSettingsAsync(x => x);
        }
    }

    [Fact]
    public async Task GetRanking_EventPoints_AreZeroWithoutPaidMembership()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        await SaveRankingSettingsAsync(x => x with { ExcludeCompetitorsWithoutMembership = true });
        try
        {
            var (circuitId, categoryId, eventIds) = await SeedThreeEventsAsync("MEMB");

            var entry = await ReadFirstEntryAsync(circuitId, categoryId);

            Assert.Equal(eventIds.Select(id => ((string?)id, 0, false)), ReadEventPoints(entry));
            Assert.Equal(0, entry.GetProperty("points").GetInt32());
        }
        finally
        {
            await SaveRankingSettingsAsync(x => x);
        }
    }

    [Fact]
    public async Task GetRanking_SavedBeforeEventDetail_StillLoadsWithoutColumns()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var (circuitId, categoryId, _) = await SeedThreeEventsAsync("OLD");
        using (var scope = _factory.Services.CreateScope())
        {
            // Valor que la migracion deja en las filas ya existentes.
            var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
            await db.Database.ExecuteSqlRawAsync("UPDATE RankingSnapshots SET EventsJson = DEFAULT; UPDATE RankingSnapshotEntries SET EventPointsJson = DEFAULT;");
        }

        var response = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&circuitId={circuitId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetProperty("rankedEvents").GetArrayLength());
        Assert.Equal(0, json.RootElement.GetProperty("data")[0].GetProperty("eventPoints").GetArrayLength());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetRanking_Variation_ComparesWithRankingBeforeLastEvent(bool stageDropFormula)
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        await SaveRankingSettingsAsync(x => x with { UseStageDropPercentageFormula = stageDropFormula });
        try
        {
            var code = $"VAR{stageDropFormula}";
            var circuitId = await CreateCircuitAsync($"Ranking {code}", $"ALAS-{code}-26", "Activo");
            var categoryId = await CreateCategoryAsync();
            var firstEventId = await CreateEventAsync(circuitId, $"{code} 1", $"{code}-1-26", "2026-03-10", "2026-03-12");
            var lastEventId = await CreateEventAsync(circuitId, $"{code} 2", $"{code}-2-26", "2026-04-10", "2026-04-12");
            await AssignCategoryToEventAsync(firstEventId, categoryId);
            await AssignCategoryToEventAsync(lastEventId, categoryId);
            var riser = await CreateCompetitorAsync("Riser", code, "Peru");
            var faller = await CreateCompetitorAsync("Faller", code, "Chile");
            var rookie = await CreateCompetitorAsync("Rookie", code, "Brasil");
            await CreatePaidInscriptionAsync(riser, firstEventId, categoryId);
            await CreatePaidInscriptionAsync(faller, firstEventId, categoryId);
            await CreatePaidInscriptionAsync(riser, lastEventId, categoryId);
            await CreatePaidInscriptionAsync(rookie, lastEventId, categoryId);

            await UpsertEventResultsAsync(firstEventId, categoryId, (faller, "1", 300), (riser, "2", 200));
            var afterFirst = await ReadVariationsAsync(circuitId, categoryId);
            await UpsertEventResultsAsync(lastEventId, categoryId, (riser, "1", 500), (rookie, "2", 100));
            var afterLast = await ReadVariationsAsync(circuitId, categoryId);

            Assert.Equal([("Faller", null), ("Riser", null)], afterFirst);
            Assert.Equal([("Riser", 1), ("Faller", -1), ("Rookie", null)], afterLast);
        }
        finally
        {
            await SaveRankingSettingsAsync(x => x);
        }
    }

    [Fact]
    public async Task Ranking_ReturnsCompetitorIdAndPhotoUrl()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var (circuitId, categoryId, competitorId) = await SeedSingleResultAsync("PHOTO1");
        await SetCompetitorPhotoAsync(competitorId, "https://cdn.test/wp/mia.webp");

        var sync = await _client.PostAsync($"/v1/surfscores/sync/{circuitId}", null);
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);

        var entry = await ReadFirstEntryAsync(circuitId, categoryId);
        Assert.Equal(competitorId, entry.GetProperty("competitorId").GetString());
        Assert.Equal("https://cdn.test/wp/mia.webp", entry.GetProperty("photoUrl").GetString());
    }

    [Fact]
    public async Task Ranking_PhotoChange_IsVisibleWithoutResync()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var (circuitId, categoryId, competitorId) = await SeedSingleResultAsync("PHOTO2");

        var sync = await _client.PostAsync($"/v1/surfscores/sync/{circuitId}", null);
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
        await SetCompetitorPhotoAsync(competitorId, "https://cdn.test/wp/new.webp");

        var entry = await ReadFirstEntryAsync(circuitId, categoryId);
        Assert.Equal("https://cdn.test/wp/new.webp", entry.GetProperty("photoUrl").GetString());
    }

    [Fact]
    public async Task Ranking_LegacyEntryWithoutCompetitorId_ReturnsNullPhoto()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var circuitId = await CreateCircuitAsync("Ranking Legacy", "ALAS-RANK-LEGACY-26", "Activo");
        var categoryId = await CreateCategoryAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
            var snapshot = Domain.Entities.RankingSnapshot.Create(Guid.Parse(circuitId), Guid.Parse(categoryId), "Legacy", 2026, DateTimeOffset.UtcNow);
            snapshot.AddEntry("Old Surfer", "Peru", 1, 100, 1, null);
            db.RankingSnapshots.Add(snapshot);
            await db.SaveChangesAsync();
        }

        var entry = await ReadFirstEntryAsync(circuitId, categoryId);
        Assert.Equal("Old Surfer", entry.GetProperty("name").GetString());
        Assert.True(!entry.TryGetProperty("photoUrl", out var photo) || photo.ValueKind == JsonValueKind.Null);
        Assert.True(!entry.TryGetProperty("competitorId", out var id) || id.ValueKind == JsonValueKind.Null);
    }

    private async Task<(string CircuitId, string CategoryId, string CompetitorId)> SeedSingleResultAsync(string code)
    {
        var circuitId = await CreateCircuitAsync($"Ranking {code}", $"ALAS-RANK-{code}-26", "Activo");
        var categoryId = await CreateCategoryAsync();
        var competitorId = await CreateCompetitorAsync("Mia", code, "Peru");
        var eventId = await CreateEventAsync(circuitId, $"{code} event", $"{code}-26");
        await AssignCategoryToEventAsync(eventId, categoryId);
        await CreatePaidInscriptionAsync(competitorId, eventId, categoryId);
        await UpsertEventResultsAsync(eventId, categoryId, (competitorId, "1", 500));
        return (circuitId, categoryId, competitorId);
    }

    private async Task SetCompetitorPhotoAsync(string competitorId, string url)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
        var competitor = await db.Competitors.SingleAsync(x => x.Id == Guid.Parse(competitorId));
        competitor.SetPhoto(url);
        await db.SaveChangesAsync();
    }

    private async Task<List<(string, int?)>> ReadVariationsAsync(string circuitId, string categoryId)
    {
        var response = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&circuitId={circuitId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("data").EnumerateArray()
            .Select(x => (
                x.GetProperty("name").GetString()!.Split(' ')[0],
                x.TryGetProperty("variation", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : (int?)null))
            .ToList();
    }

    private async Task<(string CircuitId, string CategoryId, string[] EventIds)> SeedThreeEventsAsync(string code)
    {
        var circuitId = await CreateCircuitAsync($"Ranking {code}", $"ALAS-RANK-{code}-26", "Activo");
        var categoryId = await CreateCategoryAsync();
        var competitorId = await CreateCompetitorAsync("Mia", code, "Peru");
        var eventIds = new List<string>();
        int[] points = [400, 100, 300];
        for (var i = 0; i < points.Length; i++)
        {
            var eventId = await CreateEventAsync(circuitId, $"{code} {i}", $"{code}-{i}-26", $"2026-0{i + 3}-10", $"2026-0{i + 3}-12", i == 0 ? "Prime" : "Regular");
            await AssignCategoryToEventAsync(eventId, categoryId);
            await CreatePaidInscriptionAsync(competitorId, eventId, categoryId);
            await UpsertEventResultsAsync(eventId, categoryId, (competitorId, "1", points[i]));
            eventIds.Add(eventId);
        }

        return (circuitId, categoryId, eventIds.ToArray());
    }

    private async Task<JsonElement> ReadFirstEntryAsync(string circuitId, string categoryId)
    {
        var response = await _client.GetAsync($"/v1/rankings?categoryId={categoryId}&year=2026&circuitId={circuitId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("data")[0].Clone();
    }

    private async Task SaveRankingSettingsAsync(Func<RankingSettingsDto, RankingSettingsDto> change)
    {
        using var scope = _factory.Services.CreateScope();
        var defaults = AdminSettingsDefaults.Create();
        var json = AdminSettingsSerializer.Serialize(defaults with { Ranking = change(defaults.Ranking) });
        await scope.ServiceProvider.GetRequiredService<IAdminSettingsRepository>()
            .UpsertJsonAsync(AdminSettingsDefaults.SettingsKey, json, DateTimeOffset.UtcNow, CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<AlasAppDbContext>().SaveChangesAsync();
    }

    private static List<(string?, int, bool)> ReadEventPoints(JsonElement entry)
        => entry.GetProperty("eventPoints").EnumerateArray()
            .Select(x => (x.GetProperty("eventId").GetString(), x.GetProperty("points").GetInt32(), x.GetProperty("counts").GetBoolean()))
            .ToList();

    private Task<string> CreateCircuitAsync()
        => CreateCircuitAsync("Ranking Tour", "ALAS-RANK-26", "Activo");

    private async Task<string> CreateCircuitAsync(string nombre, string surfScoresCode, string estado)
    {
        var response = await _client.PostAsJsonAsync("/v1/circuits", new
        {
            nombre,
            temporada = 2026,
            descripcion = "Circuito ranking",
            region = "Latinoamérica",
            modalidad = "Shortboard",
            estado,
            surfScoresCode
        });

        return await ReadIdAsync(response);
    }

    private async Task<string> CreateCategoryAsync(int? bestResultsCount = null)
    {
        var response = await _client.PostAsJsonAsync("/v1/categories", new
        {
            nombre = "Open Mujeres",
            descripcion = "Categoria ranking",
            gender = "Femenino",
            ageRestriction = false,
            minAge = (int?)null,
            maxAge = (int?)null,
            status = "Activo",
            bestResultsCount
        });

        return await ReadIdAsync(response);
    }

    private Task<string> CreateEventAsync(string circuitId)
        => CreateEventAsync(circuitId, "Ranking Pro", "RANKING-PRO-26");

    private async Task<string> CreateEventAsync(string circuitId, string nombre, string surfScoresCode, string fechaInicio = "2026-08-10", string fechaFin = "2026-08-12", string eventType = "Regular")
    {
        var response = await _client.PostAsJsonAsync("/v1/events", new
        {
            nombre,
            circuitId,
            fechaInicio,
            fechaFin,
            eventType,
            pais = "Perú",
            ciudad = "Lima",
            playa = "Punta Rocas",
            stars = 4,
            capacidadMaxima = 32,
            prizeAmountUsd = 10000,
            surfScoresCode,
            accessType = "Abierto",
            estado = "Activo"
        });

        return await ReadIdAsync(response);
    }

    private async Task AssignCategoryToEventAsync(string eventId, string categoryId)
    {
        var response = await _client.PutAsJsonAsync($"/v1/events/{eventId}/categories", new
        {
            useCircuitTariffs = false,
            categories = new[]
            {
                new
                {
                    categoryId,
                    customTariffUsd = 150,
                    capacidad = 32
                }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<string> CreateCompetitorAsync(string nombre, string apellido, string pais)
    {
        var response = await _client.PostAsJsonAsync("/v1/competitors", new
        {
            nombre,
            apellido,
            email = $"{nombre.ToLowerInvariant()}.{apellido.ToLowerInvariant()}@test.com",
            telefono = "3000000000",
            pais,
            fechaNacimiento = "2000-01-01",
            genero = "Femenino",
            club = "ALAS",
            federacion = "Federacion",
            patrocinadores = "Marca",
            postura = "Regular",
            tallaCamiseta = "M",
            numeroCamiseta = "10"
        });

        var competitorId = await ReadIdAsync(response);
        await TestCompetitorLicense.ActivateAsync(_factory.Services, competitorId);
        return competitorId;
    }

    private async Task CreatePaidInscriptionAsync(string competitorId, string eventId, string categoryId)
    {
        var inscriptionResponse = await _client.PostAsJsonAsync("/v1/inscriptions", new
        {
            competitorId,
            eventId,
            categoryId,
            shirtNumber = "11",
            paymentMethod = "paypal",
            reglamento = true,
            riesgosAceptados = true,
            usoImagenAceptado = true
        });

        var inscriptionId = await ReadIdAsync(inscriptionResponse);

        var paymentResponse = await _client.PostAsJsonAsync("/v1/payments", new
        {
            inscriptionId,
            method = "paypal",
            amountUsd = 150.0,
            transactionId = $"TX-{Guid.NewGuid():N}"
        });

        Assert.Equal(HttpStatusCode.Created, paymentResponse.StatusCode);
    }

    private async Task UpsertEventResultsAsync(string eventId, string categoryId, params (string CompetitorId, string Place, int LigaPoints)[] results)
    {
        var response = await _client.PostAsJsonAsync($"/v1/events/{eventId}/results", new
        {
            categoryId,
            results = results.Select(result => new
            {
                competitorId = result.CompetitorId,
                place = result.Place,
                ligaPoints = result.LigaPoints,
                prizeUsd = (decimal?)null,
                heatOla1 = (decimal?)null,
                heatOla2 = (decimal?)null
            }).ToArray()
        });

        var body = await response.Content.ReadAsStringAsync();
        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException(
                $"Expected 201 Created but received {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
        }
    }

    private static async Task<string> ReadIdAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException(
                $"Expected 201 Created but received {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
        }

        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Response without id.");
    }
}
