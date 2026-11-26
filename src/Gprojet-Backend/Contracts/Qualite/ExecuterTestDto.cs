namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Résultat d'une exécution ; <see cref="EtapeEnEchec"/> (rang à partir de 1) n'a de sens que pour un échec.</summary>
public sealed record ExecuterTestDto(StatutDExecutionTest Statut, string? Commentaire = null, short? EtapeEnEchec = null, int? DureeMs = null);
