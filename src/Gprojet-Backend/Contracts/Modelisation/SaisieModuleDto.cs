namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record SaisieModuleDto(string Code, string Nom, string SchemaBd, string Namespace, short Ordre = 1, uint Version = 0);
