using Gprojet.Backend.Orchestration.Deploiement;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>Déclencheur Quartz de la sonde de santé des environnements (période : <c>Deploiement:IntervalleSondeSecondes</c>).</summary>
[DisallowConcurrentExecution]
public sealed partial class SondeEnvironnementsJob(EnvironnementOrchestrator orchestrateur, ILogger<SondeEnvironnementsJob> journal) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var n = await orchestrateur.SonderTousAsync(cancellationToken);
        Termine(journal, n);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Sonde de santé : {Environnements} environnement(s) sondé(s).")]
    private static partial void Termine(ILogger journal, int environnements);
}
