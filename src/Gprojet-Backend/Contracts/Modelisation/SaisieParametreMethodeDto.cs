namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieParametreMethodeDto(string Nom, string Type, short Ordre = 1, bool EstOptionnel = false, string? ValeurDefaut = null, uint Version = 0);
