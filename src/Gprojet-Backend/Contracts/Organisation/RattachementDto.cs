namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="DateFin">Null : rattachement en cours (au plus un par agent).</param>
public sealed record RattachementDto(Guid Id, Guid EntiteId, string EntiteCode, string EntiteLibelle, DateOnly DateDebut, DateOnly? DateFin, string? Motif);
