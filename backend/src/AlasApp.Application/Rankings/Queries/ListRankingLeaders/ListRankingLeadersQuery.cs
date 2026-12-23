using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Rankings.Models;

namespace AlasApp.Application.Rankings.Queries.ListRankingLeaders;

public sealed record ListRankingLeadersQuery(Guid? CircuitId = null) : IRequest<RankingLeadersDto>;
