namespace Gprojet.Backend.Contracts.Conception;

public sealed record ModuleEcransDto(string? Module, IReadOnlyList<NoeudEcranDto> Ecrans);
