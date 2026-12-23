using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Home.Models;

namespace AlasApp.Application.Home.Queries.GetPublicHomeConfig;

public sealed record GetPublicHomeConfigQuery : IRequest<PublicHomeConfigDto>;
