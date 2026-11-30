using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Services.Commun.Vues;

namespace Gprojet.Backend.Services.Commun;

public sealed class VueService(IVueRepository vues) : IVueService
{
    public NoeudRequete Analyser(CibleVue cible, string requete) => AnalyseurRequete.Analyser(cible, requete);

    public async Task<VueEnregistree> CreerAsync(Perimetre perimetre, string nom, CibleVue cible, string requete, Guid? partageEntiteId, CancellationToken ct = default)
    {
        var vue = new VueEnregistree { AgentId = perimetre.AgentId };
        await RenseignerAsync(perimetre, vue, nom, cible, requete, partageEntiteId, ct);
        vues.Ajouter(vue);
        return vue;
    }

    public async Task ModifierAsync(Perimetre perimetre, VueEnregistree vue, string nom, CibleVue cible, string requete, Guid? partageEntiteId, CancellationToken ct = default)
    {
        VerifierProprietaire(perimetre.AgentId, vue);
        await RenseignerAsync(perimetre, vue, nom, cible, requete, partageEntiteId, ct);
    }

    public void Supprimer(Guid agentId, VueEnregistree vue)
    {
        VerifierProprietaire(agentId, vue);
        vues.Supprimer(vue);
    }

    public async Task<IReadOnlyList<LigneVue>> ExecuterAsync(Perimetre perimetre, CibleVue cible, string requete, CancellationToken ct = default)
    {
        var noeud = Analyser(cible, requete);
        return cible switch
        {
            CibleVue.Projet => await vues.ListerProjetsAsync(perimetre, ConstructeurPredicat.Construire<Entities.Projets.Projet>(noeud, perimetre.AgentId, perimetre.Date), LimitesVue.ResultatsMax, ct),
            CibleVue.Tache => await vues.ListerTachesAsync(perimetre, ConstructeurPredicat.Construire<Entities.Planification.Tache>(noeud, perimetre.AgentId, perimetre.Date), LimitesVue.ResultatsMax, ct),
            _ => await vues.ListerTicketsAsync(perimetre, ConstructeurPredicat.Construire<Entities.Planification.Ticket>(noeud, perimetre.AgentId, perimetre.Date), LimitesVue.ResultatsMax, ct),
        };
    }

    private async Task RenseignerAsync(Perimetre perimetre, VueEnregistree vue, string nom, CibleVue cible, string requete, Guid? partageEntiteId, CancellationToken ct)
    {
        Analyser(cible, requete);
        if (partageEntiteId is { } entite && !await vues.EntiteVisibleAsync(perimetre, entite, ct))
        {
            throw new AccesRefuseException("Une vue ne se partage qu'avec une entité de votre périmètre.");
        }

        if (await vues.NomUtiliseAsync(perimetre.AgentId, cible, nom, vue.Id, ct))
        {
            throw new ConflitException("Vous avez déjà une vue de ce nom pour cette cible.");
        }

        (vue.Nom, vue.Cible, vue.Requete, vue.PartageEntiteId) = (nom, cible, requete, partageEntiteId);
        vue.PartageEntite = null;
    }

    private static void VerifierProprietaire(Guid agentId, VueEnregistree vue)
    {
        if (vue.AgentId != agentId)
        {
            throw new AccesRefuseException("Seul le propriétaire d'une vue peut la modifier ou la supprimer.");
        }
    }
}
