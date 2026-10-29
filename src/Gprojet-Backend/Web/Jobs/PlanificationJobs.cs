using Quartz;

namespace Gprojet.Backend.Web.Jobs;

public static class PlanificationJobs
{
    public const string CleHeure = "Jobs:HeureAlerteAffectation";
    public const string CleHeureCharge = "Jobs:HeureAlerteCharge";

    /// <summary>Planification quotidienne (défaut 07:00 pour les affectations, 07:30 pour la charge consommée, fuseau Africa/Casablanca). Heure invalide : démarrage refusé.</summary>
    public static void PlanifierJobsGp(this IQuartzBuilder q, IConfiguration configuration)
    {
        var heure = TimeOnly.Parse(configuration[CleHeure] ?? "07:00", System.Globalization.CultureInfo.InvariantCulture);
        var cle = new JobKey("alerte-non-affectation", "gprojet");
        q.AddJob<AlerteNonAffectationJob>(j => j.WithIdentity(cle).StoreDurably());
        q.AddTrigger(t => t.WithIdentity("alerte-non-affectation-quotidien", "gprojet").ForJob(cle)
            .WithCronSchedule(
                $"0 {heure.Minute} {heure.Hour} * * ?",
                c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));

        var heureCharge = TimeOnly.Parse(configuration[CleHeureCharge] ?? "07:30", System.Globalization.CultureInfo.InvariantCulture);
        var cleCharge = new JobKey("alerte-charge-consommee", "gprojet");
        q.AddJob<AlerteChargeConsommeeJob>(j => j.WithIdentity(cleCharge).StoreDurably());
        q.AddTrigger(t => t.WithIdentity("alerte-charge-consommee-quotidien", "gprojet").ForJob(cleCharge)
            .WithCronSchedule(
                $"0 {heureCharge.Minute} {heureCharge.Hour} * * ?",
                c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));
    }
}
