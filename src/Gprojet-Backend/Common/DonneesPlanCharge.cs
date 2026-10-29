namespace Gprojet.Backend.Common;

/// <summary>
/// Données brutes du plan de charge pour une période : agents, absences, tâches à charge, heures hors projet saisies par agent
/// (feuilles SOUMISE, VALIDEE et VERROUILLEE) et paramètres (capacité hebdomadaire par défaut, seuils d'occupation en %).
/// </summary>
public sealed record DonneesPlanCharge(
    IReadOnlyList<AgentPlanCharge> Agents,
    IReadOnlyList<AbsencePlanCharge> Absences,
    IReadOnlyList<TachePlanCharge> Taches,
    IReadOnlyDictionary<Guid, decimal> HorsProjetH,
    decimal CapaciteHebdoDefautH,
    decimal SeuilSousChargePct,
    decimal SeuilSurchargePct);
