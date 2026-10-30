namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Jalon prévu dans les 90 jours ; <paramref name="Horizon"/> = 30, 60 ou 90.</summary>
public sealed record JalonProcheDto(Guid JalonId, Guid ProjetId, string ProjetCode, string Libelle, DateOnly DatePrevue, int JoursRestants, int Horizon);
