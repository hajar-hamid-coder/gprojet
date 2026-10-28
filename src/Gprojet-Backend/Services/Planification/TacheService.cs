using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class TacheService(ITacheRepository taches, ISuiviProjetService suivi) : ITacheService
{
    public decimal CalculerPert(decimal optimiste, decimal probable, decimal pessimiste) =>
        Math.Round((optimiste + 4 * probable + pessimiste) / 6, 2, MidpointRounding.AwayFromZero);

    public async Task CreerAsync(Projet projet, Phase phase, Tache saisie, decimal? probableH, short? ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerResponsable(projet, saisie.ResponsableId, jour);
        Estimer(saisie, probableH);
        saisie.ProjetId = projet.Id;
        saisie.PhaseId = phase.Id;
        saisie.Phase = phase;
        saisie.StatutId = await taches.StatutInitialIdAsync(ct)
            ?? throw new RegleMetierException("Aucun workflow de tâche par défaut : impossible de créer la tâche.");
        saisie.ResteAFaireH = saisie.ChargeEstimeeH;
        taches.Ajouter(saisie);
        var liste = await taches.ListerSuiviesDeLaPhaseAsync(phase.Id, ct);
        liste.Insert(Math.Clamp((ordre ?? short.MaxValue) - 1, 0, liste.Count), saisie);
        Wbs.Renumeroter(liste);
    }

    public async Task ModifierAsync(Projet projet, Tache existante, Tache saisie, decimal? probableH, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.ResponsableId != existante.ResponsableId)
        {
            ExigerResponsable(projet, saisie.ResponsableId, jour);
        }

        Estimer(saisie, probableH);
        existante.Titre = saisie.Titre;
        existante.Description = saisie.Description;
        existante.ModeExecution = saisie.ModeExecution;
        existante.Priorite = saisie.Priorite;
        existante.ResponsableId = saisie.ResponsableId;
        existante.DateDebutPrevue = saisie.DateDebutPrevue;
        existante.DateFinPrevue = saisie.DateFinPrevue;
        existante.ChargeOptimisteH = saisie.ChargeOptimisteH;
        existante.ChargeEstimeeH = saisie.ChargeEstimeeH;
        existante.ChargePessimisteH = saisie.ChargePessimisteH;
        if (existante.AvancementPct == 0)
        {
            existante.ResteAFaireH = saisie.ChargeEstimeeH;
        }

        existante.EstRecurrente = saisie.EstRecurrente;
        existante.RegleRecurrence = saisie.EstRecurrente ? saisie.RegleRecurrence : null;
    }

    public async Task DeplacerAsync(Projet projet, Tache tache, Phase phaseCible, short ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        var origine = tache.PhaseId;
        var cible = await taches.ListerSuiviesDeLaPhaseAsync(phaseCible.Id, ct);
        var courante = cible.SingleOrDefault(t => t.Id == tache.Id);
        if (courante is null)
        {
            tache.PhaseId = phaseCible.Id;
            tache.Phase = phaseCible;
            courante = tache;
        }

        cible.Remove(courante);
        cible.Insert(Math.Clamp(ordre - 1, 0, cible.Count), courante);
        Wbs.Renumeroter(cible);
        if (origine != phaseCible.Id)
        {
            Wbs.Renumeroter((await taches.ListerSuiviesDeLaPhaseAsync(origine, ct)).Where(t => t.Id != tache.Id).ToList());
        }
    }

    public async Task SupprimerAsync(Projet projet, Tache tache, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (await taches.EstReferenceeAsync(tache.Id, ct))
        {
            throw new ConflitException("Cette tâche a des tickets, du temps saisi ou des dépendances : elle ne peut pas être supprimée.");
        }

        taches.Supprimer(tache);
        Wbs.Renumeroter((await taches.ListerSuiviesDeLaPhaseAsync(tache.PhaseId, ct)).Where(t => t.Id != tache.Id).ToList());
    }

    /// <summary>Trois points : PERT ; sinon la charge estimée saisie est conservée et O / P sont vides.</summary>
    private void Estimer(Tache saisie, decimal? probableH)
    {
        if (saisie.ChargeOptimisteH is { } o && probableH is { } m && saisie.ChargePessimisteH is { } p)
        {
            saisie.ChargeEstimeeH = CalculerPert(o, m, p);
        }
        else
        {
            saisie.ChargeOptimisteH = null;
            saisie.ChargePessimisteH = null;
        }
    }

    private static void ExigerResponsable(Projet projet, Guid? responsableId, DateOnly jour)
    {
        if (responsableId is { } id
            && !projet.MembreProjets.Any(m => m.AgentId == id && m.RoleProjet != RoleProjet.Observateur && m.EstActifLe(jour)))
        {
            throw new RequeteInvalideException("Le responsable doit être un membre actif de l'équipe du projet.");
        }
    }

    private async Task ExigerEcritureAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        if (!await suivi.PeutEcrireAsync(projet, acteurId, jour, ct))
        {
            throw projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient les tâches.");
        }
    }
}
