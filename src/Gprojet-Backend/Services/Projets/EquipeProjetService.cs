using System.Globalization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Projets;

public sealed class EquipeProjetService(
    IProjetRepository projets,
    IAgentRepository agents,
    IDroitsService droits) : IEquipeProjetService
{
    public async Task<ResultatEquipe> AjouterAsync(Projet projet, Guid agentId, MembreProjet saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        if (projet.MembreProjets.Any(m => m.AgentId == agentId))
        {
            throw new ConflitException("Cet agent fait déjà partie de l'équipe du projet.");
        }

        var agent = await agents.ObtenirAsync(agentId, ct) ?? throw new RequeteInvalideException("Agent inconnu.");
        ExigerAdmissible(projet, agent, saisie.RoleProjet);
        saisie.ProjetId = projet.Id;
        saisie.AgentId = agentId;
        saisie.AffecteParId = acteurId;
        projets.AjouterMembre(saisie);
        return new(saisie, await AvertissementAsync(saisie, ct));
    }

    public async Task<ResultatEquipe> ModifierAsync(Projet projet, Guid membreId, RoleProjet? role, decimal quotaPct, DateOnly? debut, DateOnly? fin, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        var membre = Trouver(projet, membreId);
        if (role is not null && role != membre.RoleProjet)
        {
            if (membre.RoleProjet == RoleProjet.ChefProjet || role == RoleProjet.ChefProjet)
            {
                throw new RegleMetierException("Le rôle de chef de projet ne change que par la désignation d'un autre chef.");
            }

            var agent = await agents.ObtenirAsync(membre.AgentId, ct) ?? throw new RegleMetierException("L'agent n'existe plus.");
            ExigerAdmissible(projet, agent, role.Value);
            membre.RoleProjet = role.Value;
        }

        membre.QuotaPct = quotaPct;
        membre.DateDebut = debut;
        membre.DateFin = fin;
        return new(membre, await AvertissementAsync(membre, ct));
    }

    public async Task<MembreProjet> RetirerAsync(Projet projet, Guid membreId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        var membre = Trouver(projet, membreId);
        if (membre.RoleProjet == RoleProjet.ChefProjet)
        {
            projet.ChefProjetId = null;
        }

        projets.SupprimerMembre(membre);
        return membre;
    }

    public async Task<ResultatEquipe> DesignerChefAsync(Projet projet, Guid agentId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        var membre = projet.MembreProjets.FirstOrDefault(m => m.AgentId == agentId && m.EstActifLe(jour))
                     ?? throw new RegleMetierException("Le chef de projet doit d'abord être membre actif de l'équipe.");
        if (membre.RoleProjet == RoleProjet.Observateur)
        {
            throw new RegleMetierException("Un observateur ne peut pas être chef de projet : passez-le membre d'abord.");
        }

        foreach (var ancien in projet.MembreProjets.Where(m => m.RoleProjet == RoleProjet.ChefProjet && m.Id != membre.Id))
        {
            ancien.RoleProjet = RoleProjet.Membre;
        }

        membre.RoleProjet = RoleProjet.ChefProjet;
        projet.ChefProjetId = agentId;
        return new(membre, null);
    }

    /// <summary>Même règle que la gestion (service porteur, droit d'affecter, statut EN_COURS), sans lever d'exception.</summary>
    public async Task<bool> PeutGererAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default) =>
        projet.Statut == StatutProjet.EnCours && await EstChefPorteuseAsync(projet, acteurId, jour, ct);

    /// <summary>Gestion par le chef du service porteur ou son délégataire (droit d'affecter) ; projet EN_COURS porté par un service.</summary>
    private async Task ExigerGestionAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        if (projet.EntitePorteuseId is null)
        {
            throw new RegleMetierException("Le projet n'est pas encore porté par un service : l'équipe se constitue après l'affectation.");
        }

        if (!await EstChefPorteuseAsync(projet, acteurId, jour, ct))
        {
            throw new AccesRefuseException("Seuls le chef du service porteur et ses délégataires (droit d'affecter) gèrent l'équipe du projet.");
        }

        if (projet.Statut != StatutProjet.EnCours)
        {
            throw new RegleMetierException("L'équipe ne se gère que sur un projet en cours.");
        }
    }

    private async Task<bool> EstChefPorteuseAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct) =>
        projet.EntitePorteuseId is { } porteuse
        && (await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct)).Any(e => e.Id == porteuse);

    private static void ExigerAdmissible(Projet projet, Agent agent, RoleProjet role)
    {
        if (!agent.Actif)
        {
            throw new RegleMetierException("L'agent est inactif.");
        }

        // Règle métier (422) : seuls les agents du service porteur sont membres ; tout agent actif peut observer.
        if (role != RoleProjet.Observateur && agent.EntiteId != projet.EntitePorteuseId)
        {
            throw new RegleMetierException("Un membre doit appartenir au service porteur du projet (seul un observateur peut venir d'ailleurs).");
        }
    }

    private static MembreProjet Trouver(Projet projet, Guid membreId) =>
        projet.MembreProjets.FirstOrDefault(m => m.Id == membreId) ?? throw new IntrouvableException("Membre introuvable.");

    /// <summary>Avertit (sans bloquer) si le quota cumulé de l'agent, observateurs exclus, dépasse 100 % sur la période.</summary>
    private async Task<string?> AvertissementAsync(MembreProjet membre, CancellationToken ct)
    {
        if (membre.RoleProjet == RoleProjet.Observateur)
        {
            return null;
        }

        var autres = await projets.SommeQuotasAutresMembresAsync(membre.AgentId, membre.Id, membre.DateDebut, membre.DateFin, ct);
        var total = autres + membre.QuotaPct;
        return total > 100m
            ? string.Create(CultureInfo.InvariantCulture, $"Surcharge : l'agent est engagé à {total:0.##} % sur cette période (plus de 100 %).")
            : null;
    }
}
