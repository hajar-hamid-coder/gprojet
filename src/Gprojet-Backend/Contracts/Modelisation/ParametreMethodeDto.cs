namespace Gprojet.Backend.Contracts.Modelisation;

public sealed record ParametreMethodeDto(Guid Id, Guid MethodeId, string Nom, string Type, short Ordre, bool EstOptionnel, string? ValeurDefaut, uint Version);
