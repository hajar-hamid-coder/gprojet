namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record ValeurEnumerationDto(Guid Id, Guid EnumerationId, string Code, string Libelle, int? Valeur, short Ordre, uint Version);
