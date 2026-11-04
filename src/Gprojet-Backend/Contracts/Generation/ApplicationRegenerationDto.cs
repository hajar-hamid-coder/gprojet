namespace Gprojet.Backend.Contracts.Generation;

/// <summary>
/// Demande d'application : chemins (relatifs, tels que prévisualisés) dont l'utilisateur confirme l'écrasement (CONFLIT) ou la suppression
/// (SUPPRIME_DU_MODELE). Tout autre conflit ou suppression reste en attente.
/// </summary>
public sealed record ApplicationRegenerationDto(IReadOnlyList<string> CheminsConfirmes);
