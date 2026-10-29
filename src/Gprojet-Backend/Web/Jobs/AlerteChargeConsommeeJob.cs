using Gprojet.Backend.Orchestration.Temps;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>Déclencheur Quartz du contrôle quotidien de la charge consommée (H-120) : appelle l'orchestrateur, où vit la logique testable sans Quartz.</summary>
[DisallowConcurrentExecution]
public sealed partial class AlerteChargeConsommeeJob(AlertesChargeOrchestrator orchestrateur, ILogger<AlerteChargeConsommeeJob> journal) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var alertes = await orchestrateur.AlerterAsync(cancellationToken);
        Termine(journal, alertes);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Contrôle de la charge consommée : {Alertes} alerte(s) émise(s).")]
    private static partial void Termine(ILogger journal, int alertes);
}
