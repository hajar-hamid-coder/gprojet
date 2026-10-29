namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Décision du valideur sur une feuille SOUMISE ; un rejet exige un motif.</summary>
public sealed record DeciderFeuilleTempsDto(bool Valider, string? Motif = null);
