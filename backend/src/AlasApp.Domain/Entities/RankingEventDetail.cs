namespace AlasApp.Domain.Entities;

/// <summary>Evento con resultados en la categoria del ranking (una columna de la tabla).</summary>
public sealed record RankedEvent(Guid Id, string Name, string Location);

/// <summary>Puntos finales de un competidor en un evento y si suman a su total.</summary>
public sealed record RankingEventScore(Guid EventId, int Points, bool Counts);
