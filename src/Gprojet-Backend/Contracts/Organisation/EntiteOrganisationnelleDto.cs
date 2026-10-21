namespace Gprojet.Backend.Contracts.Organisation;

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
    uint Version);
