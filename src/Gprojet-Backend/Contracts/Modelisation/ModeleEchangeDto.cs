namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Modèle complet au format d'échange JSON versionné (<see cref="FormatEchangeModele"/>) : les éléments se référencent par noms techniques et codes,
/// jamais par identifiant ; ni numéro de version, ni statut, ni horodatage (l'import crée toujours une nouvelle version BROUILLON).
/// </summary>
public sealed record ModeleEchangeDto(
    int FormatVersion,
    string Nom,
    string NamespaceRacine,
    IReadOnlyList<ModuleEchangeDto> Modules,
    IReadOnlyList<AssociationEchangeDto> Associations,
    string? Description = null);
