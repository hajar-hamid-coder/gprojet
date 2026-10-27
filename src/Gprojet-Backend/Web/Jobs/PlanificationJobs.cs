using Quartz;

namespace Gprojet.Backend.Web.Jobs;

public static class PlanificationJobs
{
    public const string CleHeure = "Jobs:HeureAlerteAffectation";

    /// <summary>Planification quotidienne (défaut 07:00, fuseau Africa/Casablanca). Heure invalide : démarrage refusé.</summary>
    public static void PlanifierJobsGp(this IQuartzBuilder q, IConfiguration configuration)
    {
        var heure = TimeOnly.Parse(configuration[CleHeure] ?? "07:00", System.Globalization.CultureInfo.InvariantCulture);
        var cle = new JobKey("alerte-non-affectation", "gprojet");
        q.AddJob<AlerteNonAffectationJob>(j => j.WithIdentity(cle).StoreDurably());
        q.AddTrigger(t => t.WithIdentity("alerte-non-affectation-quotidien", "gprojet").ForJob(cle)
            .WithCronSchedule(
                $"0 {heure.Minute} {heure.Hour} * * ?",
                c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));
    }
}
