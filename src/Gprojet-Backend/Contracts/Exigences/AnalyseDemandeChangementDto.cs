namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Analyse d'impact : texte et charge en jours-homme (0 à <see cref="LimitesExigences.ImpactMaxJh"/>).</summary>
public sealed record AnalyseDemandeChangementDto(string AnalyseImpact, decimal ImpactChargeJh);
