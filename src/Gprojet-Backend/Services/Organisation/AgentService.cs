using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class AgentService(IAgentRepository agents, IEntiteOrganisationnelleRepository entites, IHorloge horloge) : IAgentService
{
    public async Task<Agent> CreerAsync(
        string matricule, string nom, string prenom, string email, string? telephone,
        EntiteOrganisationnelle entite, Guid? fonctionId, decimal capaciteHebdoH, CancellationToken ct = default)
    {
        VerifierEntiteActive(entite);
        if (await agents.MatriculeExisteAsync(matricule, ct))
        {
            throw new ConflitException($"Le matricule « {matricule} » est déjà utilisé.");
        }

        var fonction = await VerifierEmailEtFonctionAsync(email, null, fonctionId, ct);
        var agent = new Agent
        {
            Matricule = matricule,
            Nom = nom,
            Prenom = prenom,
            Email = email,
            Telephone = telephone,
            EntiteId = entite.Id,
            Entite = entite,
            FonctionId = fonctionId,
            Fonction = fonction,
            CapaciteHebdoH = capaciteHebdoH,
        };
        agents.Ajouter(agent);
        OuvrirRattachement(agent, entite, "Création");
        return agent;
    }

    public async Task ModifierAsync(Agent agent, string nom, string prenom, string email, string? telephone, Guid? fonctionId, decimal capaciteHebdoH, CancellationToken ct = default)
    {
        var fonction = await VerifierEmailEtFonctionAsync(email, agent.Id, fonctionId, ct);
        agent.Nom = nom;
        agent.Prenom = prenom;
        agent.Email = email;
        agent.Telephone = telephone;
        agent.FonctionId = fonctionId;
        agent.Fonction = fonction;
        agent.CapaciteHebdoH = capaciteHebdoH;
    }

    public async Task MuterAsync(Agent agent, EntiteOrganisationnelle nouvelleEntite, string? motif, CancellationToken ct = default)
    {
        if (!agent.Actif)
        {
            throw new RequeteInvalideException("Un agent inactif ne peut pas être muté.");
        }

        VerifierEntiteActive(nouvelleEntite);
        if (nouvelleEntite.Id == agent.EntiteId)
        {
            throw new RequeteInvalideException("L'agent est déjà rattaché à cette entité.");
        }

        // Choix restrictif : un responsable ne part pas tant qu'il dirige ; il faut d'abord nommer un successeur.
        if (await entites.ObtenirDirigeeAsync(agent.Id, ct) is { } dirigee)
        {
            throw new ConflitException($"L'agent dirige l'entité « {dirigee.Code} » : nommez d'abord un autre responsable.");
        }

        var aujourdhui = horloge.Aujourdhui;
        if (await agents.ObtenirRattachementOuvertAsync(agent.Id, ct) is { } ouvert)
        {
            // ck_rattachement_dates impose date_fin >= date_debut : un rattachement ouvert aujourd'hui ne peut pas être clos la veille.
            if (ouvert.DateDebut >= aujourdhui)
            {
                throw new ConflitException("Le rattachement actuel date d'aujourd'hui : la mutation est possible dès demain.");
            }

            ouvert.DateFin = aujourdhui.AddDays(-1);
        }

        OuvrirRattachement(agent, nouvelleEntite, motif);
        agent.EntiteId = nouvelleEntite.Id;
        agent.Entite = nouvelleEntite;
    }

    public void OuvrirRattachement(Agent agent, EntiteOrganisationnelle entite, string? motif)
    {
        // Contrôle métier avant le filet de l'index unique ux_rattachement_en_cours.
        if (agent.Rattachements.Any(r => r.DateFin is null))
        {
            throw new ConflitException("L'agent a déjà un rattachement ouvert.");
        }

        var rattachement = new Rattachement { Agent = agent, AgentId = agent.Id, EntiteId = entite.Id, DateDebut = horloge.Aujourdhui, Motif = motif };
        agent.Rattachements.Add(rattachement);
        agents.Ajouter(rattachement);
    }

    public void DefinirCompetence(Agent agent, Competence competence, short niveau)
    {
        if (agent.AgentCompetences.FirstOrDefault(c => c.CompetenceId == competence.Id) is { } existante)
        {
            existante.Niveau = niveau;
            return;
        }

        var ajoutee = new AgentCompetence { AgentId = agent.Id, CompetenceId = competence.Id, Competence = competence, Niveau = niveau };
        agent.AgentCompetences.Add(ajoutee);
        agents.Ajouter(ajoutee);
    }

    public void RetirerCompetence(Agent agent, Guid competenceId)
    {
        var existante = agent.AgentCompetences.FirstOrDefault(c => c.CompetenceId == competenceId)
                        ?? throw new IntrouvableException("L'agent n'a pas cette compétence.");
        agent.AgentCompetences.Remove(existante);
        agents.Supprimer(existante);
    }

    private static void VerifierEntiteActive(EntiteOrganisationnelle entite)
    {
        if (!entite.Actif)
        {
            throw new RequeteInvalideException("L'entité est inactive.");
        }
    }

    private async Task<Fonction?> VerifierEmailEtFonctionAsync(string email, Guid? sauf, Guid? fonctionId, CancellationToken ct)
    {
        if (await agents.EmailExisteAsync(email, sauf, ct))
        {
            throw new ConflitException("Cet e-mail est déjà utilisé.");
        }

        if (fonctionId is not { } f)
        {
            return null;
        }

        return await agents.ObtenirFonctionAsync(f, ct) ?? throw new RequeteInvalideException("Fonction inconnue.");
    }
}
