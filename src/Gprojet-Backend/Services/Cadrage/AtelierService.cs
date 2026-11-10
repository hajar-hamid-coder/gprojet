using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Cadrage;

public sealed class AtelierService(IAtelierRepository ateliers, ISuiviProjetService suivi) : IAtelierService
{
    public bool PeutAnimer(SessionAtelier session, Perimetre perimetre) =>
        session.AnimateurId == perimetre.AgentId || perimetre.Role != RoleHierarchique.Agent;

    public async Task CreerSessionAsync(Projet projet, SessionAtelier saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        saisie.ProjetId = projet.Id;
        saisie.AnimateurId = acteurId;
        saisie.Statut = StatutSessionAtelier.Planifiee;
        ateliers.AjouterSession(saisie);
    }

    public async Task OuvrirAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAnimateurAsync(projet, session, perimetre, jour, ct);
        if (session.Statut != StatutSessionAtelier.Planifiee)
        {
            throw new ConflitException("Seule une session planifiée peut être ouverte.");
        }

        session.Statut = StatutSessionAtelier.EnCours;
        session.DebutLe = maintenant;
    }

    public async Task CloreAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAnimateurAsync(projet, session, perimetre, jour, ct);
        if (session.Statut == StatutSessionAtelier.Terminee)
        {
            throw new ConflitException("La session est déjà terminée.");
        }

        session.Statut = StatutSessionAtelier.Terminee;
        session.FinLe = maintenant;
        session.DureeMinuteurMin = null;
    }

    public async Task DemarrerMinuteurAsync(Projet projet, SessionAtelier session, Perimetre perimetre, short dureeMin, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAnimateurAsync(projet, session, perimetre, jour, ct);
        if (session.Statut != StatutSessionAtelier.EnCours)
        {
            throw new ConflitException("Le minuteur ne se démarre que sur une session en cours.");
        }

        // DebutLe = début du minuteur courant : l'horloge de référence est toujours celle du serveur.
        session.DureeMinuteurMin = dureeMin;
        session.DebutLe = maintenant;
    }

    public async Task ArreterMinuteurAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAnimateurAsync(projet, session, perimetre, jour, ct);
        ExigerModifiable(session);
        session.DureeMinuteurMin = null;
    }

    public async Task AjouterPostItAsync(Projet projet, SessionAtelier session, PostIt saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerModifiable(session);
        if (await ateliers.CompterPostItsAsync(session.Id, ct) >= LimitesCadrage.PostItsParSession)
        {
            throw new RegleMetierException($"Une session contient au plus {LimitesCadrage.PostItsParSession} post-its.");
        }

        saisie.SessionId = session.Id;
        saisie.AuteurId = acteurId;
        saisie.Libelle = saisie.Libelle.Trim();
        ateliers.AjouterPostIt(saisie);
    }

    public async Task ModifierPostItAsync(Projet projet, SessionAtelier session, PostIt existant, string libelle, string? groupe, Perimetre perimetre, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAuteurOuAnimateurAsync(projet, session, existant, perimetre, jour, ct);
        existant.Libelle = libelle.Trim();
        existant.Groupe = string.IsNullOrWhiteSpace(groupe) ? null : groupe.Trim();
    }

    public async Task DeplacerPostItAsync(Projet projet, SessionAtelier session, PostIt existant, decimal x, decimal y, string? groupe, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerModifiable(session);
        existant.PositionX = x;
        existant.PositionY = y;
        existant.Groupe = string.IsNullOrWhiteSpace(groupe) ? null : groupe.Trim();
    }

    public async Task SupprimerPostItAsync(Projet projet, SessionAtelier session, PostIt postIt, Perimetre perimetre, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerAuteurOuAnimateurAsync(projet, session, postIt, perimetre, jour, ct);
        foreach (var vote in await ateliers.ListerVotesDuPostItAsync(postIt.Id, ct))
        {
            ateliers.SupprimerVote(vote);
        }

        ateliers.SupprimerPostIt(postIt);
    }

    public async Task VoterAsync(Projet projet, SessionAtelier session, PostIt postIt, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerModifiable(session);
        if (await ateliers.ObtenirVoteAsync(acteurId, postIt.Id, ct) is not null)
        {
            throw new ConflitException("Vous avez déjà voté pour ce post-it.");
        }

        if (await ateliers.CompterVotesDeAgentAsync(session.Id, acteurId, ct) >= LimitesCadrage.VotesParAgentEtSession)
        {
            throw new RegleMetierException($"Vous disposez de {LimitesCadrage.VotesParAgentEtSession} votes par session.");
        }

        ateliers.AjouterVote(new Vote { AgentId = acteurId, PostItId = postIt.Id, Poids = 1 });
    }

    public async Task RetirerVoteAsync(Projet projet, SessionAtelier session, PostIt postIt, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerModifiable(session);
        ateliers.SupprimerVote(await ateliers.ObtenirVoteAsync(acteurId, postIt.Id, ct) ?? throw new IntrouvableException("Vote introuvable."));
    }

    private static void ExigerModifiable(SessionAtelier session)
    {
        if (session.Statut == StatutSessionAtelier.Terminee)
        {
            throw new ConflitException("La session est terminée : elle est en lecture seule.");
        }
    }

    private async Task ExigerAnimateurAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateOnly jour, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(projet, perimetre.AgentId, jour, ct);
        if (!PeutAnimer(session, perimetre))
        {
            throw new AccesRefuseException("Seul l'animateur de la session (ou un chef) peut effectuer cette action.");
        }
    }

    private async Task ExigerAuteurOuAnimateurAsync(Projet projet, SessionAtelier session, PostIt postIt, Perimetre perimetre, DateOnly jour, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(projet, perimetre.AgentId, jour, ct);
        ExigerModifiable(session);
        if (postIt.AuteurId != perimetre.AgentId && !PeutAnimer(session, perimetre))
        {
            throw new AccesRefuseException("Seul l'auteur du post-it, l'animateur ou un chef peut le modifier ou le supprimer.");
        }
    }
}
