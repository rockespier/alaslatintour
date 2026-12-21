# Ranking: puntos por evento — plan

Spec: `../specs/2026-12-21-ranking-event-points-design.md`

1. **Backend.** `RankingScoreCalculator` marca qué resultados cuentan; `SurfScoresGateway` lo usa. Snapshot guarda eventos (`EventsJson`) y cada entrada sus puntos (`EventPointsJson`). Migración `AddRankingEventPoints`, default `[]`.
2. **Contrato.** `RankingResponse.rankedEvents[{id,name,location}]`, `RankingEntry.eventPoints[{eventId,points,counts}]`; actualizar `specs/openapi.yaml`.
3. **Frontend.** `RankingService` y `RankingComponent`; textos es/en/pt.

Casos a probar: descarte, orden por fecha, competidor ausente, bono Prime, membresía impaga, regla del 30%, snapshot antiguo sin detalle.
