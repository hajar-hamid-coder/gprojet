namespace Gprojet.Backend.Contracts.Planification;

public sealed record PhotoPlanningDto(DateOnly? Debut, DateOnly? Fin, decimal? ChargeH);
