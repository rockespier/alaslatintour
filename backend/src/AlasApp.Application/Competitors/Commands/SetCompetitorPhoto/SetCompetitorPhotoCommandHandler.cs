using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.Common;
using AlasApp.Application.Competitors.Models;
using AlasApp.Domain.Exceptions;

namespace AlasApp.Application.Competitors.Commands.SetCompetitorPhoto;

public sealed class SetCompetitorPhotoCommandHandler(
    ICompetitorRepository competitorRepository,
    IWordPressService wordPressService,
    IUnitOfWork unitOfWork,
    IClock clock)
    : IRequestHandler<SetCompetitorPhotoCommand, CompetitorDto>
{
    public async Task<CompetitorDto> Handle(SetCompetitorPhotoCommand request, CancellationToken cancellationToken)
    {
        var competitor = await competitorRepository.GetEntityByIdAsync(request.CompetitorId, cancellationToken)
            ?? throw new NotFoundException("Competidor no encontrado.");

        var extension = request.ContentType switch
        {
            "image/webp" => "webp",
            "image/png" => "png",
            _ => "jpg"
        };
        var fileName = $"competitor-{competitor.Id}-{clock.UtcNow:yyyyMMddHHmmss}.{extension}";
        var uploaded = await wordPressService.UploadMediaAsync(request.Content, fileName, request.ContentType, cancellationToken);

        try
        {
            competitor.SetPhoto(uploaded.Url);
        }
        catch (DomainRuleException exception)
        {
            throw new ValidationException(exception.Message, [new ValidationError("file", exception.Message)]);
        }

        competitor.SetUpdated(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await competitorRepository.GetByIdAsync(competitor.Id, cancellationToken)
            ?? throw new NotFoundException("Competidor no encontrado despues de actualizar la foto.");
    }
}
