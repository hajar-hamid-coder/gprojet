namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Table du MLD persisté, de source entité ou association, avec ses colonnes (par ordre) et ses clés étrangères.</summary>
public sealed record TableBdDto(
    Guid Id,
    string SchemaBd,
    string Nom,
    Guid? EntiteSourceId,
    Guid? AssociationSourceId,
    bool EstTableAssociation,
    bool EstSurchargee,
    IReadOnlyList<ColonneDto> Colonnes,
    IReadOnlyList<CleEtrangereDto> ClesEtrangeres);
