using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Common;

/// <summary>Ligne de l'historique des générations (lecture) : <see cref="Rapport"/> est le JSON enregistré, sans chemin absolu.</summary>
public sealed record ExecutionGenerationResume(
    Guid Id,
    Guid ModeleId,
    int VersionModele,
    Guid LanceurId,
    string LanceurNom,
    DateTimeOffset DateExecution,
    StatutExecution Statut,
    int? NbFichiers,
    string? Rapport);
