using AlasApp.Application.Abstractions.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class CompetitorPhotoEndpointsTests : IClassFixture<CompetitorPhotoWebApplicationFactory>
{
    private readonly CompetitorPhotoWebApplicationFactory _factory;

    public CompetitorPhotoEndpointsTests(CompetitorPhotoWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UploadPhoto_AsAdmin_SetsPhotoUrl()
    {
        var client = await AdminClientAsync();
        var competitorId = await CreateCompetitorAsync(client);

        var response = await client.PostAsync($"/v1/competitors/{competitorId}/photo", ImageForm("image/webp", 1024));
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        var photoUrl = json.RootElement.GetProperty("photoUrl").GetString();
        Assert.StartsWith($"https://cdn.test/wp/competitor-{competitorId}-", photoUrl);
        Assert.EndsWith(".webp", photoUrl);
    }

    [Fact]
    public async Task UploadPhoto_WithoutToken_Returns401()
    {
        var admin = await AdminClientAsync();
        var competitorId = await CreateCompetitorAsync(admin);

        var anonymous = _factory.CreateClient();
        var response = await anonymous.PostAsync($"/v1/competitors/{competitorId}/photo", ImageForm("image/webp", 1024));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_InvalidContentType_Returns400()
    {
        var client = await AdminClientAsync();
        var competitorId = await CreateCompetitorAsync(client);

        var response = await client.PostAsync($"/v1/competitors/{competitorId}/photo", ImageForm("application/pdf", 1024));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_Over2MB_Returns400()
    {
        var client = await AdminClientAsync();
        var competitorId = await CreateCompetitorAsync(client);

        var response = await client.PostAsync($"/v1/competitors/{competitorId}/photo", ImageForm("image/jpeg", 2 * 1024 * 1024 + 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadPhoto_UnknownCompetitor_Returns404()
    {
        var client = await AdminClientAsync();

        var response = await client.PostAsync($"/v1/competitors/{Guid.NewGuid()}/photo", ImageForm("image/png", 1024));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeletePhoto_AsAdmin_ClearsPhoto()
    {
        var client = await AdminClientAsync();
        var competitorId = await CreateCompetitorAsync(client);
        var upload = await client.PostAsync($"/v1/competitors/{competitorId}/photo", ImageForm("image/webp", 1024));
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);

        var delete = await client.DeleteAsync($"/v1/competitors/{competitorId}/photo");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await client.GetAsync($"/v1/competitors/{competitorId}");
        using var json = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        Assert.True(
            !json.RootElement.TryGetProperty("photoUrl", out var photo) || photo.ValueKind == JsonValueKind.Null,
            "photoUrl should be null after delete");
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var client = _factory.CreateClient();
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(client, _factory.Services);
        return client;
    }

    private static async Task<string> CreateCompetitorAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/v1/competitors", new
        {
            nombre = "Foto",
            apellido = "Prueba",
            email = $"foto-{Guid.NewGuid():N}@example.com",
            fechaNacimiento = "1998-04-22",
            genero = "Femenino",
            pais = "Perú",
            telefono = "",
            club = "",
            postura = "Regular",
            tallaCamiseta = "M",
            numeroCamiseta = "",
            patrocinadores = "",
            federacion = ""
        });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("id").GetString()!;
    }

    private static MultipartFormDataContent ImageForm(string contentType, int size)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(new byte[size]);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        form.Add(file, "file", "photo.bin");
        return form;
    }
}

public sealed class CompetitorPhotoWebApplicationFactory : CustomWebApplicationFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        base.ConfigureTestServices(services);
        services.RemoveAll<IWordPressService>();
        services.AddScoped<IWordPressService, FakeUploadWordPressService>();
    }
}
