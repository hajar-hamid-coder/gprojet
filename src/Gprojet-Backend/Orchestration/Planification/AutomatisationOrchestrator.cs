using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Moteur d'automatisation (P16-T04). Gestion des règles : projet hors périmètre ou règle d'un autre projet = 404, droits : <see cref="IAutomatisationService"/>.
/// Exécution (après validation du cas d'usage déclencheur, ou par le job quotidien) : hors requête utilisateur, mais toujours bornée au projet de
/// l'événement ou de la règle. Chaque changement de statut fait par une règle est re-publié avec une profondeur + 1 ; à
/// <see cref="LimitesAutomatisation.ProfondeurMax"/>, la chaîne s'arrête (journal BOUCLE + alerte au chef de projet). Une règle refusée à
/// l'exécution est journalisée ECHEC sans modifier le ticket ; les événements partent après validation de la transaction.
/// </summary>
public sealed class AutomatisationOrchestrator(
    AccesProjet acces,
    IAutomatisationRepository regles,
    ITicketRepository tickets,
    IAutomatisationService service,
    IAvancementService avancement,
    IUnitOfWork unite,
    IHorloge horloge,
    IPublicateurEvenements evenements,
    IValidator<SaisieRegleAutomatisationDto> validateur)
{
    private const int LimiteJournal = 200;

    public async Task<IReadOnlyList<RegleAutomatisationDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await regles.ListerAsync(projetId, ct)).Select(AutomatisationMapper.VersDto)];
    }

    /// <summary>Journal d'exécution du projet, du plus récent au plus ancien (200 lignes au plus).</summary>
    public async Task<IReadOnlyList<ExecutionAutomatisationDto>> ListerExecutionsAsync(Guid projetId, CancellationToken ct = default)
    {
        await acces.LireAsync(projetId, ct);
        return [.. (await regles.ListerExecutionsAsync(projetId, LimiteJournal, ct)).Select(AutomatisationMapper.VersDto)];
    }

    public async Task<RegleAutomatisationDto> CreerAsync(Guid projetId, SaisieRegleAutomatisationDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var regle = AutomatisationMapper.VersEntite(dto);
        await acces.EcrireAsync(projetId, (projet, p, c) => service.CreerAsync(projet, regle, p.AgentId, horloge.Aujourdhui, c), ct);
        return AutomatisationMapper.VersDto(regle);
    }

    public async Task<RegleAutomatisationDto> ModifierAsync(Guid projetId, Guid regleId, SaisieRegleAutomatisationDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        RegleAutomatisation? regle = null;
        await acces.EcrireAsync(projetId, async (projet, p, c) =>
        {
            regle = await RegleAsync(projetId, regleId, c);
            await service.ModifierAsync(projet, regle, AutomatisationMapper.VersEntite(dto), p.AgentId, horloge.Aujourdhui, c);
        }, ct);
        return AutomatisationMapper.VersDto(regle!);
    }

    public Task SupprimerAsync(Guid projetId, Guid regleId, CancellationToken ct = default) =>
        acces.EcrireAsync(projetId, async (projet, p, c) =>
            await service.SupprimerAsync(projet, await RegleAsync(projetId, regleId, c), p.AgentId, horloge.Aujourdhui, c), ct);

    /// <summary>Règles actives du projet pour ce déclencheur, appliquées au ticket de l'événement (appelé par <see cref="AutomatisationEvenementsHandler"/>).</summary>
    public async Task DeclencherAsync(DeclencheurAutomatisation declencheur, Guid projetId, Guid ticketId, int profondeur, Guid acteurId, CancellationToken ct = default)
    {
        var actives = await regles.ListerActivesAsync(projetId, declencheur, ct);
        if (actives.Count > 0)
        {
            await ExecuterAsync(projetId, ticketId, actives, null, profondeur, acteurId, ct);
        }
    }

    /// <summary>
    /// Job quotidien : chaque règle TICKET_INACTIF active est appliquée aux tickets non terminés de son projet restés dans leur statut plus de
    /// N jours civils (depuis le dernier changement de statut de l'historique d'audit, sinon depuis la création). Une seule exécution réussie
    /// par séjour dans le statut : un ticket qui reste bloqué n'est pas re-signalé chaque jour. Renvoie le nombre de règles appliquées.
    /// </summary>
    public async Task<int> ExecuterReglesTemporellesAsync(CancellationToken ct = default)
    {
        var appliquees = 0;
        foreach (var parProjet in (await regles.ListerActivesTemporellesAsync(ct)).GroupBy(r => r.ProjetId))
        {
            var ouverts = (await tickets.ListerAsync(parProjet.Key, null, ct)).ToList();
            var categories = await regles.CategoriesAsync([.. ouverts.Select(t => t.StatutId).Distinct()], ct);
            ouverts.RemoveAll(t => categories.GetValueOrDefault(t.StatutId) == CategorieStatut.Termine);
            var changements = await regles.DerniersChangementsStatutAsync([.. ouverts.Select(t => t.Id)], ct);
            foreach (var ticket in ouverts)
            {
                var depuis = changements.TryGetValue(ticket.Id, out var instant) ? instant : ticket.CreeLe;
                var jours = horloge.Aujourdhui.DayNumber - horloge.DateDe(depuis).DayNumber;
                var aAppliquer = new List<RegleAutomatisation>();
                foreach (var regle in parProjet)
                {
                    if (jours > regle.SiJoursInactif && !(await regles.DerniereReussiteAsync(regle.Id, ticket.Id, ct) >= depuis))
                    {
                        aAppliquer.Add(regle);
                    }
                }

                if (aAppliquer.Count > 0)
                {
                    appliquees += await ExecuterAsync(parProjet.Key, ticket.Id, aAppliquer, jours, 0, Guid.Empty, ct);
                }
            }
        }

        return appliquees;
    }

    /// <summary>Évalue les règles sur l'état initial du ticket, applique celles qui sont satisfaites, journalise, valide, puis publie.</summary>
    private async Task<int> ExecuterAsync(Guid projetId, Guid ticketId, IReadOnlyList<RegleAutomatisation> candidates, int? joursDansStatut, int profondeur, Guid acteurId, CancellationToken ct)
    {
        var aPublier = new List<IEvenementDomaine>();
        var appliquees = 0;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            aPublier.Clear();
            appliquees = 0;
            var projet = await regles.VerrouillerProjetAsync(projetId, c);
            var ticket = projet is null ? null : await tickets.ObtenirAsync(projetId, ticketId, c);
            if (projet is null || ticket is null)
            {
                return;
            }

            var categorie = (await regles.CategoriesAsync([ticket.StatutId], c)).GetValueOrDefault(ticket.StatutId);
            var satisfaites = candidates.Where(r => r.ProjetId == projetId && service.EstSatisfaite(r, ticket, categorie, joursDansStatut)).ToList();
            if (satisfaites.Count == 0)
            {
                return;
            }

            var statutModifie = false;
            foreach (var regle in satisfaites)
            {
                if (profondeur >= LimitesAutomatisation.ProfondeurMax)
                {
                    Journaliser(regle, ticketId, profondeur, ResultatAutomatisation.Boucle,
                        $"Chaîne de règles arrêtée à la profondeur {profondeur} (limite {LimitesAutomatisation.ProfondeurMax}) : règles qui se déclenchent mutuellement.");
                    aPublier.Add(new BoucleAutomatisation(projetId, regle.Id, ticketId, projet.ChefProjetId));
                    continue;
                }

                try
                {
                    var effets = await service.AppliquerAsync(projet, regle, ticket, horloge.Aujourdhui, c);
                    Journaliser(regle, ticketId, profondeur, ResultatAutomatisation.Succes, null);
                    appliquees++;
                    statutModifie |= effets.StatutModifie;
                    aPublier.AddRange(effets.Notifies.Select(d => new NotificationAutomatisation(projetId, ticketId, d, false)));
                    aPublier.AddRange(effets.Escalades.Select(d => new NotificationAutomatisation(projetId, ticketId, d, true)));
                }
                catch (RegleMetierException ex)
                {
                    Journaliser(regle, ticketId, profondeur, ResultatAutomatisation.Echec, ex.Message);
                }
            }

            if (statutModifie)
            {
                aPublier.Add(new StatutElementModifie(TypeCibleCommentaire.Ticket, ticketId, projetId, acteurId, profondeur + 1));
            }

            await unite.CommitAsync(c);
            if (statutModifie)
            {
                await avancement.RecalculerAsync(projet, c); // caches tâche / phase / projet, même transaction et même verrou
                await unite.CommitAsync(c);
            }
        }, ct);

        foreach (var evenement in aPublier)
        {
            await evenements.PublierAsync(evenement, ct);
        }

        return appliquees;
    }

    private void Journaliser(RegleAutomatisation regle, Guid ticketId, int profondeur, ResultatAutomatisation resultat, string? detail) =>
        regles.AjouterExecution(new ExecutionAutomatisation
        {
            RegleId = regle.Id,
            ProjetId = regle.ProjetId,
            TicketId = ticketId,
            DateExecution = horloge.Maintenant,
            Profondeur = (short)profondeur,
            Resultat = resultat,
            Detail = detail is null || detail.Length <= 1000 ? detail : detail[..1000],
        });

    private async Task<RegleAutomatisation> RegleAsync(Guid projetId, Guid regleId, CancellationToken ct) =>
        await regles.ObtenirAsync(projetId, regleId, ct) ?? throw new IntrouvableException("Règle d'automatisation introuvable.");
}
