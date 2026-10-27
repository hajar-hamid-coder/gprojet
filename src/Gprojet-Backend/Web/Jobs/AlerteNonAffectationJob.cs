using Gprojet.Backend.Orchestration.Projets;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>
/// Déclencheur Quartz du contrôle quotidien des affectations en attente. Placé dans Web (et non dans Infrastructure, qui ne peut
/// dépendre de l'Orchestration) : il ne fait qu'appeler l'orchestrateur, où vit la logique testable sans Quartz.
/// </summary>
[DisallowConcurrentExecution]
public sealed partial class AlerteNonAffectationJob(AlertesAffectationOrchestrator orchestrateur, ILogger<AlerteNonAffectationJob> journal) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var alertes = await orchestrateur.AlerterAsync(cancellationToken);
        Termine(journal, alertes);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Contrôle des affectations en attente : {Alertes} alerte(s) émise(s).")]
    private static partial void Termine(ILogger journal, int alertes);
}
