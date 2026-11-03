namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Ce que l'utilisateur courant peut faire du circuit de validation d'un modèle : soumettre (écriture) et décider (chef de projet ou architecte).</summary>
public sealed record EtatValidationModeleDto(bool PeutSoumettre, bool PeutDecider);
