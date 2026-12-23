using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.AdminSettings;
using AlasApp.Application.Home.Models;

namespace AlasApp.Application.Home.Queries.GetPublicHomeConfig;

public sealed class GetPublicHomeConfigQueryHandler(IAdminSettingsRepository settingsRepository)
    : IRequestHandler<GetPublicHomeConfigQuery, PublicHomeConfigDto>
{
    public async Task<PublicHomeConfigDto> Handle(GetPublicHomeConfigQuery request, CancellationToken cancellationToken)
    {
        var json = await settingsRepository.GetJsonAsync(AdminSettingsDefaults.SettingsKey, cancellationToken);
        var settings = AdminSettingsSerializer.DeserializeOrDefault(json);
        return new PublicHomeConfigDto(settings.Home?.LeadersAndRouteEnabled ?? true);
    }
}
