namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Modèle d'atelier : type et colonnes prédéfinies du tableau blanc.</summary>
public sealed record ModeleAtelier(TypeDAtelier Type, IReadOnlyList<ColonneModeleAtelier> Colonnes);
