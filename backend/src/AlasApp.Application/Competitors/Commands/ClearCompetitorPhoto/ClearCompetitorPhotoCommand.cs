using AlasApp.Application.Abstractions.Messaging;

namespace AlasApp.Application.Competitors.Commands.ClearCompetitorPhoto;

public sealed record ClearCompetitorPhotoCommand(Guid CompetitorId) : IRequest<bool>;
