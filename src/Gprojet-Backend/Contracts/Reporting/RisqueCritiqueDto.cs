namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Risque ouvert dont la criticité (probabilité x impact) atteint le seuil critique.</summary>
public sealed record RisqueCritiqueDto(Guid RisqueId, Guid ProjetId, string ProjetCode, string Titre, short Criticite, DateOnly? Echeance, string? ResponsableNom);
