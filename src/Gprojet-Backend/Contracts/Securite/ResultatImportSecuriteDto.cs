namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Import d'un rapport : tickets créés, constats déjà connus ignorés (dédoublonnage).</summary>
public sealed record ResultatImportSecuriteDto(int Creees, int Doublons);
