using Gprojet.Backend.Orchestration.Commun;
using Quartz;

namespace Gprojet.Backend.Web.Jobs;

/// <summary>Déclencheur Quartz du résumé quotidien des notifications non lues.</summary>
[DisallowConcurrentExecution]
public sealed partial class ResumeNotificationsJob(ResumeNotificationsOrchestrator orchestrateur, ILogger<ResumeNotificationsJob> journal) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var envoyes = await orchestrateur.EnvoyerAsync(cancellationToken);
        Termine(journal, envoyes);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Résumé des notifications : {Envoyes} courriel(s) envoyé(s).")]
    private static partial void Termine(ILogger journal, int envoyes);
}
