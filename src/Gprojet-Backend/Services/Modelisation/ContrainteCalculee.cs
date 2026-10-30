namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Contrainte UNIQUE (colonnes) ou CHECK (expression SQL) du MLD calculé ; non persistée (le schéma n'a pas de table pour elle).</summary>
public sealed record ContrainteCalculee(string Nom, TypeContrainte Type, IReadOnlyList<string> Colonnes, string? Expression);
