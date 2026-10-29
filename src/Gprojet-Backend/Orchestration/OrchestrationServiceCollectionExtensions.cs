using FluentValidation;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Orchestration.Organisation;
using Gprojet.Backend.Orchestration.Projets;
using Gprojet.Backend.Orchestration.Planification;
using Gprojet.Backend.Orchestration.Temps;

namespace Gprojet.Backend.Orchestration;

public static class OrchestrationServiceCollectionExtensions
{
    /// <summary>Orchestrateurs et validateurs de leurs DTO (portée requête / sans état).</summary>
    public static IServiceCollection AddGpOrchestration(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<CreerEntiteDto>, CreerEntiteDtoValidator>();
        services.AddSingleton<IValidator<ModifierEntiteDto>, ModifierEntiteDtoValidator>();
        services.AddSingleton<IValidator<DeplacerEntiteDto>, DeplacerEntiteDtoValidator>();
        services.AddSingleton<IValidator<NommerResponsableDto>, NommerResponsableDtoValidator>();
        services.AddScoped<OrganigrammeOrchestrator>();
        services.AddSingleton<IValidator<CreerAgentDto>, CreerAgentDtoValidator>();
        services.AddSingleton<IValidator<ModifierAgentDto>, ModifierAgentDtoValidator>();
        services.AddSingleton<IValidator<MuterAgentDto>, MuterAgentDtoValidator>();
        services.AddSingleton<IValidator<DefinirCompetenceDto>, DefinirCompetenceDtoValidator>();
        services.AddSingleton<IValidator<AgentRechercheDto>, AgentRechercheDtoValidator>();
        services.AddScoped<AgentOrchestrator>();
        services.AddScoped<CompetenceOrchestrator>();
        services.AddSingleton<IValidator<CreerDelegationDto>, CreerDelegationDtoValidator>();
        services.AddScoped<DelegationOrchestrator>();
        services.AddSingleton<IValidator<DeclarerAbsenceDto>, DeclarerAbsenceDtoValidator>();
        services.AddScoped<AbsenceOrchestrator>();
        services.AddSingleton<IValidator<DefinirJourFerieDto>, DefinirJourFerieDtoValidator>();
        services.AddScoped<JourFerieOrchestrator>();
        services.AddScoped<IdentiteOrchestrator>();
        services.AddSingleton<IValidator<CreerCategorieActiviteDto>, CreerCategorieActiviteDtoValidator>();
        services.AddSingleton<IValidator<ModifierCategorieActiviteDto>, ModifierCategorieActiviteDtoValidator>();
        services.AddScoped<CategorieActiviteOrchestrator>();
        services.AddSingleton<IValidator<ParametresTempsDto>, ParametresTempsDtoValidator>();
        services.AddScoped<ParametresTempsOrchestrator>();
        services.AddSingleton<IValidator<SaisirTempsDto>, SaisirTempsDtoValidator>();
        services.AddScoped<FeuilleTempsOrchestrator>();
        services.AddSingleton<IValidator<DemarrerChronometreDto>, DemarrerChronometreDtoValidator>();
        services.AddScoped<ChronometreOrchestrator>();
        services.AddSingleton<IValidator<DeciderFeuilleTempsDto>, DeciderFeuilleTempsDtoValidator>();
        services.AddSingleton<IValidator<VerrouillerPeriodeDto>, VerrouillerPeriodeDtoValidator>();
        services.AddScoped<ValidationTempsOrchestrator>();
        services.AddSingleton<IValidator<CreerTypeProjetDto>, CreerTypeProjetDtoValidator>();
        services.AddSingleton<IValidator<ModifierTypeProjetDto>, ModifierTypeProjetDtoValidator>();
        services.AddSingleton<IValidator<DefinirModelePhaseDto>, DefinirModelePhaseDtoValidator>();
        services.AddSingleton<IValidator<ReordonnerModelesPhasesDto>, ReordonnerModelesPhasesDtoValidator>();
        services.AddScoped<TypeProjetOrchestrator>();
        services.AddSingleton<IValidator<CreerProjetDto>, CreerProjetDtoValidator>();
        services.AddScoped<ProjetOrchestrator>();
        services.AddSingleton<IValidator<AffecterProjetDto>, AffecterProjetDtoValidator>();
        services.AddSingleton<IValidator<RenvoyerAffectationDto>, RenvoyerAffectationDtoValidator>();
        services.AddSingleton<IValidator<ReaffecterProjetDto>, ReaffecterProjetDtoValidator>();
        services.AddScoped<AffectationOrchestrator>();
        services.AddSingleton<IValidator<AjouterMembreDto>, AjouterMembreDtoValidator>();
        services.AddSingleton<IValidator<ModifierMembreDto>, ModifierMembreDtoValidator>();
        services.AddSingleton<IValidator<DesignerChefProjetDto>, DesignerChefProjetDtoValidator>();
        services.AddScoped<EquipeProjetOrchestrator>();
        services.AddSingleton<IValidator<SaisieJalonDto>, SaisieJalonDtoValidator>();
        services.AddSingleton<IValidator<SaisieRaidDto>, SaisieRaidDtoValidator>();
        services.AddScoped<SuiviProjetOrchestrator>();
        services.AddScoped<AlertesAffectationOrchestrator>();
        services.AddScoped<AlertesChargeOrchestrator>();
        services.AddScoped<SyntheseTempsOrchestrator>();
        services.AddSingleton<IValidator<CreerWorkflowDto>, CreerWorkflowDtoValidator>();
        services.AddSingleton<IValidator<ModifierWorkflowDto>, ModifierWorkflowDtoValidator>();
        services.AddSingleton<IValidator<SaisieStatutDto>, SaisieStatutDtoValidator>();
        services.AddSingleton<IValidator<SaisieTransitionDto>, SaisieTransitionDtoValidator>();
        services.AddScoped<WorkflowOrchestrator>();
        services.AddScoped<MoiOrchestrator>();
        services.AddSingleton<IValidator<SaisiePhaseDto>, SaisiePhaseDtoValidator>();
        services.AddSingleton<IValidator<DeplacerPhaseDto>, DeplacerPhaseDtoValidator>();
        services.AddSingleton<IValidator<SaisieLivrableDto>, SaisieLivrableDtoValidator>();
        services.AddScoped<PhaseOrchestrator>();
        services.AddSingleton<IValidator<SaisieTacheDto>, SaisieTacheDtoValidator>();
        services.AddSingleton<IValidator<DeplacerTacheDto>, DeplacerTacheDtoValidator>();
        services.AddScoped<TacheOrchestrator>();
        services.AddSingleton<IValidator<SaisieTicketDto>, SaisieTicketDtoValidator>();
        services.AddSingleton<IValidator<DeplacerTicketDto>, DeplacerTicketDtoValidator>();
        services.AddSingleton<IValidator<TransiterTicketDto>, TransiterTicketDtoValidator>();
        services.AddSingleton<IValidator<SaisieLienTicketDto>, SaisieLienTicketDtoValidator>();
        services.AddScoped<TicketOrchestrator>();
        services.AddSingleton<IValidator<SaisieDependanceDto>, SaisieDependanceDtoValidator>();
        services.AddSingleton<IValidator<DemarrerTacheDto>, DemarrerTacheDtoValidator>();
        services.AddScoped<OrdonnancementOrchestrator>();
        services.AddScoped<PlanningOrchestrator>();
        services.AddSingleton<IValidator<SaisieBaselineDto>, SaisieBaselineDtoValidator>();
        services.AddScoped<BaselineOrchestrator>();
        services.AddSingleton<IValidator<DeciderValidationPhaseDto>, DeciderValidationPhaseDtoValidator>();
        services.AddScoped<ValidationPhaseOrchestrator>();
        return services;
    }
}
