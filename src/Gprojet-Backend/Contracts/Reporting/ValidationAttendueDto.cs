namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Décision de fin de phase attendue d'un valideur.</summary>
public sealed record ValidationAttendueDto(Guid ValidationId, Guid ProjetId, string ProjetCode, string PhaseNom, string ValideurNom, int JoursDAttente);
