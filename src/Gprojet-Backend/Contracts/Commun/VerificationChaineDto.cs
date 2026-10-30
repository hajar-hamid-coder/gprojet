namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Résultat de la vérification de la chaîne d'empreintes ; Rupture est null quand la chaîne est intègre.</summary>
public sealed record VerificationChaineDto(bool Integre, long LignesVerifiees, RuptureChaineDto? Rupture);
