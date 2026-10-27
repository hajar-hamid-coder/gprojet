using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Administration des workflows (référentiel, hors périmètre de projet) : lecture pour tout authentifié, écriture réservée
/// par le contrôleur aux chefs. Une transaction par méthode d'écriture.
/// </summary>
public sealed class WorkflowOrchestrator(
    IWorkflowRepository workflows,
    IWorkflowService service,
    IUnitOfWork unite,
    IValidator<CreerWorkflowDto> validateurCreer,
    IValidator<ModifierWorkflowDto> validateurModifier,
    IValidator<SaisieStatutDto> validateurStatut,
    IValidator<SaisieTransitionDto> validateurTransition)
{
    public async Task<IReadOnlyList<WorkflowDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await workflows.ListerAsync(ct)).Select(Vers)];

    public async Task<WorkflowDto> ObtenirAsync(Guid id, CancellationToken ct = default) => Vers(await ChargerAsync(id, ct));

    public async Task<WorkflowDto> CreerAsync(CreerWorkflowDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        Workflow? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.CreerAsync(dto.Code, dto.Libelle, WorkflowMapper.VersEntite(dto.TypeElement), c);
            await unite.CommitAsync(c);
        }, ct);
        return Vers(cree!);
    }

    public Task<WorkflowDto> ModifierAsync(Guid id, ModifierWorkflowDto dto, CancellationToken ct = default) =>
        EcrireAsync(id, async (w, c) =>
        {
            await validateurModifier.ValidateAndThrowAsync(dto, c);
            workflows.AppliquerVersionAttendue(w, dto.Version);
            await service.ModifierAsync(w, dto.Libelle, dto.EstDefaut, c);
        }, ct);

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        var workflow = await ChargerAsync(id, ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await service.SupprimerAsync(workflow, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    public Task<WorkflowDto> AjouterStatutAsync(Guid id, SaisieStatutDto dto, CancellationToken ct = default) =>
        EcrireAsync(id, async (w, c) =>
        {
            await validateurStatut.ValidateAndThrowAsync(dto, c);
            service.AjouterStatut(w, new StatutWorkflow
            {
                Code = dto.Code,
                Libelle = dto.Libelle,
                Categorie = WorkflowMapper.VersEntite(dto.Categorie),
                Couleur = dto.Couleur,
                Ordre = dto.Ordre,
                EstInitial = dto.EstInitial,
            });
        }, ct);

    public Task<WorkflowDto> ModifierStatutAsync(Guid id, Guid statutId, SaisieStatutDto dto, CancellationToken ct = default) =>
        EcrireAsync(id, async (w, c) =>
        {
            await validateurStatut.ValidateAndThrowAsync(dto, c);
            var statut = TrouverStatut(w, statutId);
            workflows.AppliquerVersionAttendue(statut, dto.Version);
            service.ModifierStatut(w, statut, dto.Libelle, WorkflowMapper.VersEntite(dto.Categorie), dto.Couleur, dto.Ordre, dto.EstInitial);
        }, ct);

    public Task<WorkflowDto> SupprimerStatutAsync(Guid id, Guid statutId, CancellationToken ct = default) =>
        EcrireAsync(id, (w, c) => service.SupprimerStatutAsync(w, TrouverStatut(w, statutId), c), ct);

    public Task<WorkflowDto> AjouterTransitionAsync(Guid id, SaisieTransitionDto dto, CancellationToken ct = default) =>
        EcrireAsync(id, async (w, c) =>
        {
            await validateurTransition.ValidateAndThrowAsync(dto, c);
            service.AjouterTransition(w, dto.StatutDepuisId, dto.StatutVersId, dto.Libelle, dto.RolesAutorises);
        }, ct);

    public Task<WorkflowDto> ModifierTransitionAsync(Guid id, Guid transitionId, SaisieTransitionDto dto, CancellationToken ct = default) =>
        EcrireAsync(id, async (w, c) =>
        {
            await validateurTransition.ValidateAndThrowAsync(dto, c);
            var transition = TrouverTransition(w, transitionId);
            workflows.AppliquerVersionAttendue(transition, dto.Version);
            transition.Libelle = dto.Libelle;
            transition.RolesAutorises = [.. dto.RolesAutorises.Distinct()];
        }, ct);

    public Task<WorkflowDto> SupprimerTransitionAsync(Guid id, Guid transitionId, CancellationToken ct = default) =>
        EcrireAsync(id, (w, _) =>
        {
            service.SupprimerTransition(TrouverTransition(w, transitionId));
            return Task.CompletedTask;
        }, ct);

    /// <summary>Charge le workflow, applique la modification dans une transaction, enregistre puis renvoie son état.</summary>
    private async Task<WorkflowDto> EcrireAsync(Guid id, Func<Workflow, CancellationToken, Task> modification, CancellationToken ct)
    {
        var workflow = await ChargerAsync(id, ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            await modification(workflow, c);
            await unite.CommitAsync(c);
        }, ct);
        return Vers(workflow);
    }

    private WorkflowDto Vers(Workflow workflow)
    {
        // Les éléments retirés (suppression logique) restent dans les collections suivies : on les écarte.
        var vivants = new Workflow
        {
            Id = workflow.Id, Code = workflow.Code, Libelle = workflow.Libelle, TypeElement = workflow.TypeElement,
            EstDefaut = workflow.EstDefaut, VersionLigne = workflow.VersionLigne,
        };
        foreach (var s in workflow.StatutWorkflows.Where(s => !s.EstSupprime))
        {
            vivants.StatutWorkflows.Add(s);
        }

        foreach (var t in workflow.Transitions.Where(t => !t.EstSupprime))
        {
            vivants.Transitions.Add(t);
        }

        return WorkflowMapper.VersDto(vivants, service.Anomalies(vivants));
    }

    private async Task<Workflow> ChargerAsync(Guid id, CancellationToken ct) =>
        await workflows.GetDetailAsync(id, ct) ?? throw new IntrouvableException("Workflow introuvable.");

    private static StatutWorkflow TrouverStatut(Workflow w, Guid id) =>
        w.StatutWorkflows.FirstOrDefault(s => s.Id == id) ?? throw new IntrouvableException("Statut introuvable.");

    private static Transition TrouverTransition(Workflow w, Guid id) =>
        w.Transitions.FirstOrDefault(t => t.Id == id) ?? throw new IntrouvableException("Transition introuvable.");
}
