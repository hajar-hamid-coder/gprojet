namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>
/// Indicateurs DORA d'un environnement sur une fenêtre glissante de <see cref="Jours"/> jours. Les valeurs sont <c>null</c> quand elles ne sont pas calculables
/// (aucun déploiement, aucun rétablissement). Durées en heures ; <see cref="TauxEchec"/> entre 0 et 1.
/// <see cref="Classement"/> : Elite, Eleve, Moyen, Faible ou null (faute de données).
/// </summary>
public sealed record IndicateursDoraDto(
    int Jours,
    int DeploiementsReussis,
    double? DeploiementsParSemaine,
    double? DelaiLivraisonMedianH,
    double? DelaiLivraisonMoyenH,
    int DeploiementsTermines,
    int Echecs,
    double? TauxEchec,
    int Retablissements,
    double? TempsRetablissementMedianH,
    string? Classement,
    Guid EnvironnementId = default,
    string? EnvironnementNom = null);
