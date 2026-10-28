namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Démarrage d'une tâche (passage au premier statut EN_COURS atteignable de son workflow). En mode d'ordonnancement SOUPLE,
/// <see cref="Justification"/> est obligatoire quand un prédécesseur n'est pas prêt ; elle est alors tracée en dérogation.
/// </summary>
public sealed record DemarrerTacheDto(uint Version, string? Justification = null);
