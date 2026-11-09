using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Projets;

public sealed class SuiviProjetService(
    IProjetRepository projets,
    IAgentRepository agents,
    IDroitsService droits) : ISuiviProjetService
{
    public StatutJalon StatutCalcule(Jalon jalon, DateOnly jour) => jalon switch
    {
        { Statut: StatutJalon.Annule } => StatutJalon.Annule,
        { DateReelle: not null } => StatutJalon.Atteint,
        _ => jalon.DatePrevue < jour ? StatutJalon.EnRetard : StatutJalon.AVenir,
    };

    public async Task CreerJalonAsync(Projet projet, Jalon saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await PreparerJalonAsync(projet, saisie, acteurId, jour, ct);
        saisie.ProjetId = projet.Id;
        projets.AjouterJalon(saisie);
    }

    public async Task ModifierJalonAsync(Projet projet, Jalon existant, Jalon saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await PreparerJalonAsync(projet, saisie, acteurId, jour, ct);
        existant.Libelle = saisie.Libelle;
        existant.DatePrevue = saisie.DatePrevue;
        existant.DateReelle = saisie.DateReelle;
        existant.PhaseId = saisie.PhaseId;
        existant.Statut = saisie.Statut;
    }

    public async Task SupprimerJalonAsync(Projet projet, Jalon jalon, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        projets.SupprimerJalon(jalon);
    }

    public async Task CreerRaidAsync(Projet projet, ElementRaid saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerResponsableAdmissibleAsync(projet, saisie.ResponsableId, jour, ct);
        saisie.ProjetId = projet.Id;
        projets.AjouterRaid(saisie);
    }

    public async Task ModifierRaidAsync(Projet projet, ElementRaid existant, ElementRaid saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerResponsableAdmissibleAsync(projet, saisie.ResponsableId, jour, ct);
        existant.Type = saisie.Type;
        existant.Titre = saisie.Titre;
        existant.Description = saisie.Description;
        existant.Probabilite = saisie.Probabilite;
        existant.Impact = saisie.Impact;
        existant.Statut = saisie.Statut;
        existant.PlanAction = saisie.PlanAction;
        existant.Echeance = saisie.Echeance;
        existant.ResponsableId = saisie.ResponsableId;
    }

    public async Task SupprimerRaidAsync(Projet projet, ElementRaid element, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        projets.SupprimerRaid(element);
    }

    private async Task PreparerJalonAsync(Projet projet, Jalon saisie, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        await ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.PhaseId is { } phase && !await projets.PhaseDuProjetAsync(projet.Id, phase, ct))
        {
            throw new RegleMetierException("La phase n'appartient pas à ce projet.");
        }

        saisie.Statut = StatutCalcule(saisie, jour);
    }

    public async Task<bool> PeutEcrireAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default) =>
        EstOuvert(projet) && await EstHabiliteAsync(projet, acteurId, jour, ct);

    public async Task ExigerEcritureAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        if (!await EstHabiliteAsync(projet, acteurId, jour, ct))
        {
            throw new AccesRefuseException("Seuls le chef de l'entité détentrice (et ses délégataires), le chef de projet et les membres de l'équipe modifient le suivi du projet.");
        }

        if (!EstOuvert(projet))
        {
            throw new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.");
        }
    }

    private static bool EstOuvert(Projet projet) => projet.Statut is not (StatutProjet.Cloture or StatutProjet.Archive);

    // Membre actif à la date (le chef de projet est un membre de rôle CHEF_PROJET) : une appartenance échue n'écrit plus.
    private async Task<bool> EstHabiliteAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        var detentrice = projet.EntitePorteuseId ?? projet.EntiteCreatriceId;
        return projet.MembreProjets.Any(m => m.AgentId == acteurId && m.RoleProjet != RoleProjet.Observateur && m.EstActifLe(jour))
               || (await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct)).Any(e => e.Id == detentrice);
    }

    public async Task ExigerResponsableAdmissibleAsync(Projet projet, Guid? responsableId, DateOnly jour, CancellationToken ct = default)
    {
        if (responsableId is not { } id)
        {
            return;
        }

        var agent = await agents.ObtenirAsync(id, ct);
        var detentrice = projet.EntitePorteuseId is null ? projet.EntiteCreatrice : projet.EntitePorteuse;
        if (agent is not { Actif: true } || !(projet.MembreProjets.Any(m => m.AgentId == id && m.EstActifLe(jour)) || detentrice?.ResponsableId == id))
        {
            throw new RegleMetierException("Le responsable doit être un agent actif de l'équipe du projet ou le chef de l'entité détentrice.");
        }
    }
}
