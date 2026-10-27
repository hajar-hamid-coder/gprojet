using Quartz;

namespace Gprojet.Backend.Infrastructure.Jobs;

public static class JobsServiceCollectionExtensions
{
    /// <summary>Clé de configuration qui active le planificateur (absente ou false : aucun job ne tourne, notamment en test).</summary>
    public const string CleActif = "Jobs:Actif";

    /// <summary>
    /// Quartz.NET sur PostgreSQL (AdoJobStore, schéma « quartz », sans clustering, base <c>ConnectionStrings:Gp</c>) si <c>Jobs:Actif</c>.
    /// Les jobs eux-mêmes sont déclarés par <paramref name="planifier"/> : l'Infrastructure ne connaît ni les Services ni l'Orchestration,
    /// l'appelant (Program) y branche les jobs de la couche Web.
    /// </summary>
    public static IServiceCollection AddGpJobs(this IServiceCollection services, IConfiguration configuration, Action<IQuartzBuilder> planifier)
    {
        if (!configuration.GetValue(CleActif, false))
        {
            return services;
        }

        var chaine = configuration.GetConnectionString("Gp")
                     ?? throw new InvalidOperationException("Chaîne de connexion 'ConnectionStrings:Gp' absente (variable d'environnement ConnectionStrings__Gp).");
        services.AddQuartz(q =>
        {
            q.ConfigureScheduler(o => o.InstanceName = "gprojet");
            q.UsePersistentStore(s =>
            {
                s.ConfigureStore(o => o.TablePrefix = "quartz.qrtz_");
                s.UsePostgres(chaine);
                s.UseSystemTextJsonSerializer();
            });
            planifier(q);
        });
        services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);
        return services;
    }
}
