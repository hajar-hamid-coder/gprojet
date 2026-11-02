namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Référence stable à une entité ou une énumération dans un fichier d'échange : code du module et nom technique (jamais un identifiant).</summary>
public sealed record ReferenceElementDto(string Module, string NomTechnique);
