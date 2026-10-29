namespace Gprojet.Backend.Services.Planification;

/// <summary>Dates et charge d'une tâche (ou agrégat d'une phase) à un instant donné.</summary>
public sealed record PhotoPlanning(DateOnly? Debut, DateOnly? Fin, decimal? ChargeH);
