using Gprojet.Backend.Services.Conception;
using Gprojet.Backend.Services.Exigences;
using Gprojet.Backend.Services.Qualite;
using Gprojet.Backend.Services.Securite;
using Gprojet.Backend.Services.Wiki;
using Gprojet.Backend.Services.Cadrage;
using Gprojet.Backend.Services.Deploiement;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Services.Gitlab;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Commun;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Projets;
using Gprojet.Backend.Services.Reporting;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Services;

public static class ServicesServiceCollectionExtensions
{
    /// <summary>Services métier (portée requête).</summary>
    public static IServiceCollection AddGpServices(this IServiceCollection services)
    {
        services.AddScoped<PerimetreService>();
        services.AddScoped<IPerimetreService>(sp => sp.GetRequiredService<PerimetreService>());
        services.AddScoped<IPerimetreCourant>(sp => sp.GetRequiredService<PerimetreService>()); // même instance : calcul unique par requête
        services.AddScoped<IOrganigrammeService, OrganigrammeService>();
        services.AddScoped<IAgentService, AgentService>();
        services.AddScoped<IDroitsService, DroitsService>();
        services.AddScoped<IDelegationService, DelegationService>();
        services.AddScoped<IAbsenceService, AbsenceService>();
        services.AddScoped<ICalendrierService, CalendrierService>();
        services.AddScoped<ICategorieActiviteService, CategorieActiviteService>();
        services.AddScoped<IParametresTempsService, ParametresTempsService>();
        services.AddScoped<ISaisieTempsService, SaisieTempsService>();
        services.AddScoped<IChronometreService, ChronometreService>();
        services.AddScoped<ISyntheseChargeService, SyntheseChargeService>();
        services.AddScoped<IPlanChargeService, PlanChargeService>();
        services.AddScoped<IValidationTempsService, ValidationTempsService>();
        services.AddScoped<ITypeProjetService, TypeProjetService>();
        services.AddScoped<IProjetService, ProjetService>();
        services.AddScoped<IDepotsGitlabService, DepotsGitlabService>();
        services.AddScoped<IWorkflowService, WorkflowService>();
        services.AddScoped<IPhaseService, PhaseService>();
        services.AddScoped<ITacheService, TacheService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ISprintService, SprintService>();
        services.AddScoped<IAutomatisationService, AutomatisationService>();
        services.AddScoped<IJetonService, JetonService>();
        services.AddScoped<IWebhookService, WebhookService>();
        services.AddScoped<IOrdonnancementService, OrdonnancementService>();
        services.AddScoped<IProchaineTacheService, ProchaineTacheService>();
        services.AddScoped<IPlanningService, PlanningService>();
        services.AddScoped<IAvancementService, AvancementService>();
        services.AddScoped<IBaselineService, BaselineService>();
        services.AddScoped<IValidationPhaseService, ValidationPhaseService>();
        services.AddScoped<IAffectationService, AffectationService>();
        services.AddScoped<IEquipeProjetService, EquipeProjetService>();
        services.AddScoped<ISuiviProjetService, SuiviProjetService>();
        services.AddScoped<IEnvironnementService, EnvironnementService>();
        services.AddSingleton<EtatSanteEnvironnements>();
        services.AddScoped<IDeploiementService, DeploiementService>();
        services.AddScoped<IAtelierService, AtelierService>();
        services.AddScoped<IIdeeService, IdeeService>();
        services.AddScoped<IExigenceService, ExigenceService>();
        services.AddScoped<IRecetteService, RecetteService>();
        services.AddScoped<IVulnerabiliteService, VulnerabiliteService>();
        services.AddScoped<IChecklistSecuriteService, ChecklistSecuriteService>();
        services.AddScoped<IMenaceService, MenaceService>();
        services.AddScoped<IWikiService, WikiService>();
        services.AddScoped<IEcranService, EcranService>();
        services.AddScoped<IUserStoryService, UserStoryService>();
        services.AddScoped<IReferentielExigencesService, ReferentielExigencesService>();
        services.AddScoped<IDemandeChangementService, DemandeChangementService>();
        services.AddScoped<IReportingService, ReportingService>();
        services.AddScoped<ICommentaireService, CommentaireService>();
        services.AddScoped<IHistoriqueService, HistoriqueService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IRechercheService, RechercheService>();
        services.AddScoped<IAbonnementService, AbonnementService>();
        services.AddScoped<IPieceJointeService, PieceJointeService>();
        services.AddScoped<IModeleService, ModeleService>();
        services.AddScoped<IDiagrammeService, DiagrammeService>();
        services.AddScoped<IModeleValidationService, ModeleValidationService>();
        services.AddSingleton<IExportDiagrammeService, ExportDiagrammeService>();
        services.AddScoped<IMldService, MldService>();
        services.AddScoped<IMpdService, MpdService>();
        services.AddScoped<IGenerationService, GenerationService>();
        services.AddScoped<IRegenerationService, RegenerationService>();
        services.AddScoped<IZipGenerationService, ZipGenerationService>();
        services.AddScoped<IEnvoiGitlabService, EnvoiGitlabService>();
        services.AddScoped<IWebhookGitlabService, WebhookGitlabService>();
        services.AddScoped<ITicketGitlabService, TicketGitlabService>();
        services.AddScoped<IReleaseGitlabService, ReleaseGitlabService>();
        services.AddScoped<IConfigGenerationService, ConfigGenerationService>();
        services.AddScoped<ITemplateGenerationService, TemplateGenerationService>();
        services.AddScoped<IEnumerationService, EnumerationService>();
        services.AddScoped<IEntiteService, EntiteService>();
        services.AddScoped<IAttributService, AttributService>();
        services.AddScoped<IIndexService, IndexService>();
        services.AddScoped<IMethodeService, MethodeService>();
        services.AddScoped<IAssociationService, AssociationService>();
        services.AddSingleton<IExportRapportService, ExportRapportService>();
        services.AddSingleton<ILivrableService, LivrableService>();
        return services;
    }
}
