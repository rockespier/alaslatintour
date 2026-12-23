using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Competitors.Models;

namespace AlasApp.Application.Competitors.Commands.SetCompetitorPhoto;

public sealed record SetCompetitorPhotoCommand(
    Guid CompetitorId,
    Stream Content,
    string ContentType) : IRequest<CompetitorDto>;
