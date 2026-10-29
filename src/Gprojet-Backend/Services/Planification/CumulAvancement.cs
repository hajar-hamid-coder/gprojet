namespace Gprojet.Backend.Services.Planification;

/// <summary>Charge (h), reste à faire (h) et avancement (0 à 100) d'une tâche, d'une phase ou d'un projet.</summary>
public sealed record CumulAvancement(decimal ChargeH, decimal ResteH, decimal Pct);
