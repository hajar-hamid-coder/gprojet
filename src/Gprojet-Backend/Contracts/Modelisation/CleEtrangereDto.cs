namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Clé étrangère du MLD persisté ; <see cref="PatteSourceId"/> : patte de l'entité référencée (null pour le lien d'héritage TPT).</summary>
public sealed record CleEtrangereDto(
    Guid Id,
    string Nom,
    string ColonneNom,
    string TableReferenceeSchemaBd,
    string TableReferenceeNom,
    string ColonneReferenceeNom,
    RegleSuppressionDto OnDelete,
    Guid? PatteSourceId);
