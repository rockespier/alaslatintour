using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.AdminSettings;
using AlasApp.Application.Common;
using AlasApp.Application.Rankings.Models;

namespace AlasApp.Application.Rankings.Queries.ListRankingLeaders;

public sealed class ListRankingLeadersQueryHandler(
    IRankingRepository rankingRepository,
    ICircuitRepository circuitRepository,
    IEventRepository eventRepository,
    IAdminSettingsRepository adminSettingsRepository)
    : IRequestHandler<ListRankingLeadersQuery, RankingLeadersDto>
{
    public async Task<RankingLeadersDto> Handle(ListRankingLeadersQuery request, CancellationToken cancellationToken)
    {
        var settingsJson = await adminSettingsRepository.GetJsonAsync(AdminSettingsDefaults.SettingsKey, cancellationToken);
        var settings = AdminSettingsSerializer.DeserializeOrDefault(settingsJson);
        var circuit = request.CircuitId.HasValue
            ? await circuitRepository.GetEntityByIdAsync(request.CircuitId.Value, cancellationToken)
            : await circuitRepository.GetCurrentBySeasonAsync(settings.General.Season.CurrentYear, cancellationToken);
        if (circuit is null)
        {
            throw new NotFoundException("No existe el circuito solicitado.");
        }

        var leaders = await rankingRepository.ListLeadersAsync(circuit.Id, cancellationToken);
        var completed = await eventRepository.IsCircuitCompletedAsync(circuit.Id, cancellationToken);
        return new RankingLeadersDto(circuit.Id, circuit.Temporada, completed, leaders);
    }
}
