using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class PhaseService(IPhaseRepository phases, ITacheRepository taches, ISuiviProjetService suivi) : IPhaseService
{
    public async Task CreerAsync(Projet projet, Phase saisie, short? ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        var existantes = await phases.ListerSuiviesAsync(projet.Id, ct);
        saisie.ProjetId = projet.Id;
        saisie.Statut = StatutPhase.AVenir;
        phases.Ajouter(saisie);
        existantes.Insert(Math.Clamp((ordre ?? short.MaxValue) - 1, 0, existantes.Count), saisie);
        Renumeroter(existantes);
        await RecalculerWbsAsync(projet.Id, ct);
    }

    public async Task ModifierAsync(Projet projet, Phase existante, Phase saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        existante.Code = saisie.Code;
        existante.Nom = saisie.Nom;
        existante.Objectif = saisie.Objectif;
        existante.ModeEnchainement = saisie.ModeEnchainement;
        existante.PctMinChevauchement = saisie.ModeEnchainement == ModeEnchainement.Chevauchement ? saisie.PctMinChevauchement : null;
        existante.CriteresEntree = saisie.CriteresEntree;
        existante.CriteresSortie = saisie.CriteresSortie;
        existante.DateDebutPrevue = saisie.DateDebutPrevue;
        existante.DateFinPrevue = saisie.DateFinPrevue;
    }

    public async Task DeplacerAsync(Projet projet, Phase phase, short ordre, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        var liste = await phases.ListerSuiviesAsync(projet.Id, ct);
        var courante = liste.Single(p => p.Id == phase.Id); // même instance suivie que « phase »
        liste.Remove(courante);
        liste.Insert(Math.Clamp(ordre - 1, 0, liste.Count), courante);
        Renumeroter(liste);
        await RecalculerWbsAsync(projet.Id, ct);
    }

    public async Task SupprimerAsync(Projet projet, Phase phase, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (await phases.ATachesAsync(phase.Id, ct))
        {
            throw new ConflitException("Cette phase contient des tâches : elle ne peut pas être supprimée.");
        }

        phases.Supprimer(phase);
        Renumeroter((await phases.ListerSuiviesAsync(projet.Id, ct)).Where(p => p.Id != phase.Id).ToList());
        await RecalculerWbsAsync(projet.Id, ct);
    }

    public async Task AjouterLivrableAsync(Projet projet, Phase phase, Livrable saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        saisie.PhaseId = phase.Id;
        phases.AjouterLivrable(saisie);
    }

    public async Task ModifierLivrableAsync(Projet projet, Livrable existant, Livrable saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        existant.Libelle = saisie.Libelle;
        existant.Description = saisie.Description;
        existant.Statut = saisie.Statut;
        existant.DatePrevue = saisie.DatePrevue;
        existant.DateLivraison = saisie.DateLivraison;
    }

    public async Task SupprimerLivrableAsync(Projet projet, Livrable livrable, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        phases.SupprimerLivrable(livrable);
    }

    /// <summary>L'ordre d'une phase fait partie du code WBS de ses tâches.</summary>
    private async Task RecalculerWbsAsync(Guid projetId, CancellationToken ct) =>
        Wbs.Recalculer(await taches.ListerSuiviesDuProjetAsync(projetId, ct));

    private static void Renumeroter(List<Phase> ordonnees)
    {
        for (var i = 0; i < ordonnees.Count; i++)
        {
            if (ordonnees[i].Ordre != i + 1)
            {
                ordonnees[i].Ordre = (short)(i + 1);
            }
        }
    }

    private async Task ExigerEcritureAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        if (!await suivi.PeutEcrireAsync(projet, acteurId, jour, ct))
        {
            throw projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient les phases.");
        }
    }
}
