namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Ligne de l'historique des générations : version du modèle générée, nombre de fichiers, statut, durée, déclencheur (ni chemin absolu ni secret).</summary>
public sealed record ExecutionGenerationDto(
    Guid Id,
    Guid ModeleId,
    int VersionModele,
    Guid LanceurId,
    string LanceurNom,
    DateTimeOffset DateExecution,
    StatutExecutionDto Statut,
    int? NbFichiers,
    long? DureeMs);
