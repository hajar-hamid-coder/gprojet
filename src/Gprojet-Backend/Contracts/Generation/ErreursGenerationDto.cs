namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Corps des réponses 422 de la génération ZIP (modèle incohérent, template en erreur) et de l'enregistrement d'un template invalide.</summary>
public sealed record ErreursGenerationDto(IReadOnlyList<ErreurGenerationDto> Erreurs);
