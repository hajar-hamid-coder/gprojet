using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories.Temps;

namespace Gprojet.Backend.Services.Temps;

public sealed class SaisieTempsService(IFeuilleTempsRepository feuilles, ICategorieActiviteRepository categories) : ISaisieTempsService
{
    private const decimal MaxHeuresParJour = 24m;

    public FeuilleTemps CreerFeuille(Guid agentId, DateOnly semaine)
    {
        var feuille = new FeuilleTemps { AgentId = agentId, SemaineDebut = semaine };
        feuilles.Ajouter(feuille);
        return feuille;
    }

    public async Task AjouterAsync(FeuilleTemps feuille, SaisieTemps saisie, Perimetre perimetre, CancellationToken ct = default)
    {
        ExigerModifiable(feuille);
        await ControlerAsync(feuille, saisie, null, false, perimetre, ct);
        saisie.Feuille = feuille;
        saisie.AgentId = feuille.AgentId;
        feuilles.AjouterSaisie(saisie);
    }

    public async Task ModifierAsync(SaisieTemps existante, SaisieTemps saisie, Perimetre perimetre, CancellationToken ct = default)
    {
        ExigerModifiable(existante.Feuille);
        await ControlerAsync(existante.Feuille, saisie, existante.Id, saisie.CategorieId == existante.CategorieId, perimetre, ct);
        existante.DateSaisie = saisie.DateSaisie;
        existante.DureeH = saisie.DureeH;
        existante.CategorieId = saisie.CategorieId;
        existante.ProjetId = saisie.ProjetId;
        existante.TacheId = saisie.TacheId;
        existante.TicketId = saisie.TicketId;
        existante.Commentaire = saisie.Commentaire;
    }

    public void Supprimer(SaisieTemps existante)
    {
        ExigerModifiable(existante.Feuille);
        feuilles.SupprimerSaisie(existante);
    }

    private static void ExigerModifiable(FeuilleTemps feuille)
    {
        if (feuille.Statut is not (StatutFeuilleTemps.Brouillon or StatutFeuilleTemps.Rejetee))
        {
            throw new RegleMetierException("La feuille de temps est en lecture seule (soumise, validée ou verrouillée).");
        }
    }

    public Task ControlerRattachementAsync(SaisieTemps saisie, Guid agentId, Perimetre perimetre, CancellationToken ct = default) =>
        ControlerRattachementAsync(agentId, saisie, false, perimetre, ct);

    /// <summary>Contrôle la saisie et renseigne <c>ProjetId</c> (déduit de la tâche). <paramref name="categorieInchangee"/> tolère une catégorie désactivée depuis.</summary>
    private async Task ControlerAsync(FeuilleTemps feuille, SaisieTemps saisie, Guid? sauf, bool categorieInchangee, Perimetre perimetre, CancellationToken ct)
    {
        if (saisie.DateSaisie < feuille.SemaineDebut || saisie.DateSaisie > feuille.SemaineDebut.AddDays(6))
        {
            throw new RegleMetierException("La date de saisie doit appartenir à la semaine de la feuille.");
        }

        await ControlerRattachementAsync(feuille.AgentId, saisie, categorieInchangee, perimetre, ct);

        var total = await feuilles.TotalJourAsync(feuille.AgentId, saisie.DateSaisie, sauf, ct);
        if (total + saisie.DureeH > MaxHeuresParJour)
        {
            throw new RegleMetierException($"Le total du jour dépasserait {MaxHeuresParJour:0} h ({total:0.##} h déjà saisies).");
        }
    }

    /// <summary>Catégorie, tâche, ticket, projet et appartenance à l'équipe (tout sauf le plafond horaire).</summary>
    private async Task ControlerRattachementAsync(Guid agentId, SaisieTemps saisie, bool categorieInchangee, Perimetre perimetre, CancellationToken ct)
    {
        var categorie = await categories.GetByIdAsync(saisie.CategorieId, ct) ?? throw new RequeteInvalideException("Catégorie d'activité inconnue.");
        if (!categorie.Actif && !categorieInchangee)
        {
            throw new RegleMetierException("Cette catégorie d'activité est désactivée.");
        }

        saisie.ProjetId = null;
        if (!categorie.EstProjet)
        {
            if (saisie.TacheId is not null || saisie.TicketId is not null)
            {
                throw new RegleMetierException("Une activité hors projet n'accepte ni tâche ni ticket.");
            }
        }
        else
        {
            await ControlerProjetAsync(agentId, saisie, perimetre, ct);
        }
    }

    private async Task ControlerProjetAsync(Guid agentId, SaisieTemps saisie, Perimetre perimetre, CancellationToken ct)
    {
        var tacheId = saisie.TacheId ?? throw new RegleMetierException("La tâche est obligatoire pour une activité de projet.");
        var tache = await feuilles.ObtenirTacheAsync(tacheId, perimetre, ct) ?? throw new IntrouvableException("Tâche introuvable.");
        if (tache.Projet.Statut is StatutProjet.Cloture or StatutProjet.Archive)
        {
            throw new RegleMetierException("Le projet est clos : plus de temps saisi.");
        }

        if (!await feuilles.EstMembreAsync(tache.ProjetId, agentId, saisie.DateSaisie, ct))
        {
            throw new RegleMetierException("L'agent n'est pas membre du projet à cette date.");
        }

        if (saisie.TicketId is { } ticketId)
        {
            var ticket = await feuilles.ObtenirTicketAsync(ticketId, perimetre, ct) ?? throw new IntrouvableException("Ticket introuvable.");
            if (ticket.TacheId != tache.Id)
            {
                throw new RegleMetierException("Le ticket n'appartient pas à la tâche.");
            }
        }

        saisie.ProjetId = tache.ProjetId;
    }
}
