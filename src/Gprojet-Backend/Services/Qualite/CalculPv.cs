using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Qualite;

/// <summary>Calcul pur du PV de recette.</summary>
public static class CalculPv
{
    /// <summary>Dernier passage de chaque cas : le dernier résultat (hors « non exécuté », ordre de la liste = chronologique), sinon le passage en attente.</summary>
    public static IReadOnlyList<ExecutionTest> DernieresExecutions(IEnumerable<ExecutionTest> executions) =>
        [.. executions.GroupBy(e => e.CasTestId).Select(g => g.LastOrDefault(e => e.Statut != StatutExecutionTest.NonExecute) ?? g.Last())];
}
