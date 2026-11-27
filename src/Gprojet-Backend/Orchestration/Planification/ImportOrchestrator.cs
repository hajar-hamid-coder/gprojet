using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;
using Gprojet.Backend.Services.Planification.Importation;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Imports Jira, Redmine, Trello, CSV et Excel (P16-T06) dans une phase du projet. Projet hors périmètre, phase d'un autre projet : 404 ;
/// fichier refusé, illisible ou hors limites : 400 ; droits d'écriture : ceux de <see cref="ITacheService"/> / <see cref="ITicketService"/> (403, 422).
/// La simulation n'ouvre aucune transaction d'écriture : elle lit, construit le plan (<see cref="PlanificateurImport"/>) et le renvoie ; l'import réel applique le même plan
/// par les services de tâches et de tickets (statut posé après création : un import ne suit pas les transitions du workflow). Aucun événement n'est publié par élément importé.
/// </summary>
public sealed class ImportOrchestrator(
    AccesProjet acces,
    IPhaseRepository phases,
    IWorkflowRepository workflows,
    ITicketRepository tickets,
    ITacheService tacheService,
    ITicketService ticketService,
    IAvancementService avancement,
    IPlanningService planning,
    IPublicateurEvenements evenements,
    IAnalyseurFichier analyseur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<ImporterProjetDto> validateur)
{
    private static readonly string[] CodesTypes = ["BUG", "INCIDENT", "SOUS_TACHE", "QUESTION"];

    public async Task<RapportImportDto> SimulerAsync(Guid projetId, ImporterProjetDto dto, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var (plan, lues) = await PlanifierAsync(projetId, dto, ct);
        return ImportMapper.VersDto(plan, true, lues);
    }

    public async Task<RapportImportDto> ImporterAsync(Guid projetId, ImporterProjetDto dto, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        var (plan, lues) = await PlanifierAsync(projetId, dto, ct);
        FinProjetGlissee? glissement = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            var phase = await phases.ObtenirAsync(projetId, dto.PhaseId, c) ?? throw new IntrouvableException("Phase introuvable.");
            var jour = horloge.Aujourdhui;
            var taches = new Dictionary<string, Tache>();
            Tache? accueil = null;

            // Enregistrement après chaque création : les services renumérotent à partir de la base (ordre des tâches, rang des tickets).
            async Task<Tache> CreerTacheAsync(string titre, ElementPlanifie? e)
            {
                var t = new Tache
                {
                    Titre = titre,
                    Description = e?.Source.Description,
                    Priorite = e?.Priorite ?? Priorite.Normale,
                    DateFinPrevue = e?.Source.Echeance,
                    ChargeEstimeeH = e?.Source.EstimationH,
                };
                await tacheService.CreerAsync(projet, phase, t, null, null, p.AgentId, jour, c);
                t.StatutId = e?.StatutId ?? t.StatutId;
                await unite.CommitAsync(c);
                return t;
            }

            foreach (var e in plan.Elements.Where(e => e.Erreur is null && e.Nature == NatureImport.Tache))
            {
                var t = await CreerTacheAsync(e.Titre, e);
                if (e.CleSource is not null)
                {
                    taches[e.CleSource] = t;
                }
            }

            foreach (var e in plan.Elements.Where(e => e.Erreur is null && e.Nature == NatureImport.Ticket))
            {
                var tache = e.CleTache is not null ? taches[e.CleTache] : accueil ??= await CreerTacheAsync($"Tickets importés ({dto.Format})", null);
                var ticket = new Ticket
                {
                    Titre = e.Titre,
                    Description = e.Source.Description,
                    Priorite = e.Priorite,
                    EstimationH = e.Source.EstimationH,
                    ResteAFaireH = e.Source.EstimationH,
                    DateEcheance = e.Source.Echeance,
                    TypeTicketId = e.TypeTicketId!.Value,
                };
                await ticketService.CreerAsync(projet, tache, ticket, null, p.AgentId, jour, c);
                ticket.StatutId = e.StatutId!.Value;
                await unite.CommitAsync(c);
            }

            await avancement.RecalculerAsync(projet, c); // caches tâche / phase / projet, même transaction et même verrou
            glissement = await planning.AppliquerAsync(projet, p.AgentId, c);
        }, ct, verrou: true);
        if (glissement is not null)
        {
            await evenements.PublierAsync(glissement, ct);
        }

        return ImportMapper.VersDto(plan, false, lues);
    }

    /// <summary>Contrôle du fichier, lecture et plan : uniquement des lectures.</summary>
    private async Task<(PlanImport Plan, int Lues)> PlanifierAsync(Guid projetId, ImporterProjetDto dto, CancellationToken ct)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        _ = await phases.ObtenirAsync(projetId, dto.PhaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");
        byte[] octets;
        try
        {
            octets = Convert.FromBase64String(dto.ContenuBase64);
        }
        catch (FormatException)
        {
            throw new RequeteInvalideException("Le contenu n'est pas du base 64 valide.");
        }

        if (octets.Length is 0 or > LimitesImport.OctetsMax)
        {
            throw new RequeteInvalideException("Le fichier est vide ou dépasse la taille maximale.");
        }

        using (var flux = new MemoryStream(octets))
        {
            if (!await analyseur.EstSainAsync(flux, dto.NomFichier, ct))
            {
                throw new RequeteInvalideException("Le fichier a été refusé par l'analyse de sécurité.");
            }
        }

        var lecture = LecteursImport.Lire(dto.Format switch { FormatImport.Excel => TypeFichierImport.Excel, FormatImport.Trello => TypeFichierImport.Trello, _ => TypeFichierImport.Table }, octets, dto.Colonnes);
        var statutsTache = await StatutsAsync((await workflows.GetDefautAsync(TypeElementWorkflow.Tache, ct) ?? throw new RegleMetierException("Aucun workflow de tâche par défaut.")).Id, ct);
        var types = new Dictionary<string, TypeTicketImport>();
        foreach (var code in CodesTypes)
        {
            if (await tickets.ObtenirTypeParCodeAsync(code, ct) is { } type)
            {
                types[code] = new TypeTicketImport(type.Id, await StatutsAsync(type.WorkflowId, ct));
            }
        }

        foreach (var cible in dto.Statuts?.Values ?? [])
        {
            if (!CorrespondanceStatuts.CibleConnue(cible, [statutsTache, .. types.Values.Select(t => t.Statuts)]))
            {
                throw new RequeteInvalideException($"Statut cible « {cible} » inconnu (code de statut du workflow ou A_FAIRE, EN_COURS, TERMINE).");
            }
        }

        return (PlanificateurImport.Construire(lecture.Elements, statutsTache, types, dto.Statuts, dto.TypesTickets, lecture.Avertissements), lecture.Elements.Count);
    }

    private async Task<IReadOnlyList<StatutWorkflow>> StatutsAsync(Guid workflowId, CancellationToken ct) =>
        [.. (await workflows.GetDetailAsync(workflowId, ct) ?? throw new RegleMetierException("Workflow introuvable.")).StatutWorkflows];
}
