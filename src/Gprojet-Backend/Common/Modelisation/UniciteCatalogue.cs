namespace Gprojet.Backend.Common.Modelisation;

/// <summary>Contrainte ou index unique sur des colonnes (hors clé primaire).</summary>
public sealed record UniciteCatalogue(string Nom, IReadOnlyList<string> Colonnes);
