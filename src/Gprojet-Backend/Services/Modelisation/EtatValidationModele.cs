namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Ce que l'acteur peut faire du circuit de validation : soumettre (droit d'écriture) et décider (chef de projet ou architecte).</summary>
public sealed record EtatValidationModele(bool PeutSoumettre, bool PeutDecider);
