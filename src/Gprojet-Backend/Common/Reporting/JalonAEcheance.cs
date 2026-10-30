namespace Gprojet.Backend.Common.Reporting;

/// <summary>Jalon non atteint ni annulé d'un projet visible, prévu dans les 90 jours ; <paramref name="Horizon"/> = 30, 60 ou 90.</summary>
public sealed record JalonAEcheance(
    Guid JalonId,
    Guid ProjetId,
    string ProjetCode,
    string Libelle,
    DateOnly DatePrevue,
    int JoursRestants,
    int Horizon);
