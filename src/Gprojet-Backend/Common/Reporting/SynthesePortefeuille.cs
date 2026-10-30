using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Common.Reporting;

/// <summary>Synthèse du portefeuille visible : nombre de projets par statut, type (code), priorité et météo ; seules les valeurs présentes figurent.</summary>
public sealed record SynthesePortefeuille(
    int Total,
    IReadOnlyDictionary<StatutProjet, int> ParStatut,
    IReadOnlyDictionary<string, int> ParType,
    IReadOnlyDictionary<Priorite, int> ParPriorite,
    IReadOnlyDictionary<Meteo, int> ParMeteo);
