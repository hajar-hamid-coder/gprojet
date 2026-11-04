namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Résultat de l'enregistrement d'une surcharge : le template enregistré, ou (<see cref="Echec"/>) les erreurs du rendu d'essai (rien n'est enregistré).</summary>
public sealed record EnregistrementTemplateDto(TemplateGenerationDto? Template, ErreursGenerationDto? Echec);
