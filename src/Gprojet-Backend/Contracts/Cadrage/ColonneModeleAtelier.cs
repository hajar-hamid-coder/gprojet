namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Colonne (zone) d'un modèle d'atelier : <see cref="Code"/> est la valeur stockée dans le groupe des post-its ; <see cref="Libelle"/> est le libellé français (note de cadrage).</summary>
public sealed record ColonneModeleAtelier(string Code, string Libelle);
