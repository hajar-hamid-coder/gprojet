using Gprojet.Backend.Orchestration.Planification;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>Déclencheur Quartz quotidien des règles d'automatisation TICKET_INACTIF : appelle l'orchestrateur, où vit la logique testable sans Quartz.</summary>
[DisallowConcurrentExecution]
public sealed partial class AutomatisationTemporelleJob(AutomatisationOrchestrator orchestrateur, ILogger<AutomatisationTemporelleJob> journal) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var appliquees = await orchestrateur.ExecuterReglesTemporellesAsync(cancellationToken);
        Termine(journal, appliquees);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Règles d'automatisation temporelles : {Appliquees} règle(s) appliquée(s).")]
    private static partial void Termine(ILogger journal, int appliquees);
}
