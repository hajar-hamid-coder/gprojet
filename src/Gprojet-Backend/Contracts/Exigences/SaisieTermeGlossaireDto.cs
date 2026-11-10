namespace Gprojet.Backend.Contracts.Exigences;

public sealed record SaisieTermeGlossaireDto(string Terme, string Definition, string? Synonymes = null);
