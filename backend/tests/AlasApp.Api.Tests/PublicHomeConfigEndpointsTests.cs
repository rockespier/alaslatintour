using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.AdminSettings;
using AlasApp.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class PublicHomeConfigEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PublicHomeConfigEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HomeConfig_Toggle_FollowsAdminSettings()
    {
        // Los tres casos comparten la fila de configuración, así que van en orden en un solo test.
        await DeleteSettingsAsync();
        Assert.True(await ReadEnabledAsync(), "without saved settings the sections are enabled");

        var admin = _factory.CreateClient();
        await TestAdminAuthHelper.AuthenticateAsAdminAsync(admin, _factory.Services);
        var settings = JObject.Parse(await admin.GetStringAsync("/v1/admin/settings"));
        Assert.True(settings["home"]!["leadersAndRouteEnabled"]!.Value<bool>());
        settings["home"]!["leadersAndRouteEnabled"] = false;
        using (var content = new StringContent(settings.ToString(), Encoding.UTF8, "application/json"))
        {
            var put = await admin.PutAsync("/v1/admin/settings", content);
            Assert.True(put.IsSuccessStatusCode, await put.Content.ReadAsStringAsync());
        }

        Assert.False(await ReadEnabledAsync(), "admin turned the sections off");

        settings.Remove("home");
        await SaveRawSettingsAsync(settings.ToString());
        Assert.True(await ReadEnabledAsync(), "settings saved before this change default to enabled");
    }

    private async Task<bool> ReadEnabledAsync()
    {
        var response = await _factory.CreateClient().GetAsync("/v1/public/home-config");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("leadersAndRouteEnabled").GetBoolean();
    }

    private async Task DeleteSettingsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AlasAppDbContext>();
        var rows = db.SystemSettings.Where(x => x.Key == AdminSettingsDefaults.SettingsKey).ToList();
        db.SystemSettings.RemoveRange(rows);
        await db.SaveChangesAsync();
    }

    private async Task SaveRawSettingsAsync(string json)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IAdminSettingsRepository>()
            .UpsertJsonAsync(AdminSettingsDefaults.SettingsKey, json, DateTimeOffset.UtcNow, CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<AlasAppDbContext>().SaveChangesAsync();
    }
}
