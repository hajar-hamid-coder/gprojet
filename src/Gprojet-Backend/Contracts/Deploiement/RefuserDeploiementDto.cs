namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>Refus d'un déploiement PROD en attente ; le motif (facultatif) est conservé dans le commentaire de l'exécution.</summary>
public sealed record RefuserDeploiementDto(string? Motif);
