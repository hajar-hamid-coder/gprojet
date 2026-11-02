namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Méthode d'une entité du format d'échange.</summary>
public sealed record MethodeEchangeDto(
    string Nom,
    string TypeRetour,
    VisibiliteDto Visibilite,
    CoucheCibleDto CoucheCible,
    bool EstAsync,
    bool EstStatique,
    short Ordre,
    IReadOnlyList<ParametreMethodeEchangeDto> Parametres,
    string? Description = null);
