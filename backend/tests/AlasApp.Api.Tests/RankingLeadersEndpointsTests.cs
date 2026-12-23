using AlasApp.Domain.Entities;
using AlasApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class RankingLeadersEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RankingLeadersEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Leaders_ReturnsPositionOnePerCategory_WithPhotoWhenAvailable()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var circuitId = await CreateCircuitAsync("LEAD1");
        var menId = await CreateCategoryAsync("Shortboard Open Hombres");
        var womenId = await CreateCategoryAsync("Shortboard Open Mujeres");
        var withoutSnapshotId = await CreateCategoryAsync("Longboard Hombres");
        await CreateEventAsync(circuitId, "LEAD1-E1", "Completado");
        var competitorId = await CreateCompetitorWithPhotoAsync("https://cdn.test/wp/leader.webp");

        await SeedSnapshotAsync(circuitId, menId, "Shortboard Open Hombres",
            ("Leader Man", "Perú", 1, 9000, competitorId), ("Second Man", "Chile", 2, 8000, null));
        await SeedSnapshotAsync(circuitId, womenId, "Shortboard Open Mujeres",
            ("Leader Woman", "Brasil", 1, 7000, null));

        var anonymous = _factory.CreateClient();
        var response = await anonymous.GetAsync($"/v1/rankings/leaders?circuitId={circuitId}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        var leaders = json.RootElement.GetProperty("leaders").EnumerateArray().ToList();
        Assert.Equal(2, leaders.Count);
        Assert.DoesNotContain(leaders, x => x.GetProperty("categoryId").GetString() == withoutSnapshotId);

        var men = leaders.Single(x => x.GetProperty("categoryId").GetString() == menId);
        Assert.Equal("Leader Man", men.GetProperty("name").GetString());
        Assert.Equal(9000, men.GetProperty("points").GetInt32());
        Assert.Equal(competitorId, men.GetProperty("competitorId").GetString());
        Assert.Equal("https://cdn.test/wp/leader.webp", men.GetProperty("photoUrl").GetString());

        var women = leaders.Single(x => x.GetProperty("categoryId").GetString() == womenId);
        Assert.Equal(JsonValueKind.Null, women.GetProperty("photoUrl").ValueKind);
        Assert.Equal(2026, json.RootElement.GetProperty("year").GetInt32());
    }

    [Fact]
    public async Task Leaders_CircuitWithUpcomingEvent_IsNotCompleted()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var circuitId = await CreateCircuitAsync("LEAD2");
        await CreateEventAsync(circuitId, "LEAD2-E1", "Completado");
        await CreateEventAsync(circuitId, "LEAD2-E2", "Próximamente");

        Assert.False(await ReadCircuitCompletedAsync(circuitId));
    }

    [Fact]
    public async Task Leaders_AllEventsCompleted_IgnoringCancelled_IsCompleted()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var circuitId = await CreateCircuitAsync("LEAD3");
        await CreateEventAsync(circuitId, "LEAD3-E1", "Completado");
        await CreateEventAsync(circuitId, "LEAD3-E2", "Completado");
        await CreateEventAsync(circuitId, "LEAD3-E3", "Cancelado");

        Assert.True(await ReadCircuitCompletedAsync(circuitId));
    }

    [Fact]
    public async Task Leaders_CircuitWithoutEvents_IsNotCompleted()
    {
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(_client, _factory.Services);
        var circuitId = await CreateCircuitAsync("LEAD4");

        Assert.False(await ReadCircuitCompletedAsync(circuitId));
    }

    [Fact]
    public async Task Leaders_UnknownCircuit_Returns404()
    {
        var response = await _factory.CreateClient().GetAsync($"/v1/rankings/leaders?circuitId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<bool> ReadCircuitCompletedAsync(string circuitId)
    {
        var response = await _factory.CreateClient().GetAsync($"/v1/rankings/leaders?circuitId={circuitId}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("circuitCompleted").GetBoolean();
    }

    private async Task<string> CreateCircuitAsync(string code)
    {
        var response = await _client.PostAsJsonAsync("/v1/circuits", new
        {
            nombre = $"Leaders {code}",
            temporada = 2026,
            descripcion = "Circuito lideres",
            region = "Latinoamérica",
            modalidad = "Shortboard",
            estado = "Activo",
            surfScoresCode = $"ALAS-{code}-26"
        });
        return await ReadIdAsync(response);
    }

    private async Task<string> CreateCategoryAsync(string nombre)
    {
        var response = await _client.PostAsJsonAsync("/v1/categories", new
        {
            nombre = $"{nombre} {Guid.NewGuid():N}"[..Math.Min(nombre.Length + 33, 100)],
            descripcion = "Categoria lideres",
            gender = nombre.Contains("Mujeres") ? "Femenino" : "Masculino",
            ageRestriction = false,
            minAge = (int?)null,
            maxAge = (int?)null,
            status = "Activo"
        });
        return await ReadIdAsync(response);
    }

    private async Task CreateEventAsync(string circuitId, string code, string estado)
    {
        var response = await _client.PostAsJsonAsync("/v1/events", new
        {
            nombre = $"Event {code}",
            circuitId,
            fechaInicio = "2026-08-10",
            fechaFin = "2026-08-12",
            eventType = "Regular",
            pais = "Perú",
            ciudad = "Lima",
            playa = "Punta Rocas",
            stars = 4,
            capacidadMaxima = 32,
            prizeAmountUsd = 10000,
            surfScoresCode = code,
            accessType = "Abierto",
            estado
        });
        await ReadIdAsync(response);
    }

    private async Task<string> CreateCompetitorWithPhotoAsync(string photoUrl)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
        var competitor = Competitor.Create(
            "Leader",
            "Man",
            $"leader-{Guid.NewGuid():N}@test.com",
            new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Domain.Enums.CompetitorGender.Masculino,
            "Perú",
            string.Empty,
            string.Empty,
            Domain.Enums.CompetitorPostura.Regular,
            Domain.Enums.CompetitorShirtSize.M,
            string.Empty,
            string.Empty,
            string.Empty);
        competitor.SetPhoto(photoUrl);
        db.Competitors.Add(competitor);
        await db.SaveChangesAsync();
        return competitor.Id.ToString();
    }

    private async Task SeedSnapshotAsync(
        string circuitId,
        string categoryId,
        string categoryName,
        params (string Name, string Country, int Position, int Points, string? CompetitorId)[] entries)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
        var snapshot = RankingSnapshot.Create(Guid.Parse(circuitId), Guid.Parse(categoryId), categoryName, 2026, DateTimeOffset.UtcNow);
        foreach (var entry in entries)
        {
            snapshot.AddEntry(
                entry.Name,
                entry.Country,
                entry.Position,
                entry.Points,
                1,
                null,
                competitorId: entry.CompetitorId is null ? null : Guid.Parse(entry.CompetitorId));
        }

        db.RankingSnapshots.Add(snapshot);
        await db.SaveChangesAsync();
    }

    private static async Task<string> ReadIdAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException($"Expected 201 Created but received {(int)response.StatusCode}. Body: {body}");
        }

        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("id").GetString()!;
    }
}
