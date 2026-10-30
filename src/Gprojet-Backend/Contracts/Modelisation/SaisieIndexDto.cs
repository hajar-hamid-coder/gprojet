namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieIndexDto(string Nom, bool EstUnique = false, uint Version = 0);
