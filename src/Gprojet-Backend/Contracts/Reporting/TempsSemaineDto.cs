namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Temps saisi sur la semaine commençant le <paramref name="Debut"/>, en jours-homme, face à la capacité hebdomadaire.</summary>
public sealed record TempsSemaineDto(DateOnly Debut, decimal SaisiJ, decimal CapaciteJ);
