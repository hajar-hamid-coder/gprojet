namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="ResponsableNom">Prénom et nom du responsable, null s'il n'y en a pas.</param>
/// <param name="Effectif">Agents actifs rattachés directement à l'entité (sous-entités non comptées).</param>
/// <param name="Version">Jeton de concurrence (xmin) à renvoyer à chaque modification.</param>
public sealed record EntiteOrganisationnelleDto(
    Guid Id,
    string Code,
    string Libelle,
    string? Sigle,
    NiveauOrganigramme Niveau,
    Guid? ParentId,
    Guid? ResponsableId,
    string Chemin,
    bool Actif,
    string? ResponsableNom,
    int Effectif,
    uint Version);
