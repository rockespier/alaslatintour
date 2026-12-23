namespace AlasApp.Application.Rankings.Models;

/// <summary>Puesto 1 de una categoría en el ranking vigente del circuito.</summary>
public sealed record RankingLeaderDto(
    Guid CategoryId,
    string CategoryName,
    string Name,
    string Country,
    int Points,
    Guid? CompetitorId,
    string? PhotoUrl);

/// <summary>
/// Líderes de todas las categorías del circuito. <see cref="CircuitCompleted"/> es true cuando el circuito
/// tiene al menos un evento no cancelado y todos los no cancelados están completados: la portada titula
/// entonces "Campeones" en lugar de "Líderes".
/// </summary>
public sealed record RankingLeadersDto(
    Guid CircuitId,
    int Year,
    bool CircuitCompleted,
    IReadOnlyCollection<RankingLeaderDto> Leaders);
