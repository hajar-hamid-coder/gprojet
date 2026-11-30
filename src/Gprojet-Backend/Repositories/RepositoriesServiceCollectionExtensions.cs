using Gprojet.Backend.Repositories.Conception;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Qualite;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Repositories.Wiki;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Repositories.Audit;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Repositories.Reporting;
using Gprojet.Backend.Repositories.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories;

public static class RepositoriesServiceCollectionExtensions
{
    /// <summary>Enregistre le DbContext (<c>ConnectionStrings:Gp</c>), l'audit, l'unité de travail, les repositories et le contrôle de santé de la base.</summary>
    public static IServiceCollection AddGpRepositories(this IServiceCollection services, IConfiguration configuration)
    {
        // La valeur n'est jamais citée dans le message : c'est un secret.
        var chaine = configuration.GetConnectionString("Gp")
                     ?? throw new InvalidOperationException("Chaîne de connexion 'ConnectionStrings:Gp' absente (variable d'environnement ConnectionStrings__Gp).");

        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<GpDbContext>((sp, options) => options
            .UseNpgsql(chaine)
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICompetenceRepository, CompetenceRepository>();
        services.AddScoped<IAgentRepository, AgentRepository>();
        services.AddScoped<IEntiteOrganisationnelleRepository, EntiteOrganisationnelleRepository>();
        services.AddScoped<IDelegationRepository, DelegationRepository>();
        services.AddScoped<IAbsenceRepository, AbsenceRepository>();
        services.AddScoped<ICalendrierRepository, CalendrierRepository>();
        services.AddScoped<ICategorieActiviteRepository, CategorieActiviteRepository>();
        services.AddScoped<IFeuilleTempsRepository, FeuilleTempsRepository>();
        services.AddScoped<IChronometreRepository, ChronometreRepository>();
        services.AddScoped<IChargeTempsRepository, ChargeTempsRepository>();
        services.AddScoped<IPlanChargeRepository, PlanChargeRepository>();
        services.AddScoped<IReportingRepository, ReportingRepository>();
        services.AddScoped<IParametreRepository, ParametreRepository>();
        services.AddScoped<IRechercheRepository, RechercheRepository>();
        services.AddScoped<IVueRepository, VueRepository>();
        services.AddScoped<ICommentaireRepository, CommentaireRepository>();
        services.AddScoped<IPieceJointeRepository, PieceJointeRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAbonnementRepository, AbonnementRepository>();
        services.AddScoped<ITypeProjetRepository, TypeProjetRepository>();
        services.AddScoped<IProjetRepository, ProjetRepository>();
        services.AddScoped<IDepotGitlabRepository, DepotGitlabRepository>();
        services.AddScoped<IEnvironnementRepository, EnvironnementRepository>();
        services.AddScoped<IDeploiementRepository, DeploiementRepository>();
        services.AddScoped<IAtelierRepository, AtelierRepository>();
        services.AddScoped<IIdeeRepository, IdeeRepository>();
        services.AddScoped<IExigenceRepository, ExigenceRepository>();
        services.AddScoped<IRecetteRepository, RecetteRepository>();
        services.AddScoped<IVulnerabiliteRepository, VulnerabiliteRepository>();
        services.AddScoped<IChecklistSecuriteRepository, ChecklistSecuriteRepository>();
        services.AddScoped<IMenaceRepository, MenaceRepository>();
        services.AddScoped<IWikiRepository, WikiRepository>();
        services.AddScoped<ITracabiliteRepository, TracabiliteRepository>();
        services.AddScoped<IEcranRepository, EcranRepository>();
        services.AddScoped<IUserStoryRepository, UserStoryRepository>();
        services.AddScoped<IRegleGestionRepository, RegleGestionRepository>();
        services.AddScoped<ITermeGlossaireRepository, TermeGlossaireRepository>();
        services.AddScoped<IDemandeChangementRepository, DemandeChangementRepository>();
        services.AddScoped<IWorkflowRepository, WorkflowRepository>();
        services.AddScoped<IPhaseRepository, PhaseRepository>();
        services.AddScoped<IModeleRepository, ModeleRepository>();
        services.AddScoped<IDiagrammeRepository, DiagrammeRepository>();
        services.AddScoped<IGenerationRepository, GenerationRepository>();
        services.AddScoped<ITacheRepository, TacheRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ISprintRepository, SprintRepository>();
        services.AddScoped<IAutomatisationRepository, AutomatisationRepository>();
        services.AddScoped<IJetonRepository, JetonRepository>();
        services.AddScoped<IWebhookRepository, WebhookRepository>();
        services.AddScoped<IBaselineRepository, BaselineRepository>();
        services.AddScoped<IDependanceTacheRepository, DependanceTacheRepository>();
        services.AddScoped<IHistoriqueRepository, HistoriqueRepository>();
        services.AddScoped<IGenerateurCode, GenerateurCodeProjet>();
        services.AddHealthChecks().AddDbContextCheck<GpDbContext>("base", tags: ["ready"]);
        return services;
    }
}
