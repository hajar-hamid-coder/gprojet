namespace Gprojet.Backend.Common;

/// <summary>Résultat d'une vérification de chaîne : nombre de lignes relues et première rupture (null si intègre).</summary>
public sealed record ResultatVerificationChaine(long LignesVerifiees, RuptureChaine? Rupture);
