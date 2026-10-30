namespace Gprojet.Backend.Common.Reporting;

/// <summary>Décision de fin de phase attendue (phase EN_VALIDATION d'un projet visible), attente en jours calendaires depuis l'ouverture du niveau.</summary>
public sealed record ValidationEnAttente(
    Guid ValidationId,
    Guid PhaseId,
    string PhaseNom,
    Guid ProjetId,
    string ProjetCode,
    Guid ValideurId,
    string ValideurNom,
    short Tour,
    short OrdreNiveau,
    int JoursDAttente);
