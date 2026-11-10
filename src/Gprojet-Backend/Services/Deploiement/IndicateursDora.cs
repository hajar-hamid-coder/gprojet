namespace Gprojet.Backend.Services.Deploiement;

/// <summary>Résultat du calcul DORA (voir <see cref="CalculateurDora"/>) ; durées en heures, taux entre 0 et 1, null si non calculable.</summary>
public sealed record IndicateursDora(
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
    string? Classement);
