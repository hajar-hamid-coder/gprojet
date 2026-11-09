namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>
/// État d'un environnement : version déployée (dernier déploiement réussi), santé de la dernière sonde (OK/KO, code HTTP, latence, motif générique)
/// et lien vers les journaux (pipeline du dernier déploiement réussi).
/// </summary>
public sealed record EtatEnvironnementDto(
    Guid EnvironnementId,
    string? VersionDeployee,
    DateTimeOffset? DeployeLe,
    string? JournauxUrl,
    EtatDeSante Sante,
    int? CodeHttp,
    int? LatenceMs,
    DateTimeOffset? DerniereSondeLe,
    string? Motif);
