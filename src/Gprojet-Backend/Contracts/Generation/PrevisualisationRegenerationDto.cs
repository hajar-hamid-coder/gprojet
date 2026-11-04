namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Plan de régénération fichier par fichier (diffs compris) et son rapport ; rien n'a été écrit.</summary>
public sealed record PrevisualisationRegenerationDto(IReadOnlyList<ElementRegenerationDto> Elements, RapportRegenerationDto Rapport);
