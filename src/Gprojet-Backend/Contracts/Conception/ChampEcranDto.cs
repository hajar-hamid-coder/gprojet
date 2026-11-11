namespace Gprojet.Backend.Contracts.Conception;

public sealed record ChampEcranDto(
    Guid Id,
    Guid EcranId,
    int Ordre,
    string Libelle,
    string NomTechnique,
    TypeDeChamp TypeChamp,
    bool EstObligatoire,
    string? RegleValidation,
    string? Source,
    Guid? AttributId,
    ContraintesChampDto Contraintes);
