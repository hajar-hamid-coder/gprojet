using Gprojet.Backend.Orchestration.Reporting;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>Déclencheur Quartz des rapports périodiques aux chefs ; la périodicité vient du <see cref="JobDataMap"/> du déclencheur.</summary>
[DisallowConcurrentExecution]
public sealed partial class RapportPlanifieJob(RapportsPlanifiesOrchestrator orchestrateur, ILogger<RapportPlanifieJob> journal) : IJob
{
    public const string ClePeriodicite = "periodicite";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var periodicite = context.MergedJobDataMap.GetString(ClePeriodicite) ?? "hebdomadaire";
        var envoyes = await orchestrateur.EnvoyerAsync(periodicite, cancellationToken);
        Termine(journal, periodicite, envoyes);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Rapports {Periodicite} : {Envoyes} courriel(s) envoyé(s).")]
    private static partial void Termine(ILogger journal, string periodicite, int envoyes);
}
