namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Attribut d'un index : il doit appartenir à l'entité de l'index.</summary>
public sealed record SaisieIndexAttributDto(Guid AttributId, short Ordre = 1, uint Version = 0);
