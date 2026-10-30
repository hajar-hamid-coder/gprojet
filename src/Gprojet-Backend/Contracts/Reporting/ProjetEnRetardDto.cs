using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Projet actif en retard (fin prévue dépassée ou tâche en retard) ou en dépassement de charge.</summary>
public sealed record ProjetEnRetardDto(
    Guid Id,
    string Code,
    string Intitule,
    MeteoProjet Meteo,
    decimal AvancementPct,
    DateOnly? DateFinPrevue,
    int JoursDeRetard,
    int TachesEnRetard,
    bool EnDepassement);
