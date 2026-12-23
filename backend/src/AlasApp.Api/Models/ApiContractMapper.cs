using AlasApp.Application.Articles.Commands.CreateArticle;
using AlasApp.Application.Articles.Commands.UpdateArticle;
using AlasApp.Application.Articles.Models;
using AlasApp.Application.AdminUsers.Commands.CreateAdminUser;
using AlasApp.Application.AdminUsers.Commands.UpdateAdminUser;
using AlasApp.Application.AdminUsers.Models;
using AlasApp.Application.BulkImports.Models;
using AlasApp.Application.Circuits.Commands.CreateCircuit;
using AlasApp.Application.Circuits.Commands.UpdateCircuit;
using AlasApp.Application.Circuits.Models;
using AlasApp.Application.Common;
using AlasApp.Application.Categories.Commands.CreateCategory;
using AlasApp.Application.Categories.Commands.UpdateCategory;
using AlasApp.Application.Categories.Models;
using AlasApp.Application.CategoryTariffs.Commands.UpsertCategoryTariff;
using AlasApp.Application.CategoryTariffs.Models;
using AlasApp.Application.Auth.Commands.LoginUser;
using AlasApp.Application.Auth.Commands.RegisterUser;
using AlasApp.Application.Auth.Models;
using AlasApp.Application.Competitors.Commands.CreateCompetitor;
using AlasApp.Application.Competitors.Commands.UpdateCompetitor;
using AlasApp.Application.Competitors.Models;
using AlasApp.Application.CompetitorFines.Models;
using AlasApp.Application.Dashboard.Models;
using AlasApp.Application.EventCategories.Commands.UpdateEventCategories;
using AlasApp.Application.EventCategories.Models;
using AlasApp.Application.Galleries.Models;
using AlasApp.Application.Events.Commands.CreateEvent;
using AlasApp.Application.Events.Commands.UpdateEvent;
using AlasApp.Application.Events.Models;
using AlasApp.Application.EventResults.Models;
using AlasApp.Application.Inscriptions.Commands.CreateInscription;
using AlasApp.Application.Inscriptions.Commands.UpdateInscription;
using AlasApp.Application.Inscriptions.Models;
using AlasApp.Application.Memberships.Commands.CreateMembership;
using AlasApp.Application.Memberships.Commands.UpdateMembership;
using AlasApp.Application.Memberships.Models;
using AlasApp.Application.Payments.Commands.CreatePayment;
using AlasApp.Application.Payments.Commands.RequestBeachToken;
using AlasApp.Application.Payments.Commands.RedeemBeachToken;
using AlasApp.Application.Payments.Commands.RejectBeachToken;
using AlasApp.Application.Payments.Commands.UpdatePayment;
using AlasApp.Application.Payments.Models;
using AlasApp.Application.Rankings.Models;
using AlasApp.Application.Uploads.Models;
using AlasApp.Domain.Enums;
using Generated = AlasApp.AlasApi.Api.Controllers;

namespace AlasApp.Api.Models;

public static class ApiContractMapper
{
    public static Generated.CircuitListResponse ToContract(PagedResult<CircuitDto> result)
    {
        return new Generated.CircuitListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.LoginResponse ToContract(LoginResultDto dto)
    {
        return new Generated.LoginResponse(dto.AccessToken, dto.ExpiresIn, ToContract(dto.User));
    }

    public static Generated.AuthenticatedUser ToContract(AuthenticatedUserDto dto)
    {
        var contract = new Generated.AuthenticatedUser(
            dto.AdminRole.HasValue ? ToGeneratedAdminRole(dto.AdminRole.Value) : null,
            dto.Email,
            dto.FullName,
            dto.Id.ToString(),
            ToGeneratedUserType(dto.Tipo));

        if (dto.CompetitorId.HasValue)
        {
            contract.AdditionalProperties["competitorId"] = dto.CompetitorId.Value.ToString();
        }

        return contract;
    }

    public static Generated.RegisterResponse ToContract(RegisterResultDto dto)
    {
        return new Generated.RegisterResponse(
            dto.Email,
            dto.Id.ToString(),
            dto.LicenseStatus.HasValue ? ToGeneratedLicenseStatus(dto.LicenseStatus.Value) : null,
            dto.Message,
            ToGeneratedUserType(dto.Tipo));
    }

    public static Generated.AdminUserListResponse ToContract(IReadOnlyCollection<AdminUserDto> users)
    {
        return new Generated.AdminUserListResponse(users.Select(ToContract).ToList());
    }

    public static Generated.AdminUserResponse ToContract(AdminUserDto dto)
    {
        var contract = new Generated.AdminUserResponse(
            dto.CreatedAt,
            dto.Email,
            dto.FullName,
            dto.Id.ToString(),
            dto.Initials,
            dto.LastSession,
            ToGeneratedAdminRole(dto.Role),
            ToGeneratedAdminUserStatus(dto.Status));

        contract.AdditionalProperties["isLocked"] = dto.IsLocked;
        contract.AdditionalProperties["failedLoginAttempts"] = dto.FailedLoginAttempts;

        if (dto.LockedUntil.HasValue)
        {
            contract.AdditionalProperties["lockedUntilUtc"] = dto.LockedUntil.Value;
        }

        return contract;
    }

    public static Generated.RoleListResponse ToContract(IReadOnlyCollection<RoleDto> roles)
    {
        return new Generated.RoleListResponse(roles.Select(ToContract).ToList());
    }

    public static Generated.RoleResponse ToContract(RoleDto dto)
    {
        return new Generated.RoleResponse(
            ToGeneratedAdminRole(dto.Name),
            dto.Permissions.Select(ToContract).ToList());
    }

    public static Generated.RolePermission ToContract(RolePermissionDto dto)
    {
        return new Generated.RolePermission(
            ToGeneratedPermissionLevel(dto.Level),
            ToGeneratedAdminModule(dto.Module));
    }

    public static Generated.DashboardResponse ToContract(DashboardDto dto)
    {
        var contract = new Generated.DashboardResponse(
            dto.ActiveEvents.Select(ToContract).ToList(),
            new Generated.Kpis(
                (float)dto.Kpis.RecaudacionMesUsd,
                dto.Kpis.TokensPendientes,
                dto.Kpis.TotalCompetidores,
                dto.Kpis.TotalEventosActivos,
                dto.Kpis.TotalInscripciones),
            dto.RecentInscriptions.Select(ToContract).ToList());

        contract.AdditionalProperties["alerts"] = dto.Alerts.Select(x => new
        {
            module = x.Module,
            level = x.Level,
            title = x.Title,
            message = x.Message,
            count = x.Count
        }).ToList();

        return contract;
    }

    public static Generated.ActiveEvents ToContract(DashboardActiveEventDto dto)
    {
        return new Generated.ActiveEvents(
            ToGeneratedEventStatusAdmin(dto.Estado),
            dto.FechaInicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            dto.Id.ToString(),
            dto.InscritosCount,
            dto.Nombre);
    }

    public static Generated.RecentInscriptions ToContract(DashboardRecentInscriptionDto dto)
    {
        return new Generated.RecentInscriptions(
            dto.Categoria,
            dto.CompetitorName,
            dto.Evento,
            dto.InscripcionAt);
    }

    public static Generated.ArticleListResponse ToContract(PagedResult<ArticleSummaryDto> result)
    {
        return new Generated.ArticleListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.ArticleResponse ToContract(ArticleSummaryDto dto)
    {
        var contract = new Generated.ArticleResponse(
            dto.Autor,
            dto.AutorTitulo,
            ToGeneratedArticleCategory(dto.Categoria),
            dto.Featured,
            dto.FechaPublicacion,
            dto.ImagenUrl,
            dto.RelatedEventId,
            dto.Resumen,
            dto.Slug,
            dto.Tags.ToList(),
            dto.TiempoLecturaMin,
            dto.Titulo);

        contract.AdditionalProperties["id"] = dto.Id;
        return contract;
    }

    public static Generated.ArticleResponse ToContract(ArticleDetailDto dto)
    {
        var contract = new Generated.ArticleResponse(
            dto.Author.Name,
            dto.Author.Role,
            ToGeneratedArticleCategory(dto.Categoria),
            dto.Featured,
            dto.FechaPublicacion,
            dto.ImagenUrl,
            dto.RelatedEventId,
            dto.Resumen,
            dto.Slug,
            dto.Tags.ToList(),
            dto.TiempoLecturaMin,
            dto.Titulo);

        contract.AdditionalProperties["id"] = dto.Id;
        contract.AdditionalProperties["content"] = dto.ContentHtml;
        contract.AdditionalProperties["showRankingWidget"] = dto.ShowRankingWidget;
        contract.AdditionalProperties["author"] = new
        {
            name = dto.Author.Name,
            role = dto.Author.Role
        };
        contract.AdditionalProperties["translations"] = dto.Translations ?? new Dictionary<string, string>();

        return contract;
    }

    public static GalleryListResponse ToContract(IReadOnlyCollection<GallerySummaryDto> galleries)
    {
        return new GalleryListResponse(galleries.Select(ToContract).ToList());
    }

    public static GallerySummaryResponse ToContract(GallerySummaryDto dto)
    {
        return new GallerySummaryResponse(
            dto.Id,
            dto.Slug,
            dto.Title,
            dto.EventDate,
            dto.PublishedAt,
            dto.CoverImageUrl,
            dto.PhotoCount);
    }

    public static GalleryDetailResponse ToContract(GalleryDetailDto dto)
    {
        return new GalleryDetailResponse(
            dto.Id,
            dto.Slug,
            dto.Title,
            dto.EventDate,
            dto.PublishedAt,
            dto.PressDownloadLink,
            dto.CoverImageUrl,
            dto.PhotoCount,
            dto.GalleryDays.Select(ToContract).ToList(),
            dto.Translations ?? new Dictionary<string, string>());
    }

    public static GalleryDayResponse ToContract(GalleryDayDto dto)
    {
        return new GalleryDayResponse(
            dto.DayName,
            dto.Assets.Select(ToContract).ToList());
    }

    public static GalleryAssetResponse ToContract(GalleryAssetDto dto)
    {
        return new GalleryAssetResponse(
            dto.Id,
            dto.Type switch
            {
                GalleryAssetType.Photo => "photo",
                GalleryAssetType.Video => "video",
                _ => "photo"
            },
            dto.Url,
            dto.Width,
            dto.Height,
            dto.Caption);
    }

    public static UploadedMediaResponse ToContract(UploadedMediaDto dto)
    {
        return new UploadedMediaResponse(
            dto.MediaId,
            dto.Url,
            dto.FileName,
            dto.ContentType,
            dto.SizeBytes);
    }

    public static Generated.EventResultResponse ToContract(EventResultDto dto)
    {
        return new Generated.EventResultResponse(
            dto.CompetitorId.ToString(),
            dto.CompetitorName,
            dto.Country,
            dto.HeatOla1.HasValue ? (float)dto.HeatOla1.Value : null,
            dto.HeatOla2.HasValue ? (float)dto.HeatOla2.Value : null,
            dto.HeatScoreTotal.HasValue ? (float)dto.HeatScoreTotal.Value : null,
            dto.Id.ToString(),
            dto.LigaPoints,
            dto.Place,
            dto.PrizeUsd.HasValue ? (float)dto.PrizeUsd.Value : null);
    }

    public static Generated.PrizeDistributionRow ToContract(PrizeDistributionRowDto dto)
    {
        return new Generated.PrizeDistributionRow(dto.PlaceLabel, (float)dto.PrizeUsd);
    }

    public static EventResultUpsertItem ToEventResultUpsertItem(Generated.EventResultRequest request)
    {
        return new EventResultUpsertItem(
            ParseGuid(request.CompetitorId, "competitorId"),
            request.Place,
            request.LigaPoints,
            request.PrizeUsd.HasValue ? (decimal)request.PrizeUsd.Value : null,
            request.HeatOla1.HasValue ? (decimal)request.HeatOla1.Value : null,
            request.HeatOla2.HasValue ? (decimal)request.HeatOla2.Value : null);
    }

    public static Generated.CircuitResponse ToContract(CircuitDto dto)
    {
        return new Generated.CircuitResponse(
            dto.CompetidoresCount,
            dto.CreatedAtUtc,
            dto.Descripcion ?? string.Empty,
            ToGeneratedCircuitStatus(dto.Estado),
            dto.EventsCount,
            dto.Id.ToString(),
            dto.LastSyncAt,
            ToGeneratedCircuitModalidad(dto.Modalidad),
            dto.Nombre,
            ToGeneratedCircuitRegion(dto.Region),
            dto.SurfScoresCode ?? string.Empty,
            dto.Temporada,
            (float)dto.TotalPrizeUsd,
            dto.UpdatedAtUtc);
    }

    public static Generated.EventListResponse ToContract(PagedResult<EventDto> result)
    {
        return new Generated.EventListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.EventResponse ToContract(EventDto dto)
    {
        return new Generated.EventResponse(
            ToGeneratedEventAccessType(dto.AccessType),
            dto.Auspiciador,
            dto.CapacidadMaxima,
            dto.CircuitId.ToString(),
            dto.Ciudad,
            dto.CreatedAtUtc,
            dto.EnrolledCount,
            ToGeneratedEventStatusAdmin(dto.Estado),
            ToGeneratedEventType(dto.EventType),
            dto.FechaFin,
            dto.FechaInicio,
            dto.Id.ToString(),
            dto.ImagenUrl,
            dto.Lugar,
            dto.Nombre,
            dto.Pais,
            dto.Playa,
            (float)dto.PrizeAmountUsd,
            dto.Stars,
            ToGeneratedEventStatusPublic(dto.StatusPublic),
            dto.SurfScoresCode ?? string.Empty,
            dto.UpdatedAtUtc);
    }

    public static Generated.Response4 ToContract(IReadOnlyCollection<CategoryDto> categories)
    {
        return new Generated.Response4(categories.Select(ToContract).ToList());
    }

    public static Generated.CategoryResponse ToContract(CategoryDto dto)
    {
        var contract = new Generated.CategoryResponse(
            dto.AgeRestriction,
            dto.BestResultsCount,
            dto.CreatedAtUtc,
            dto.Descripcion ?? string.Empty,
            ToGeneratedCategoryGender(dto.Gender),
            dto.Id.ToString(),
            dto.MaxAge,
            (float)dto.MembresiaAnualUsd,
            (float)dto.MembresiaPorEventoUsd,
            dto.MinAge,
            dto.Nombre,
            ToGeneratedCategoryStatus(dto.Status),
            dto.SuccessorCategory is null ? null : new Generated.SuccessorCategory(dto.SuccessorCategory.Id.ToString(), dto.SuccessorCategory.Nombre),
            dto.SuccessorCategoryId?.ToString(),
            dto.SurfScoresCode);

        contract.AdditionalProperties["orden"] = dto.Orden;
        return contract;
    }

    public static Generated.EventCategoryListResponse ToContract(EventCategoryListDto dto)
    {
        return new Generated.EventCategoryListResponse(dto.Data.Select(ToContract).ToList(), dto.UseCircuitTariffs);
    }

    public static Generated.Response5 ToContract(IReadOnlyCollection<CategoryTariffDto> tariffs)
    {
        return new Generated.Response5(tariffs.Select(ToContract).ToList());
    }

    public static Generated.TariffResponse ToContract(CategoryTariffDto dto)
    {
        return new Generated.TariffResponse(dto.Active, (float)dto.Cop, dto.StarLevel, (float)dto.Usd);
    }

    public static Generated.EventCategoryListResponse ToUpdatedEventCategoriesContract(EventCategoryListDto dto)
    {
        return new Generated.EventCategoryListResponse(dto.Data.Select(ToContract).ToList(), dto.UseCircuitTariffs);
    }

    public static Generated.EventCategoryResponse ToContract(EventCategoryDto dto)
    {
        var contract = new Generated.EventCategoryResponse(
            dto.Capacidad,
            dto.CategoryId.ToString(),
            dto.CategoryName,
            dto.CustomTariffUsd.HasValue ? (float)dto.CustomTariffUsd.Value : null,
            (float)dto.EffectiveTariffUsd,
            dto.EnrolledCount,
            ToGeneratedCategoryGender(dto.Gender),
            dto.Stars);

        contract.AdditionalProperties["membresiaAnualUsd"] = (float)dto.MembresiaAnualUsd;
        contract.AdditionalProperties["membresiaPorEventoUsd"] = (float)dto.MembresiaPorEventoUsd;
        return contract;
    }

    public static Generated.CompetitorListResponse ToContract(PagedResult<CompetitorDto> result)
    {
        return new Generated.CompetitorListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.MembershipListResponse ToContract(PagedResult<MembershipDto> result)
    {
        return new Generated.MembershipListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.MembershipResponse ToContract(MembershipDto dto)
    {
        return new Generated.MembershipResponse(
            dto.ClubFederacion,
            dto.CompetidoresAfiliados,
            dto.CreatedAt,
            dto.EmailContacto,
            ToGeneratedMembershipStatus(dto.Estado),
            dto.Id.ToString(),
            dto.InicioVigencia,
            dto.Pais,
            ToGeneratedMembershipPlan(dto.Plan),
            dto.Vencimiento);
    }

    public static Generated.CompetitorResponse ToContract(CompetitorDto dto)
    {
        var contract = new Generated.CompetitorResponse(
            dto.Apellido,
            dto.Club,
            dto.CreatedAtUtc,
            dto.Email,
            dto.FechaNacimiento,
            dto.Federacion,
            ToGeneratedCompetitorGender(dto.Genero),
            dto.Id.ToString(),
            ToContract(dto.License),
            dto.Nombre,
            dto.NumeroCamiseta,
            dto.Pais,
            dto.Patrocinadores,
            dto.PhotoUrl,
            ToGeneratedCompetitorPostura(dto.Postura),
            dto.SurfScoresCode,
            ToGeneratedCompetitorShirtSize(dto.TallaCamiseta),
            dto.Telefono);

        contract.AdditionalProperties["hasIdentityDocument"] = dto.HasIdentityDocument;

        return contract;
    }

    public static Generated.LicenseInfo ToContract(CompetitorLicenseDto dto)
    {
        return new Generated.LicenseInfo(
            dto.EnabledCategories.ToList(),
            dto.ExpirationDate,
            dto.Number,
            dto.NumberLong,
            ToGeneratedLicenseStatus(dto.Status));
    }

    public static Generated.NotificationPreferencesResponse ToContract(NotificationPreferencesDto dto)
    {
        return new Generated.NotificationPreferencesResponse(
            dto.Email,
            dto.Inscripciones,
            dto.Push,
            dto.Resultados,
            dto.Tokens);
    }

    public static CompetitorFineResponse ToContract(CompetitorFineDto dto)
    {
        return new CompetitorFineResponse(
            dto.Id.ToString(),
            dto.CompetitorId.ToString(),
            dto.AmountUsd,
            dto.Reason,
            dto.Notes,
            dto.Status.ToString(),
            dto.CreatedByUserId.ToString(),
            dto.CreatedAtUtc,
            dto.UpdatedAtUtc);
    }

    public static Generated.InscriptionListResponse ToContract(PagedResult<CompetitorInscriptionDto> result)
    {
        return new Generated.InscriptionListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.AdminInscriptionListResponse ToContract(PagedResult<AdminInscriptionRowDto> result)
    {
        return new Generated.AdminInscriptionListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.AdminInscriptionRow ToContract(AdminInscriptionRowDto dto)
    {
        var contract = new Generated.AdminInscriptionRow(
            dto.Categoria,
            dto.CompetitorId.ToString(),
            dto.Country,
            ToGeneratedInscriptionStatusAdmin(dto.EstadoAdmin),
            dto.EventoNombre,
            dto.Federacion,
            dto.FullName,
            dto.Id.ToString(),
            dto.InscripcionDate,
            dto.LicenciaNumber,
            (float)dto.MontoUsd,
            dto.Notas,
            ToGeneratedPaymentMethod(dto.PaymentMethod),
            dto.Ranking2025,
            dto.Ranking2026,
            dto.SequentialNumber,
            dto.TransaccionId);

        ApplyMembershipExtension(contract.AdditionalProperties, dto.MembershipPlan, dto.MembershipFeeUsd);
        return contract;
    }

    public static Generated.InscriptionResponse ToContract(InscriptionDto dto)
    {
        var contract = new Generated.InscriptionResponse(
            new Generated.Category(dto.Category.Id.ToString(), dto.Category.Nombre),
            new Generated.Circuit(dto.Circuit.Id.ToString(), dto.Circuit.Nombre),
            new Generated.Competitor(dto.Competitor.Country, dto.Competitor.FullName, dto.Competitor.Id.ToString()),
            ToGeneratedInscriptionStatusAdmin(dto.EstadoAdmin),
            ToGeneratedInscriptionStatusCompetitor(dto.EstadoCompetidor),
            new Generated.Event(dto.Event.Id.ToString(), dto.Event.Lugar, dto.Event.Nombre),
            dto.Id.ToString(),
            dto.InscripcionAt,
            (float)dto.BaseAmountUsd,
            dto.AdministrativeFeeUsd.HasValue ? (float)dto.AdministrativeFeeUsd.Value : null,
            (float)dto.MontoUsd,
            ToGeneratedPaymentMethod(dto.PaymentMethod),
            dto.Resultado,
            dto.ReglamentoAceptado,
            dto.RiesgosAceptados,
            dto.ShirtNumber,
            dto.TransaccionId,
            dto.UsoImagenAceptado);

        ApplyMembershipExtension(contract.AdditionalProperties, dto.MembershipPlan, dto.MembershipFeeUsd);
        return contract;
    }

    private static void ApplyMembershipExtension(IDictionary<string, object> additionalProperties, MembershipPlanOption? plan, decimal? feeUsd)
    {
        if (plan.HasValue)
        {
            additionalProperties["membershipPlan"] = plan.Value.ToString();
        }

        if (feeUsd.HasValue)
        {
            additionalProperties["membershipFeeUsd"] = (float)feeUsd.Value;
        }
    }

    public static Generated.InscriptionResponse ToContract(CompetitorInscriptionDto dto)
    {
        var contract = new Generated.InscriptionResponse(
            new Generated.Category(dto.CategoryId, dto.CategoryNombre),
            new Generated.Circuit(dto.CircuitId, dto.CircuitNombre),
            new Generated.Competitor(string.Empty, string.Empty, dto.CompetitorId),
            ToGeneratedInscriptionStatusAdmin(dto.EstadoAdmin),
            ToGeneratedInscriptionStatusCompetitor(dto.EstadoCompetidor),
            new Generated.Event(dto.EventId, dto.EventLugar, dto.EventNombre),
            dto.Id.ToString(),
            dto.InscripcionAt,
            (float)dto.BaseAmountUsd,
            dto.AdministrativeFeeUsd.HasValue ? (float)dto.AdministrativeFeeUsd.Value : null,
            (float)dto.MontoUsd,
            ToGeneratedPaymentMethod(dto.PaymentMethod),
            dto.Resultado,
            dto.ReglamentoAceptado,
            dto.RiesgosAceptados,
            dto.ShirtNumber,
            dto.TransaccionId,
            dto.UsoImagenAceptado);

        ApplyMembershipExtension(contract.AdditionalProperties, dto.MembershipPlan, dto.MembershipFeeUsd);
        return contract;
    }

    public static Generated.PointsHistoryResponse ToContract(CompetitorPointsHistoryDto dto)
    {
        return new Generated.PointsHistoryResponse(
            dto.Attribution,
            dto.CategoryId,
            dto.CompetitorId.ToString(),
            dto.Data.Select(ToContract).ToList(),
            ToContract(dto.Stats),
            dto.Temporada);
    }

    public static Generated.PointsHistoryEntry ToContract(CompetitorPointsHistoryEntryDto dto)
    {
        return new Generated.PointsHistoryEntry(
            dto.Categoria,
            dto.Cuenta,
            dto.EventoId,
            dto.EventoNombre,
            dto.FechaFin,
            dto.FechaInicio,
            dto.Puesto,
            dto.Puntos,
            dto.Stars,
            dto.Ubicacion);
    }

    public static Generated.Stats ToContract(CompetitorPointsHistoryStatsDto dto)
    {
        return new Generated.Stats(
            dto.EventosDisputados,
            dto.MejorResultado,
            dto.MejorResultadoEvento,
            dto.Posicion,
            dto.PuntosAcumulados,
            dto.TotalEventos);
    }

    public static Generated.Response6 ToContract(IReadOnlyCollection<CompetitorCalendarEventDto> data)
    {
        return new Generated.Response6(data.Select(ToContract).ToList());
    }

    public static Generated.CalendarEventResponse ToContract(CompetitorCalendarEventDto dto)
    {
        return new Generated.CalendarEventResponse(
            dto.Categoria,
            dto.EventId,
            dto.FechaFin,
            dto.FechaInicio,
            ParseInscriptionStatusCompetitor(dto.InscriptionStatus),
            dto.Lugar,
            dto.Nombre,
            dto.Stars);
    }

    public static Generated.PaymentListResponse ToContract(PagedResult<PaymentDto> result)
    {
        return new Generated.PaymentListResponse(
            result.Items.Select(ToContract).ToList(),
            new Generated.PaginationMeta(result.CurrentPage, result.ItemsPerPage, result.TotalItems, result.TotalPages));
    }

    public static Generated.PaymentResponse ToContract(PaymentDto dto)
    {
        return new Generated.PaymentResponse(
            dto.Categoria,
            dto.Competidor,
            dto.CreatedAt,
            ToGeneratedPaymentStatusAdmin(dto.Estado),
            dto.Evento,
            dto.Fecha,
            dto.Id.ToString(),
            ToGeneratedPaymentMethod(dto.Metodo),
            (float)dto.MontoUsd,
            dto.TransaccionId);
    }

    public static Generated.PaymentKpiResponse ToContract(PaymentKpiDto dto)
    {
        return new Generated.PaymentKpiResponse(
            new Generated.MembresiasActivas((double)dto.MembresiasActivas.AmountUsd, dto.MembresiasActivas.Count),
            new Generated.PagoPaypalConfirmados((double)dto.PagoPaypalConfirmados.AmountUsd, dto.PagoPaypalConfirmados.Count),
            new Generated.PagosPlayaValidados((double)dto.PagosPlayaValidados.AmountUsd, dto.PagosPlayaValidados.Count, dto.PagosPlayaValidados.PendingCount),
            dto.TendenciaPercent,
            (float)dto.TotalRecaudadoMes);
    }

    public static Generated.BeachTokenPendingResponse ToContract(BeachTokenPendingDto dto)
    {
        return new Generated.BeachTokenPendingResponse(
            dto.Message,
            dto.RequestId.ToString(),
            Generated.BeachTokenPendingResponseStatus.Pending);
    }

    public static Generated.BeachTokenRedeemResponse ToContract(BeachTokenRedeemResultDto dto)
    {
        return new Generated.BeachTokenRedeemResponse(
            dto.Categoria,
            dto.Evento,
            Generated.BeachTokenRedeemResponseFinancialStatus.Pendiente,
            (double)dto.MontoUsd,
            dto.Reference,
            Generated.BeachTokenRedeemResponseStatus.Success);
    }

    public static Generated.BeachTokenAdminResponse ToContract(BeachTokenAdminDto dto)
    {
        var contract = new Generated.BeachTokenAdminResponse(
            (double)dto.AmountUsd,
            dto.Category,
            dto.CompetitorEmail,
            dto.CompetitorName,
            dto.Event,
            dto.ExpiracionAt,
            dto.GeneradoAt,
            dto.Id.ToString(),
            ToGeneratedTokenHistoryStatus(dto.Status),
            dto.TokenCode,
            dto.UsadoEn);

        contract.AdditionalProperties["baseAmountUsd"] = (double)dto.BaseAmountUsd;
        contract.AdditionalProperties["administrativeFeeUsd"] = (double)dto.AdministrativeFeeUsd;
        contract.AdditionalProperties["membershipFeeUsd"] = (double)dto.MembershipFeeUsd;
        return contract;
    }

    public static Generated.BeachTokenAdminListResponse ToContract(BeachTokenAdminListDto dto)
    {
        return new Generated.BeachTokenAdminListResponse(
            new Generated.DailyStats(dto.DailyStats.ApprovedToday, dto.DailyStats.PendingCount, dto.DailyStats.RejectedToday),
            dto.History.Select(ToContract).ToList(),
            new Generated.PaginationMeta(
                dto.Pagination.CurrentPage,
                dto.Pagination.ItemsPerPage,
                dto.Pagination.TotalItems,
                dto.Pagination.TotalPages),
            dto.PendingRequests.Select(ToContract).ToList());
    }

    public static Generated.RankingResponse ToContract(RankingDto dto)
    {
        return new Generated.RankingResponse(
            "Results by SurfScores.com",
            dto.CachedAtUtc,
            dto.CategoryId.ToString(),
            dto.CategoryName,
            dto.Entries.Select(ToContract).ToList(),
            new Generated.PaginationMeta(
                dto.Pagination.CurrentPage,
                dto.Pagination.ItemsPerPage,
                dto.Pagination.TotalItems,
                dto.Pagination.TotalPages),
            dto.RankedEvents.Select(x => new Generated.RankedEvent(x.Id.ToString(), x.Location, x.Name)).ToList(),
            dto.Year);
    }

    public static Generated.RankingEntry ToContract(RankingEntryDto dto)
    {
        return new Generated.RankingEntry(
            dto.CompetitorId?.ToString(),
            dto.Country,
            dto.EventPoints.Select(x => new Generated.RankingEventPoints(x.Counts, x.EventId.ToString(), x.Points)).ToList(),
            dto.Events, dto.Name, dto.PhotoUrl, dto.Points, dto.Pos, dto.Variation);
    }

    public static Generated.Response7 ToContract(IReadOnlyCollection<RankingCategoryAvailabilityDto> categories)
    {
        return new Generated.Response7(
            categories.Select(x => new Generated.Data(x.AvailableYears.ToList(), x.CategoryId.ToString(), x.CategoryName)).ToList());
    }

    public static Generated.Response8 ToContract(SurfScoresSyncResultDto dto)
    {
        return new Generated.Response8(dto.CircuitCode, dto.RecordsUpdated, dto.SyncedAtUtc);
    }

    public static CreateCircuitCommand ToCommand(Generated.CircuitRequest request)
    {
        return new CreateCircuitCommand(
            request.Nombre,
            request.Temporada,
            NormalizeOptional(request.Descripcion),
            ToDomainCircuitRegion(request.Region),
            ToDomainCircuitModalidad(request.Modalidad),
            ToDomainCircuitStatus(request.Estado),
            NormalizeOptional(request.SurfScoresCode));
    }

    public static RegisterUserCommand ToCommand(Generated.RegisterRequest request)
    {
        return new RegisterUserCommand(
            request.Email,
            request.Password,
            request.Nombre,
            request.Apellido,
            ToDomainUserType(request.Tipo),
            request.Pais,
            ToDomainPreferredLanguage(request.IdiomaPreferido),
            request.Newsletter,
            request.Terminos,
            request.Reglamento,
            request.FechaNacimiento == default ? null : request.FechaNacimiento,
            ToNullableDomainCompetitorGender(request.Genero),
            request.Telefono,
            request.Club,
            ToNullableDomainCompetitorPostura(request.Postura),
            ToNullableDomainCompetitorShirtSize(request.TallaCamiseta),
            request.Federacion,
            request.Patrocinadores,
            null);
    }

    public static LoginUserCommand ToCommand(Generated.LoginRequest request)
    {
        return new LoginUserCommand(request.Email, request.Password, request.RememberMe);
    }

    public static CreateArticleCommand ToCommand(Generated.ArticleRequest request)
    {
        return new CreateArticleCommand(
            request.Titulo,
            request.Resumen,
            ReadAdditionalString(request.AdditionalProperties, "content") ?? request.Resumen,
            ToDomainArticleCategory(request.Categoria),
            request.Autor,
            request.AutorTitulo,
            request.ImagenUrl,
            request.Tags,
            request.Featured,
            ReadAdditionalBool(request.AdditionalProperties, "showRankingWidget"),
            request.RelatedEventId);
    }

    public static CreateAdminUserCommand ToCommand(Generated.AdminUserRequest request)
    {
        return new CreateAdminUserCommand(
            request.Nombre,
            request.Apellido,
            request.Email,
            ToDomainAdminRole(request.Rol),
            request.SendInvitationEmail);
    }

    public static UpdateAdminUserCommand ToCommand(Guid userId, Generated.AdminUserUpdateRequest request)
    {
        return new UpdateAdminUserCommand(
            userId,
            ToDomainAdminRole(request.Rol),
            ToDomainAdminUserStatus(request.Status));
    }

    public static UpdateArticleCommand ToCommand(string slug, Generated.ArticleRequest request)
    {
        return new UpdateArticleCommand(
            slug,
            request.Titulo,
            request.Resumen,
            ReadAdditionalString(request.AdditionalProperties, "content") ?? request.Resumen,
            ToDomainArticleCategory(request.Categoria),
            request.Autor,
            request.AutorTitulo,
            request.ImagenUrl,
            request.Tags,
            request.Featured,
            ReadAdditionalBool(request.AdditionalProperties, "showRankingWidget"),
            request.RelatedEventId);
    }

    public static UpdateCircuitCommand ToCommand(Guid circuitId, Generated.CircuitRequest request)
    {
        return new UpdateCircuitCommand(
            circuitId,
            request.Nombre,
            request.Temporada,
            NormalizeOptional(request.Descripcion),
            ToDomainCircuitRegion(request.Region),
            ToDomainCircuitModalidad(request.Modalidad),
            ToDomainCircuitStatus(request.Estado),
            NormalizeOptional(request.SurfScoresCode));
    }

    public static CreateEventCommand ToCommand(Generated.EventRequest request)
    {
        return new CreateEventCommand(
            ParseGuid(request.CircuitId, "circuitId"),
            request.Nombre,
            request.FechaInicio,
            request.FechaFin,
            request.Pais,
            request.Ciudad,
            request.Playa,
            NormalizeOptional(request.Auspiciador),
            request.Stars,
            request.CapacidadMaxima,
            (decimal)request.PrizeAmountUsd,
            NormalizeOptional(request.ImagenUrl),
            NormalizeOptional(request.SurfScoresCode),
            ToDomainEventType(request.EventType),
            ToDomainEventAccessType(request.AccessType),
            ToDomainEventStatusAdmin(request.Estado));
    }

    public static CreateCategoryCommand ToCommand(Generated.CategoryRequest request)
    {
        return new CreateCategoryCommand(
            request.Nombre,
            NormalizeOptional(request.Descripcion),
            ToDomainCategoryGender(request.Gender),
            request.AgeRestriction,
            request.MinAge,
            request.MaxAge,
            ParseNullableGuid(request.SuccessorCategoryId, "successorCategoryId"),
            ToDomainCategoryStatus(request.Status),
            (decimal)request.MembresiaAnualUsd,
            (decimal)request.MembresiaPorEventoUsd,
            request.BestResultsCount ?? Domain.Entities.Category.DefaultBestResultsCount,
            NormalizeOptional(request.SurfScoresCode),
            ReadAdditionalInt(request.AdditionalProperties, "orden") ?? 0);
    }

    public static UpdateCategoryCommand ToCommand(Guid categoryId, Generated.CategoryRequest request)
    {
        return new UpdateCategoryCommand(
            categoryId,
            request.Nombre,
            NormalizeOptional(request.Descripcion),
            ToDomainCategoryGender(request.Gender),
            request.AgeRestriction,
            request.MinAge,
            request.MaxAge,
            ParseNullableGuid(request.SuccessorCategoryId, "successorCategoryId"),
            ToDomainCategoryStatus(request.Status),
            (decimal)request.MembresiaAnualUsd,
            (decimal)request.MembresiaPorEventoUsd,
            request.BestResultsCount ?? Domain.Entities.Category.DefaultBestResultsCount,
            NormalizeOptional(request.SurfScoresCode),
            ReadAdditionalInt(request.AdditionalProperties, "orden") ?? 0);
    }

    public static CreateCompetitorCommand ToCommand(Generated.CompetitorRequest request)
    {
        return new CreateCompetitorCommand(
            request.Nombre,
            request.Apellido,
            request.Email,
            request.FechaNacimiento,
            ToDomainCompetitorGender(request.Genero),
            request.Pais,
            request.Telefono,
            request.Club,
            ToDomainCompetitorPostura(request.Postura),
            ToDomainCompetitorShirtSize(request.TallaCamiseta),
            request.NumeroCamiseta,
            request.Patrocinadores,
            request.Federacion,
            null);
    }

    public static UpdateCompetitorCommand ToCommand(Guid competitorId, Generated.CompetitorRequest request)
    {
        return new UpdateCompetitorCommand(
            competitorId,
            request.Nombre,
            request.Apellido,
            request.Email,
            request.FechaNacimiento,
            ToDomainCompetitorGender(request.Genero),
            request.Pais,
            request.Telefono,
            request.Club,
            ToDomainCompetitorPostura(request.Postura),
            ToDomainCompetitorShirtSize(request.TallaCamiseta),
            request.NumeroCamiseta,
            request.Patrocinadores,
            request.Federacion,
            null);
    }

    public static CreateMembershipCommand ToCommand(Generated.MembershipRequest request)
    {
        return new CreateMembershipCommand(
            request.ClubFederacion,
            request.Pais,
            ToDomainMembershipPlan(request.Plan),
            request.InicioVigencia,
            request.Vencimiento,
            request.EmailContacto);
    }

    public static UpdateMembershipCommand ToCommand(Guid membershipId, Generated.MembershipRequest request)
    {
        return new UpdateMembershipCommand(
            membershipId,
            request.ClubFederacion,
            request.Pais,
            ToDomainMembershipPlan(request.Plan),
            request.InicioVigencia,
            request.Vencimiento,
            request.EmailContacto);
    }

    public static CreateInscriptionCommand ToCommand(Generated.InscriptionRequest request)
    {
        return new CreateInscriptionCommand(
            ParseGuid(request.CompetitorId, "competitorId"),
            ParseGuid(request.EventId, "eventId"),
            ParseGuid(request.CategoryId, "categoryId"),
            NormalizeOptional(request.ShirtNumber),
            ToDomainPaymentMethod(request.PaymentMethod),
            ToDomainMembershipPlanOption(ReadAdditionalString(request.AdditionalProperties, "membershipPlan")),
            request.Reglamento,
            request.RiesgosAceptados,
            request.UsoImagenAceptado);
    }

    private static MembershipPlanOption? ToDomainMembershipPlanOption(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return NormalizeEnumText(value) switch
        {
            "anual" => MembershipPlanOption.Anual,
            "porevento" => MembershipPlanOption.PorEvento,
            _ => throw new ValidationException(
                "La solicitud contiene errores de validacion.",
                [new ValidationError("membershipPlan", $"El plan de membresia '{value}' no es valido. Usa 'Anual' o 'PorEvento'.")])
        };
    }

    public static UpdateInscriptionCommand ToCommand(Guid inscriptionId, Generated.InscriptionUpdateRequest request)
    {
        return new UpdateInscriptionCommand(
            inscriptionId,
            NormalizeOptional(request.ShirtNumber),
            ToDomainInscriptionStatusAdmin(request.EstadoAdmin),
            NormalizeOptional(request.Notes));
    }

    public static CreatePaymentCommand ToCommand(Generated.PaymentRequest request)
    {
        return new CreatePaymentCommand(
            ParseGuid(request.InscriptionId, "inscriptionId"),
            ToDomainPaymentMethod(request.Method),
            (decimal)request.AmountUsd,
            request.TransactionId);
    }

    public static UpdatePaymentCommand ToCommand(Guid paymentId, Generated.PaymentUpdateRequest request)
    {
        return new UpdatePaymentCommand(
            paymentId,
            ToDomainPaymentStatusAdmin(request.Status),
            NormalizeOptional(request.Notes));
    }

    public static RequestBeachTokenCommand ToBeachTokenRequestCommand(Generated.BeachTokenRequest request)
    {
        return new RequestBeachTokenCommand(ParseGuid(request.InscriptionId, "inscriptionId"));
    }

    public static RedeemBeachTokenCommand ToBeachTokenRedeemCommand(Generated.BeachTokenRedeemRequest request)
    {
        return new RedeemBeachTokenCommand(
            ParseGuid(request.InscriptionId, "inscriptionId"),
            request.TokenCode);
    }

    public static RejectBeachTokenCommand ToRejectBeachTokenCommand(Guid tokenId, Generated.Body4 request)
    {
        return new RejectBeachTokenCommand(tokenId, request.Reason);
    }

    public static UpdateEventCommand ToCommand(Guid eventId, Generated.EventRequest request)
    {
        return new UpdateEventCommand(
            eventId,
            ParseGuid(request.CircuitId, "circuitId"),
            request.Nombre,
            request.FechaInicio,
            request.FechaFin,
            request.Pais,
            request.Ciudad,
            request.Playa,
            NormalizeOptional(request.Auspiciador),
            request.Stars,
            request.CapacidadMaxima,
            (decimal)request.PrizeAmountUsd,
            NormalizeOptional(request.ImagenUrl),
            NormalizeOptional(request.SurfScoresCode),
            ToDomainEventType(request.EventType),
            ToDomainEventAccessType(request.AccessType),
            ToDomainEventStatusAdmin(request.Estado));
    }

    public static UpdateEventCategoriesCommand ToCommand(Guid eventId, Generated.Body body)
    {
        return new UpdateEventCategoriesCommand(
            eventId,
            body.UseCircuitTariffs,
            body.Categories.Select(x => new EventCategoryUpsertItem(
                ParseGuid(x.CategoryId, "categoryId"),
                x.Stars,
                x.CustomTariffUsd.HasValue ? (decimal)x.CustomTariffUsd.Value : null,
                x.Capacidad))
            .ToList());
    }

    public static CircuitStatus? ToDomainCircuitStatus(Generated.CircuitStatus? value)
    {
        return value.HasValue ? ToDomainCircuitStatus(value.Value) : null;
    }

    public static CircuitStatus? ParseCircuitStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "activo" => CircuitStatus.Activo,
                "borrador" => CircuitStatus.Borrador,
                "archivado" => CircuitStatus.Archivado,
                "proximo" => CircuitStatus.Proximo,
                _ => throw new ValidationException("Estado de circuito invalido.", [new ValidationError("status", "Estado de circuito invalido.")])
            };
    }

    public static CircuitStatus ToDomainCircuitStatus(Generated.CircuitStatus value)
    {
        return value switch
        {
            Generated.CircuitStatus.Activo => CircuitStatus.Activo,
            Generated.CircuitStatus.Borrador => CircuitStatus.Borrador,
            Generated.CircuitStatus.Archivado => CircuitStatus.Archivado,
            Generated.CircuitStatus.Próximo => CircuitStatus.Proximo,
            _ => throw new ValidationException("Estado de circuito invalido.", [new ValidationError("estado", "Estado de circuito invalido.")])
        };
    }

    public static CircuitModalidad? ToDomainCircuitModalidad(Generated.CircuitModalidad? value)
    {
        return value.HasValue ? ToDomainCircuitModalidad(value.Value) : null;
    }

    public static CircuitModalidad? ParseCircuitModalidad(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "shortboard" => CircuitModalidad.Shortboard,
                "longboard" => CircuitModalidad.Longboard,
                "mixed" => CircuitModalidad.Mixed,
                _ => throw new ValidationException("Modalidad invalida.", [new ValidationError("modalidad", "Modalidad invalida.")])
            };
    }

    public static CircuitModalidad ToDomainCircuitModalidad(Generated.CircuitModalidad value)
    {
        return value switch
        {
            Generated.CircuitModalidad.Shortboard => CircuitModalidad.Shortboard,
            Generated.CircuitModalidad.Longboard => CircuitModalidad.Longboard,
            Generated.CircuitModalidad.Mixed => CircuitModalidad.Mixed,
            _ => throw new ValidationException("Modalidad invalida.", [new ValidationError("modalidad", "Modalidad invalida.")])
        };
    }

    public static CircuitRegion ToDomainCircuitRegion(Generated.CircuitRegion value)
    {
        return value switch
        {
            Generated.CircuitRegion.Latinoamérica => CircuitRegion.Latinoamerica,
            Generated.CircuitRegion.América_del_Sur => CircuitRegion.AmericaDelSur,
            Generated.CircuitRegion.América_Central => CircuitRegion.AmericaCentral,
            Generated.CircuitRegion.América_del_Norte => CircuitRegion.AmericaDelNorte,
            _ => throw new ValidationException("Region invalida.", [new ValidationError("region", "Region invalida.")])
        };
    }

    public static EventStatusPublic? ToDomainEventStatusPublic(Generated.EventStatusPublic? value)
    {
        return value.HasValue ? ToDomainEventStatusPublic(value.Value) : null;
    }

    public static CategoryStatus? ParseCategoryStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "activo" => CategoryStatus.Activo,
                "inactivo" => CategoryStatus.Inactivo,
                _ => throw new ValidationException("Estado de categoria invalido.", [new ValidationError("status", "Estado de categoria invalido.")])
            };
    }

    public static ArticleCategory? ParseArticleCategory(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "resultados" => ArticleCategory.Resultados,
                "circuito" => ArticleCategory.Circuito,
                "entrevista" => ArticleCategory.Entrevista,
                "reglamento" => ArticleCategory.Reglamento,
                "tecnologia" => ArticleCategory.Tecnologia,
                _ => throw new ValidationException("Categoría de artículo inválida.", [new ValidationError("category", "Categoría de artículo inválida.")])
            };
    }

    public static EventStatusPublic? ParseEventStatusPublic(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "inscripcionesabiertas" => EventStatusPublic.InscripcionesAbiertas,
                "proximamente" => EventStatusPublic.Proximamente,
                "completado" => EventStatusPublic.Completado,
                "cerrado" => EventStatusPublic.Cerrado,
                _ => throw new ValidationException("Estado publico invalido.", [new ValidationError("status", "Estado publico invalido.")])
            };
    }

    public static LicenseStatus? ParseLicenseStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "activa" => LicenseStatus.Activa,
                "pendientedevalidacion" => LicenseStatus.PendienteDeValidacion,
                _ => throw new ValidationException("Estado de licencia invalido.", [new ValidationError("licenseStatus", "Estado de licencia invalido.")])
            };
    }

    public static LicenseStatus ToDomainLicenseStatus(Generated.LicenseStatus value)
    {
        return value switch
        {
            Generated.LicenseStatus.Activa => LicenseStatus.Activa,
            Generated.LicenseStatus.Pendiente_de_validación => LicenseStatus.PendienteDeValidacion,
            _ => throw new ValidationException("Estado de licencia invalido.", [new ValidationError("status", "Estado de licencia invalido.")])
        };
    }

    public static InscriptionStatusAdmin? ParseInscriptionStatusAdmin(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "pagado" => InscriptionStatusAdmin.Pagado,
                "pendiente" => InscriptionStatusAdmin.Pendiente,
                _ => throw new ValidationException("Estado de inscripcion invalido.", [new ValidationError("status", "Estado de inscripcion invalido.")])
            };
    }

    public static PaymentStatusAdmin? ParsePaymentStatusAdmin(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "confirmado" => PaymentStatusAdmin.Confirmado,
                "pendiente" => PaymentStatusAdmin.Pendiente,
                _ => throw new ValidationException("Estado de pago invalido.", [new ValidationError("status", "Estado de pago invalido.")])
            };
    }

    public static PaymentMethod? ParsePaymentMethod(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "paypal" => PaymentMethod.Paypal,
                "beach" => PaymentMethod.Beach,
                _ => throw new ValidationException("Metodo de pago invalido.", [new ValidationError("method", "Metodo de pago invalido.")])
            };
    }

    public static MembershipStatus? ParseMembershipStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "activo" => MembershipStatus.Activo,
                "vencepronto" => MembershipStatus.VencePronto,
                _ => throw new ValidationException("Estado de membresia invalido.", [new ValidationError("status", "Estado de membresia invalido.")])
            };
    }

    public static TokenHistoryStatus? ParseTokenHistoryStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeEnumText(value) switch
            {
                "usado" => TokenHistoryStatus.Usado,
                "expirado" => TokenHistoryStatus.Expirado,
                "rechazado" => TokenHistoryStatus.Rechazado,
                "pendiente" => TokenHistoryStatus.Pendiente,
                _ => throw new ValidationException("Estado de token invalido.", [new ValidationError("status", "Estado de token invalido.")])
            };
    }

    public static Guid? ParseOptionalGuid(string? value, string field)
    {
        return string.IsNullOrWhiteSpace(value) ? null : ParseGuid(value, field);
    }

    public static EventStatusPublic ToDomainEventStatusPublic(Generated.EventStatusPublic value)
    {
        return value switch
        {
            Generated.EventStatusPublic.Inscripciones_Abiertas => EventStatusPublic.InscripcionesAbiertas,
            Generated.EventStatusPublic.Próximamente => EventStatusPublic.Proximamente,
            Generated.EventStatusPublic.Completado => EventStatusPublic.Completado,
            Generated.EventStatusPublic.Cerrado => EventStatusPublic.Cerrado,
            _ => throw new ValidationException("Estado publico invalido.", [new ValidationError("status", "Estado publico invalido.")])
        };
    }

    public static EventStatusAdmin ToDomainEventStatusAdmin(Generated.EventStatusAdmin value)
    {
        return value switch
        {
            Generated.EventStatusAdmin.Activo => EventStatusAdmin.Activo,
            Generated.EventStatusAdmin.Próximamente => EventStatusAdmin.Proximo,
            Generated.EventStatusAdmin.Completado => EventStatusAdmin.Completado,
            Generated.EventStatusAdmin.Cancelado => EventStatusAdmin.Cancelado,
            Generated.EventStatusAdmin.Borrador => EventStatusAdmin.Borrador,
            _ => throw new ValidationException("Estado de evento invalido.", [new ValidationError("estado", "Estado de evento invalido.")])
        };
    }

    public static EventAccessType ToDomainEventAccessType(Generated.EventAccessType value)
    {
        return value switch
        {
            Generated.EventAccessType.Abierto => EventAccessType.Abierto,
            Generated.EventAccessType.Restringido => EventAccessType.Restringido,
            Generated.EventAccessType.Solo_invitación => EventAccessType.SoloInvitacion,
            _ => throw new ValidationException("Tipo de acceso invalido.", [new ValidationError("accessType", "Tipo de acceso invalido.")])
        };
    }

    public static EventType ToDomainEventType(Generated.EventType value)
    {
        return value switch
        {
            Generated.EventType.Regular => EventType.Regular,
            Generated.EventType.Prime => EventType.Prime,
            Generated.EventType.SuperPrime => EventType.SuperPrime,
            _ => EventType.Regular
        };
    }

    public static CategoryStatus ToDomainCategoryStatus(Generated.CategoryStatus value)
    {
        return value switch
        {
            Generated.CategoryStatus.Activo => CategoryStatus.Activo,
            Generated.CategoryStatus.Inactivo => CategoryStatus.Inactivo,
            _ => throw new ValidationException("Estado de categoria invalido.", [new ValidationError("status", "Estado de categoria invalido.")])
        };
    }

    public static CategoryGender ToDomainCategoryGender(Generated.CategoryGender value)
    {
        return value switch
        {
            Generated.CategoryGender.Masculino => CategoryGender.Masculino,
            Generated.CategoryGender.Femenino => CategoryGender.Femenino,
            Generated.CategoryGender.Ambos => CategoryGender.Ambos,
            _ => throw new ValidationException("Genero de categoria invalido.", [new ValidationError("gender", "Genero de categoria invalido.")])
        };
    }

    public static CompetitorGender ToDomainCompetitorGender(Generated.CompetitorRequestGenero value)
    {
        return value switch
        {
            Generated.CompetitorRequestGenero.Masculino => CompetitorGender.Masculino,
            Generated.CompetitorRequestGenero.Femenino => CompetitorGender.Femenino,
            Generated.CompetitorRequestGenero.Prefiero_no_indicar => CompetitorGender.PrefieroNoIndicar,
            _ => throw new ValidationException("Genero de competidor invalido.", [new ValidationError("genero", "Genero de competidor invalido.")])
        };
    }

    public static CompetitorPostura ToDomainCompetitorPostura(Generated.Postura value)
    {
        return value switch
        {
            Generated.Postura.Regular => CompetitorPostura.Regular,
            Generated.Postura.Goofy => CompetitorPostura.Goofy,
            _ => throw new ValidationException("Postura invalida.", [new ValidationError("postura", "Postura invalida.")])
        };
    }

    public static CompetitorShirtSize ToDomainCompetitorShirtSize(Generated.ShirtSize value)
    {
        return value switch
        {
            Generated.ShirtSize.XS => CompetitorShirtSize.XS,
            Generated.ShirtSize.S => CompetitorShirtSize.S,
            Generated.ShirtSize.M => CompetitorShirtSize.M,
            Generated.ShirtSize.L => CompetitorShirtSize.L,
            Generated.ShirtSize.XL => CompetitorShirtSize.XL,
            Generated.ShirtSize.XXL => CompetitorShirtSize.XXL,
            _ => throw new ValidationException("Talla de camiseta invalida.", [new ValidationError("tallaCamiseta", "Talla de camiseta invalida.")])
        };
    }

    public static PaymentMethod ToDomainPaymentMethod(Generated.PaymentMethodEnum value)
    {
        return value switch
        {
            Generated.PaymentMethodEnum.Paypal => PaymentMethod.Paypal,
            Generated.PaymentMethodEnum.Beach => PaymentMethod.Beach,
            _ => throw new ValidationException("Metodo de pago invalido.", [new ValidationError("paymentMethod", "Metodo de pago invalido.")])
        };
    }

    public static InscriptionStatusAdmin ToDomainInscriptionStatusAdmin(Generated.InscriptionStatusAdmin value)
    {
        return value switch
        {
            Generated.InscriptionStatusAdmin.Pagado => InscriptionStatusAdmin.Pagado,
            Generated.InscriptionStatusAdmin.Pendiente => InscriptionStatusAdmin.Pendiente,
            _ => throw new ValidationException("Estado admin de la inscripcion invalido.", [new ValidationError("estadoAdmin", "Estado admin de la inscripcion invalido.")])
        };
    }

    public static PaymentStatusAdmin ToDomainPaymentStatusAdmin(Generated.PaymentStatusAdmin value)
    {
        return value switch
        {
            Generated.PaymentStatusAdmin.Confirmado => PaymentStatusAdmin.Confirmado,
            Generated.PaymentStatusAdmin.Pendiente => PaymentStatusAdmin.Pendiente,
            _ => throw new ValidationException("Estado del pago invalido.", [new ValidationError("status", "Estado del pago invalido.")])
        };
    }

    public static UserType ToDomainUserType(Generated.UserType value)
    {
        return value switch
        {
            Generated.UserType.Espectador => UserType.Espectador,
            Generated.UserType.Competidor => UserType.Competidor,
            _ => throw new ValidationException("Tipo de usuario inválido.", [new ValidationError("tipo", "Tipo de usuario inválido.")])
        };
    }

    public static PreferredLanguage ToDomainPreferredLanguage(Generated.PreferredLanguage value)
    {
        return value switch
        {
            Generated.PreferredLanguage.Español => PreferredLanguage.Espanol,
            Generated.PreferredLanguage.Português => PreferredLanguage.Portugues,
            Generated.PreferredLanguage.English => PreferredLanguage.English,
            _ => throw new ValidationException("Idioma preferido inválido.", [new ValidationError("idiomaPreferido", "Idioma preferido inválido.")])
        };
    }

    public static ArticleCategory ToDomainArticleCategory(Generated.ArticleCategory value)
    {
        return value switch
        {
            Generated.ArticleCategory.Resultados => ArticleCategory.Resultados,
            Generated.ArticleCategory.Circuito => ArticleCategory.Circuito,
            Generated.ArticleCategory.Entrevista => ArticleCategory.Entrevista,
            Generated.ArticleCategory.Reglamento => ArticleCategory.Reglamento,
            Generated.ArticleCategory.Tecnología => ArticleCategory.Tecnologia,
            _ => throw new ValidationException("Categoría de artículo inválida.", [new ValidationError("categoria", "Categoría de artículo inválida.")])
        };
    }

    public static AdminRole ToDomainAdminRole(Generated.AdminRole value)
    {
        return value switch
        {
            Generated.AdminRole.Super_Admin => AdminRole.SuperAdmin,
            Generated.AdminRole.Admin => AdminRole.Admin,
            Generated.AdminRole.Árbitro => AdminRole.Arbitro,
            Generated.AdminRole.Revisor => AdminRole.Revisor,
            _ => throw new ValidationException("Rol administrativo inválido.", [new ValidationError("rol", "Rol administrativo inválido.")])
        };
    }

    public static AdminUserStatus ToDomainAdminUserStatus(Generated.AdminUserStatus value)
    {
        return value switch
        {
            Generated.AdminUserStatus.Activo => AdminUserStatus.Activo,
            Generated.AdminUserStatus.Inactivo => AdminUserStatus.Inactivo,
            _ => throw new ValidationException("Estado de usuario administrativo inválido.", [new ValidationError("status", "Estado de usuario administrativo inválido.")])
        };
    }

    public static MembershipPlan ToDomainMembershipPlan(Generated.MembershipPlan value)
    {
        return value switch
        {
            Generated.MembershipPlan.Mensual => MembershipPlan.Mensual,
            Generated.MembershipPlan.Por_evento => MembershipPlan.PorEvento,
            _ => throw new ValidationException("Plan de membresia invalido.", [new ValidationError("plan", "Plan de membresia invalido.")])
        };
    }

    private static CompetitorGender? ToNullableDomainCompetitorGender(Generated.CategoryGender value)
    {
        return value switch
        {
            Generated.CategoryGender.Masculino => CompetitorGender.Masculino,
            Generated.CategoryGender.Femenino => CompetitorGender.Femenino,
            Generated.CategoryGender.Ambos => null,
            _ => null
        };
    }

    private static CompetitorPostura? ToNullableDomainCompetitorPostura(Generated.Postura value)
    {
        return value switch
        {
            Generated.Postura.Regular => CompetitorPostura.Regular,
            Generated.Postura.Goofy => CompetitorPostura.Goofy,
            _ => null
        };
    }

    private static CompetitorShirtSize? ToNullableDomainCompetitorShirtSize(Generated.ShirtSize value)
    {
        return value switch
        {
            Generated.ShirtSize.XS => CompetitorShirtSize.XS,
            Generated.ShirtSize.S => CompetitorShirtSize.S,
            Generated.ShirtSize.M => CompetitorShirtSize.M,
            Generated.ShirtSize.L => CompetitorShirtSize.L,
            Generated.ShirtSize.XL => CompetitorShirtSize.XL,
            Generated.ShirtSize.XXL => CompetitorShirtSize.XXL,
            _ => null
        };
    }

    private static Generated.CircuitStatus ToGeneratedCircuitStatus(CircuitStatus value)
    {
        return value switch
        {
            CircuitStatus.Activo => Generated.CircuitStatus.Activo,
            CircuitStatus.Borrador => Generated.CircuitStatus.Borrador,
            CircuitStatus.Archivado => Generated.CircuitStatus.Archivado,
            CircuitStatus.Proximo => Generated.CircuitStatus.Próximo,
            _ => Generated.CircuitStatus.Borrador
        };
    }

    private static Generated.CircuitModalidad ToGeneratedCircuitModalidad(CircuitModalidad value)
    {
        return value switch
        {
            CircuitModalidad.Shortboard => Generated.CircuitModalidad.Shortboard,
            CircuitModalidad.Longboard => Generated.CircuitModalidad.Longboard,
            CircuitModalidad.Mixed => Generated.CircuitModalidad.Mixed,
            _ => Generated.CircuitModalidad.Shortboard
        };
    }

    private static Generated.CircuitRegion ToGeneratedCircuitRegion(CircuitRegion value)
    {
        return value switch
        {
            CircuitRegion.Latinoamerica => Generated.CircuitRegion.Latinoamérica,
            CircuitRegion.AmericaDelSur => Generated.CircuitRegion.América_del_Sur,
            CircuitRegion.AmericaCentral => Generated.CircuitRegion.América_Central,
            CircuitRegion.AmericaDelNorte => Generated.CircuitRegion.América_del_Norte,
            _ => Generated.CircuitRegion.Latinoamérica
        };
    }

    private static Generated.EventStatusAdmin ToGeneratedEventStatusAdmin(EventStatusAdmin value)
    {
        return value switch
        {
            EventStatusAdmin.Activo => Generated.EventStatusAdmin.Activo,
            EventStatusAdmin.Proximo => Generated.EventStatusAdmin.Próximamente,
            EventStatusAdmin.Completado => Generated.EventStatusAdmin.Completado,
            EventStatusAdmin.Cancelado => Generated.EventStatusAdmin.Cancelado,
            EventStatusAdmin.Borrador => Generated.EventStatusAdmin.Borrador,
            _ => Generated.EventStatusAdmin.Borrador
        };
    }

    private static Generated.EventStatusPublic ToGeneratedEventStatusPublic(EventStatusPublic value)
    {
        return value switch
        {
            EventStatusPublic.InscripcionesAbiertas => Generated.EventStatusPublic.Inscripciones_Abiertas,
            EventStatusPublic.Proximamente => Generated.EventStatusPublic.Próximamente,
            EventStatusPublic.Completado => Generated.EventStatusPublic.Completado,
            EventStatusPublic.Cerrado => Generated.EventStatusPublic.Cerrado,
            _ => Generated.EventStatusPublic.Cerrado
        };
    }

    private static Generated.EventAccessType ToGeneratedEventAccessType(EventAccessType value)
    {
        return value switch
        {
            EventAccessType.Abierto => Generated.EventAccessType.Abierto,
            EventAccessType.Restringido => Generated.EventAccessType.Restringido,
            EventAccessType.SoloInvitacion => Generated.EventAccessType.Solo_invitación,
            _ => Generated.EventAccessType.Abierto
        };
    }

    private static Generated.EventType ToGeneratedEventType(EventType value)
    {
        return value switch
        {
            EventType.Regular => Generated.EventType.Regular,
            EventType.Prime => Generated.EventType.Prime,
            EventType.SuperPrime => Generated.EventType.SuperPrime,
            _ => Generated.EventType.Regular
        };
    }

    private static Generated.CategoryStatus ToGeneratedCategoryStatus(CategoryStatus value)
    {
        return value switch
        {
            CategoryStatus.Activo => Generated.CategoryStatus.Activo,
            CategoryStatus.Inactivo => Generated.CategoryStatus.Inactivo,
            _ => Generated.CategoryStatus.Activo
        };
    }

    private static Generated.CategoryGender ToGeneratedCategoryGender(CategoryGender value)
    {
        return value switch
        {
            CategoryGender.Masculino => Generated.CategoryGender.Masculino,
            CategoryGender.Femenino => Generated.CategoryGender.Femenino,
            CategoryGender.Ambos => Generated.CategoryGender.Ambos,
            _ => Generated.CategoryGender.Ambos
        };
    }

    private static Generated.CompetitorRequestGenero ToGeneratedCompetitorGender(CompetitorGender value)
    {
        return value switch
        {
            CompetitorGender.Masculino => Generated.CompetitorRequestGenero.Masculino,
            CompetitorGender.Femenino => Generated.CompetitorRequestGenero.Femenino,
            CompetitorGender.PrefieroNoIndicar => Generated.CompetitorRequestGenero.Prefiero_no_indicar,
            _ => Generated.CompetitorRequestGenero.Prefiero_no_indicar
        };
    }

    private static Generated.Postura ToGeneratedCompetitorPostura(CompetitorPostura value)
    {
        return value switch
        {
            CompetitorPostura.Regular => Generated.Postura.Regular,
            CompetitorPostura.Goofy => Generated.Postura.Goofy,
            _ => Generated.Postura.Regular
        };
    }

    private static Generated.ShirtSize ToGeneratedCompetitorShirtSize(CompetitorShirtSize value)
    {
        return value switch
        {
            CompetitorShirtSize.XS => Generated.ShirtSize.XS,
            CompetitorShirtSize.S => Generated.ShirtSize.S,
            CompetitorShirtSize.M => Generated.ShirtSize.M,
            CompetitorShirtSize.L => Generated.ShirtSize.L,
            CompetitorShirtSize.XL => Generated.ShirtSize.XL,
            CompetitorShirtSize.XXL => Generated.ShirtSize.XXL,
            _ => Generated.ShirtSize.M
        };
    }

    private static Generated.LicenseStatus ToGeneratedLicenseStatus(LicenseStatus value)
    {
        return value switch
        {
            LicenseStatus.Activa => Generated.LicenseStatus.Activa,
            LicenseStatus.PendienteDeValidacion => Generated.LicenseStatus.Pendiente_de_validación,
            _ => Generated.LicenseStatus.Pendiente_de_validación
        };
    }

    private static Generated.PaymentMethodEnum ToGeneratedPaymentMethod(PaymentMethod value)
    {
        return value switch
        {
            PaymentMethod.Paypal => Generated.PaymentMethodEnum.Paypal,
            PaymentMethod.Beach => Generated.PaymentMethodEnum.Beach,
            _ => Generated.PaymentMethodEnum.Paypal
        };
    }

    private static Generated.PaymentStatusAdmin ToGeneratedPaymentStatusAdmin(PaymentStatusAdmin value)
    {
        return value switch
        {
            PaymentStatusAdmin.Confirmado => Generated.PaymentStatusAdmin.Confirmado,
            PaymentStatusAdmin.Pendiente => Generated.PaymentStatusAdmin.Pendiente,
            _ => Generated.PaymentStatusAdmin.Pendiente
        };
    }

    private static Generated.TokenHistoryStatus ToGeneratedTokenHistoryStatus(TokenHistoryStatus value)
    {
        return value switch
        {
            TokenHistoryStatus.Usado => Generated.TokenHistoryStatus.Usado,
            TokenHistoryStatus.Expirado => Generated.TokenHistoryStatus.Expirado,
            TokenHistoryStatus.Rechazado => Generated.TokenHistoryStatus.Rechazado,
            TokenHistoryStatus.Pendiente => Generated.TokenHistoryStatus.Pendiente,
            _ => Generated.TokenHistoryStatus.Pendiente
        };
    }

    private static Generated.MembershipPlan ToGeneratedMembershipPlan(MembershipPlan value)
    {
        return value switch
        {
            MembershipPlan.Mensual => Generated.MembershipPlan.Mensual,
            MembershipPlan.PorEvento => Generated.MembershipPlan.Por_evento,
            _ => Generated.MembershipPlan.Mensual
        };
    }

    private static Generated.MembershipStatus ToGeneratedMembershipStatus(MembershipStatus value)
    {
        return value switch
        {
            MembershipStatus.Activo => Generated.MembershipStatus.Activo,
            MembershipStatus.VencePronto => Generated.MembershipStatus.Vence_pronto,
            _ => Generated.MembershipStatus.Activo
        };
    }

    private static Generated.InscriptionStatusAdmin ToGeneratedInscriptionStatusAdmin(InscriptionStatusAdmin value)
    {
        return value switch
        {
            InscriptionStatusAdmin.Pagado => Generated.InscriptionStatusAdmin.Pagado,
            InscriptionStatusAdmin.Pendiente => Generated.InscriptionStatusAdmin.Pendiente,
            _ => Generated.InscriptionStatusAdmin.Pendiente
        };
    }

    private static Generated.InscriptionStatusCompetitor ToGeneratedInscriptionStatusCompetitor(InscriptionStatusCompetitor value)
    {
        return value switch
        {
            InscriptionStatusCompetitor.Confirmado => Generated.InscriptionStatusCompetitor.Confirmado,
            InscriptionStatusCompetitor.Pendiente => Generated.InscriptionStatusCompetitor.Pendiente,
            InscriptionStatusCompetitor.Completado => Generated.InscriptionStatusCompetitor.Completado,
            _ => Generated.InscriptionStatusCompetitor.Pendiente
        };
    }

    private static Generated.UserType ToGeneratedUserType(UserType value)
    {
        return value switch
        {
            UserType.Espectador => Generated.UserType.Espectador,
            UserType.Competidor => Generated.UserType.Competidor,
            _ => Generated.UserType.Espectador
        };
    }

    private static Generated.ArticleCategory ToGeneratedArticleCategory(ArticleCategory value)
    {
        return value switch
        {
            ArticleCategory.Resultados => Generated.ArticleCategory.Resultados,
            ArticleCategory.Circuito => Generated.ArticleCategory.Circuito,
            ArticleCategory.Entrevista => Generated.ArticleCategory.Entrevista,
            ArticleCategory.Reglamento => Generated.ArticleCategory.Reglamento,
            ArticleCategory.Tecnologia => Generated.ArticleCategory.Tecnología,
            _ => Generated.ArticleCategory.Circuito
        };
    }

    private static Generated.AdminRole ToGeneratedAdminRole(AdminRole value)
    {
        return value switch
        {
            AdminRole.SuperAdmin => Generated.AdminRole.Super_Admin,
            AdminRole.Admin => Generated.AdminRole.Admin,
            AdminRole.Arbitro => Generated.AdminRole.Árbitro,
            AdminRole.Revisor => Generated.AdminRole.Revisor,
            _ => Generated.AdminRole.Admin
        };
    }

    private static Generated.AdminUserStatus ToGeneratedAdminUserStatus(AdminUserStatus value)
    {
        return value switch
        {
            AdminUserStatus.Activo => Generated.AdminUserStatus.Activo,
            AdminUserStatus.Inactivo => Generated.AdminUserStatus.Inactivo,
            _ => Generated.AdminUserStatus.Activo
        };
    }

    private static Generated.PermissionLevel ToGeneratedPermissionLevel(PermissionLevel value)
    {
        return value switch
        {
            PermissionLevel.Full => Generated.PermissionLevel.Full,
            PermissionLevel.ReadOnly => Generated.PermissionLevel.ReadOnly,
            PermissionLevel.None => Generated.PermissionLevel.None,
            _ => Generated.PermissionLevel.None
        };
    }

    private static Generated.AdminModule ToGeneratedAdminModule(AdminModule value)
    {
        return value switch
        {
            AdminModule.Dashboard => Generated.AdminModule.Dashboard,
            AdminModule.Usuarios => Generated.AdminModule.Usuarios,
            AdminModule.Circuitos => Generated.AdminModule.Circuitos,
            AdminModule.Eventos => Generated.AdminModule.Eventos,
            AdminModule.Categorias => Generated.AdminModule.Categorías,
            AdminModule.Inscritos => Generated.AdminModule.Inscritos,
            AdminModule.Pagos => Generated.AdminModule.Pagos,
            AdminModule.Tokens => Generated.AdminModule.Tokens,
            AdminModule.Configuracion => Generated.AdminModule.Configuración,
            _ => Generated.AdminModule.Dashboard
        };
    }

    public static AdminModule ToDomainAdminModule(Generated.AdminModule value)
    {
        return value switch
        {
            Generated.AdminModule.Dashboard => AdminModule.Dashboard,
            Generated.AdminModule.Usuarios => AdminModule.Usuarios,
            Generated.AdminModule.Circuitos => AdminModule.Circuitos,
            Generated.AdminModule.Eventos => AdminModule.Eventos,
            Generated.AdminModule.Categorías => AdminModule.Categorias,
            Generated.AdminModule.Inscritos => AdminModule.Inscritos,
            Generated.AdminModule.Pagos => AdminModule.Pagos,
            Generated.AdminModule.Tokens => AdminModule.Tokens,
            Generated.AdminModule.Configuración => AdminModule.Configuracion,
            _ => throw new ValidationException(
                "El modulo especificado no es valido.",
                [new ValidationError("module", "El modulo especificado no es valido.")])
        };
    }

    public static PermissionLevel ToDomainPermissionLevel(Generated.PermissionLevel value)
    {
        return value switch
        {
            Generated.PermissionLevel.Full => PermissionLevel.Full,
            Generated.PermissionLevel.ReadOnly => PermissionLevel.ReadOnly,
            Generated.PermissionLevel.None => PermissionLevel.None,
            _ => throw new ValidationException(
                "El nivel de permiso especificado no es valido.",
                [new ValidationError("level", "El nivel de permiso especificado no es valido.")])
        };
    }

    private static Generated.InscriptionStatusCompetitor ParseInscriptionStatusCompetitor(string value)
    {
        return NormalizeEnumText(value) switch
        {
            "confirmado" => Generated.InscriptionStatusCompetitor.Confirmado,
            "pendiente" => Generated.InscriptionStatusCompetitor.Pendiente,
            "completado" => Generated.InscriptionStatusCompetitor.Completado,
            _ => Generated.InscriptionStatusCompetitor.Pendiente
        };
    }

    public static Guid ParseGuid(string value, string field)
    {
        if (Guid.TryParse(value, out var guid))
        {
            return guid;
        }

        throw new ValidationException(
            "La solicitud contiene errores de validacion.",
            [new ValidationError(field, $"El valor '{value}' no es un GUID valido.")]);
    }

    public static Guid? ParseNullableGuid(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return ParseGuid(value, field);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? ReadAdditionalString(IDictionary<string, object> additionalProperties, string key)
    {
        return additionalProperties.TryGetValue(key, out var rawValue)
            ? rawValue?.ToString()
            : null;
    }

    private static bool ReadAdditionalBool(IDictionary<string, object> additionalProperties, string key)
    {
        if (!additionalProperties.TryGetValue(key, out var rawValue) || rawValue is null)
        {
            return false;
        }

        return rawValue switch
        {
            bool value => value,
            Newtonsoft.Json.Linq.JValue value when value.Type == Newtonsoft.Json.Linq.JTokenType.Boolean => value.ToObject<bool>(),
            _ when bool.TryParse(rawValue.ToString(), out var parsed) => parsed,
            _ => false
        };
    }

    private static int? ReadAdditionalInt(IDictionary<string, object> additionalProperties, string key)
    {
        if (!additionalProperties.TryGetValue(key, out var rawValue) || rawValue is null)
        {
            return null;
        }

        return rawValue switch
        {
            int value => value,
            Newtonsoft.Json.Linq.JValue value when value.Type is Newtonsoft.Json.Linq.JTokenType.Integer or Newtonsoft.Json.Linq.JTokenType.Float => value.ToObject<int>(),
            _ when int.TryParse(rawValue.ToString(), out var parsed) => parsed,
            _ => null
        };
    }

    public static BulkImportResponse ToContract(BulkImportResultDto dto)
    {
        return new BulkImportResponse(
            dto.ProcessedRows,
            dto.CreatedCount,
            dto.UpdatedCount,
            dto.Errors.Select(x => new BulkImportErrorResponse(x.RowNumber, x.Message)).ToList(),
            dto.ErrorLogFile);
    }

    private static string NormalizeEnumText(string value)
    {
        return new string(
            value
                .Trim()
                .ToLowerInvariant()
                .Normalize(System.Text.NormalizationForm.FormD)
                .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                .Where(c => c != ' ' && c != '_' && c != '-')
                .ToArray());
    }
}
