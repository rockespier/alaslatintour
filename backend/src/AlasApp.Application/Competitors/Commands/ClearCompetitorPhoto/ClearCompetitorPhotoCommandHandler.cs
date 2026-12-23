using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.Common;

namespace AlasApp.Application.Competitors.Commands.ClearCompetitorPhoto;

public sealed class ClearCompetitorPhotoCommandHandler(
    ICompetitorRepository competitorRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
    : IRequestHandler<ClearCompetitorPhotoCommand, bool>
{
    public async Task<bool> Handle(ClearCompetitorPhotoCommand request, CancellationToken cancellationToken)
    {
        var competitor = await competitorRepository.GetEntityByIdAsync(request.CompetitorId, cancellationToken)
            ?? throw new NotFoundException("Competidor no encontrado.");

        competitor.ClearPhoto();
        competitor.SetUpdated(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
