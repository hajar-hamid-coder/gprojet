namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record MethodeDto(
    Guid Id,
    Guid EntiteId,
    string Nom,
    string TypeRetour,
    VisibiliteDto Visibilite,
    CoucheCibleDto CoucheCible,
    bool EstAsync,
    bool EstStatique,
    string? Description,
    short Ordre,
    uint Version,
    IReadOnlyList<ParametreMethodeDto> Parametres);
