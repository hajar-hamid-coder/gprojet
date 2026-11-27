using Quartz;

namespace Gprojet.Backend.Web.Jobs;

public static class PlanificationJobs
{
    public const string CleHeure = "Jobs:HeureAlerteAffectation";
    public const string CleHeureCharge = "Jobs:HeureAlerteCharge";
    public const string CleHeureResumeNotifications = "Jobs:HeureResumeNotifications";
    public const string CleHeureAutomatisation = "Jobs:HeureAutomatisation";

    /// <summary>Cron Quartz du rapport hebdomadaire aux chefs (défaut : lundi 08:00, Africa/Casablanca).</summary>
    public const string CleCronRapportHebdo = "Jobs:CronRapportHebdomadaire";

    /// <summary>Cron Quartz du rapport mensuel aux chefs (défaut : le 1er du mois à 08:00, Africa/Casablanca).</summary>
    public const string CleCronRapportMensuel = "Jobs:CronRapportMensuel";

    /// <summary>Planification quotidienne (défaut 06:30 pour les règles d'automatisation temporelles, 07:00 pour les affectations, 07:30 pour la charge consommée, fuseau Africa/Casablanca). Heure invalide : démarrage refusé.</summary>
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

        var heureResume = TimeOnly.Parse(configuration[CleHeureResumeNotifications] ?? "07:45", System.Globalization.CultureInfo.InvariantCulture);
        var cleResume = new JobKey("resume-notifications", "gprojet");
        q.AddJob<ResumeNotificationsJob>(j => j.WithIdentity(cleResume).StoreDurably());
        q.AddTrigger(t => t.WithIdentity("resume-notifications-quotidien", "gprojet").ForJob(cleResume)
            .WithCronSchedule(
                $"0 {heureResume.Minute} {heureResume.Hour} * * ?",
                c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));

        var heureAutomatisation = TimeOnly.Parse(configuration[CleHeureAutomatisation] ?? "06:30", System.Globalization.CultureInfo.InvariantCulture);
        var cleAutomatisation = new JobKey("automatisation-temporelle", "gprojet");
        q.AddJob<AutomatisationTemporelleJob>(j => j.WithIdentity(cleAutomatisation).StoreDurably());
        q.AddTrigger(t => t.WithIdentity("automatisation-temporelle-quotidien", "gprojet").ForJob(cleAutomatisation)
            .WithCronSchedule(
                $"0 {heureAutomatisation.Minute} {heureAutomatisation.Hour} * * ?",
                c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));

        var intervalle = configuration.GetValue("Deploiement:IntervalleSondeSecondes", 60);
        if (intervalle > 0)
        {
            var cleSonde = new JobKey("sonde-environnements", "gprojet");
            q.AddJob<SondeEnvironnementsJob>(j => j.WithIdentity(cleSonde).StoreDurably());
            q.AddTrigger(t => t.WithIdentity("sonde-environnements-periodique", "gprojet").ForJob(cleSonde)
                .WithSimpleSchedule(x => x.WithInterval(TimeSpan.FromSeconds(intervalle)).RepeatForever()));
        }

        var cleRapport = new JobKey("rapport-planifie", "gprojet");
        q.AddJob<RapportPlanifieJob>(j => j.WithIdentity(cleRapport).StoreDurably());
        foreach (var (periodicite, cleCron, defaut) in new[]
        {
            ("hebdomadaire", CleCronRapportHebdo, "0 0 8 ? * MON"),
            ("mensuel", CleCronRapportMensuel, "0 0 8 1 * ?"),
        })
        {
            q.AddTrigger(t => t.WithIdentity($"rapport-planifie-{periodicite}", "gprojet").ForJob(cleRapport)
                .UsingJobData(RapportPlanifieJob.ClePeriodicite, periodicite)
                .WithCronSchedule(configuration[cleCron] ?? defaut, c => c.InTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Africa/Casablanca"))));
        }
    }
}
