namespace Gprojet.Backend.Contracts.Generation;

/// <summary>
/// Rapport d'une prévisualisation ou d'une application : fichiers par statut, écrits, supprimés, conflits et suppressions en attente de confirmation,
/// refus d'écriture, erreurs de génération (rien n'est alors écrit), durée.
/// </summary>
public sealed record RapportRegenerationDto(
    IReadOnlyDictionary<StatutRegenerationDto, int> Compteurs,
    IReadOnlyList<string> Ecrits,
    IReadOnlyList<string> Supprimes,
    IReadOnlyList<string> Conflits,
    IReadOnlyList<string> SuppressionsProposees,
    IReadOnlyList<string> Refus,
    IReadOnlyList<ErreurGenerationDto> Erreurs,
    long DureeMs);
