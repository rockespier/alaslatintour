using AlasApp.Application.Abstractions.Messaging;
using AlasApp.Application.Abstractions.Persistence;
using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.BulkImports.Models;
using AlasApp.Application.EventResults.Models;

namespace AlasApp.Application.EventResults.Commands.ImportEventResults;

public sealed class ImportEventResultsCommandHandler(
    IBulkExcelService bulkExcelService,
    IEventResultRepository eventResultRepository,
    EventResultsWriter writer)
    : IRequestHandler<ImportEventResultsCommand, BulkImportResultDto>
{
    public async Task<BulkImportResultDto> Handle(ImportEventResultsCommand request, CancellationToken cancellationToken)
    {
        var rows = bulkExcelService.ReadEventResults(request.FileContent);
        var errors = new List<BulkImportErrorDto>();
        var items = new List<EventResultUpsertItem>();
        var seenCompetitors = new HashSet<Guid>();
        var rowsByCompetitor = new Dictionary<Guid, EventResultImportRow>();

        foreach (var row in rows)
        {
            var place = row.Puesto?.Trim();
            if (string.IsNullOrWhiteSpace(place))
            {
                continue;
            }

            try
            {
                var competitorId = ParseGuid("CompetidorId", row.CompetitorId);
                if (!seenCompetitors.Add(competitorId))
                {
                    throw new InvalidOperationException("El competidor ya aparece en otra fila del archivo.");
                }

                items.Add(new EventResultUpsertItem(
                    competitorId,
                    place,
                    ParseOptionalInt("PuntosLiga", row.PuntosLiga) ?? 0,
                    ParseOptionalDecimal("PremioUsd", row.PremioUsd),
                    ParseOptionalDecimal("HeatOla1", row.HeatOla1),
                    ParseOptionalDecimal("HeatOla2", row.HeatOla2)));
                rowsByCompetitor[competitorId] = row;
            }
            catch (Exception ex)
            {
                errors.Add(new BulkImportErrorDto(row.RowNumber, ex.Message));
            }
        }

        if (items.Count == 0)
        {
            return new BulkImportResultDto(rows.Count, 0, 0, errors);
        }

        // Valida inscripciones antes de escribir para indicar, por fila y nombre,
        // qué competidores deben inscribirse. La importación es todo o nada.
        var registered = (await eventResultRepository.ListRegisteredCompetitorIdsAsync(
            request.EventId, request.CategoryId, cancellationToken)).ToHashSet();
        var notRegisteredErrors = rowsByCompetitor
            .Where(x => !registered.Contains(x.Key))
            .Select(x => new BulkImportErrorDto(
                x.Value.RowNumber,
                $"'{DisplayName(x.Value)}' no está inscrito en este evento y categoría. Inscríbelo antes de importar."))
            .ToList();

        if (notRegisteredErrors.Count > 0)
        {
            errors.AddRange(notRegisteredErrors);
            return new BulkImportResultDto(rows.Count, 0, 0, errors.OrderBy(x => x.RowNumber).ToList());
        }

        var outcome = await writer.UpsertAsync(request.EventId, request.CategoryId, items, cancellationToken);
        return new BulkImportResultDto(rows.Count, outcome.CreatedCount, outcome.UpdatedCount, errors);
    }

    private static string DisplayName(EventResultImportRow row)
        => string.IsNullOrWhiteSpace(row.Competidor) ? row.CompetitorId?.Trim() ?? "(sin nombre)" : row.Competidor.Trim();

    private static Guid ParseGuid(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value.Trim(), out var parsed))
        {
            throw new InvalidOperationException($"El campo '{field}' es obligatorio y debe ser un identificador valido. No modifiques la columna '{field}' de la plantilla.");
        }

        return parsed;
    }

    private static int? ParseOptionalInt(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!int.TryParse(value.Trim(), out var parsed))
        {
            throw new InvalidOperationException($"El campo '{field}' debe ser numerico.");
        }

        return parsed;
    }

    private static decimal? ParseOptionalDecimal(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!decimal.TryParse(value.Trim(), out var parsed))
        {
            throw new InvalidOperationException($"El campo '{field}' debe ser decimal.");
        }

        return parsed;
    }
}
