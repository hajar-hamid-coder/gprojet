namespace Gprojet.Backend.Contracts.Exigences;

public sealed record TermeGlossaireDto(Guid Id, Guid ProjetId, string Terme, string Definition, string? Synonymes);
