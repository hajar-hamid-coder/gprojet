namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record ModuleDto(Guid Id, Guid ModeleId, string Code, string Nom, string SchemaBd, string Namespace, short Ordre, uint Version);
