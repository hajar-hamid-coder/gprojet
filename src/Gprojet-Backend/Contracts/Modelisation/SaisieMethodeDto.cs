namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieMethodeDto(
    string Nom,
    string TypeRetour = "void",
    VisibiliteDto Visibilite = VisibiliteDto.Public,
    CoucheCibleDto CoucheCible = CoucheCibleDto.Service,
    bool EstAsync = true,
    bool EstStatique = false,
    string? Description = null,
    short Ordre = 1,
    uint Version = 0);
