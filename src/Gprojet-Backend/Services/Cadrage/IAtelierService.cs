using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Cadrage;

/// <summary>
/// Règles des ateliers de brainstorming. Le projet est chargé avec son équipe (<c>ObtenirPourSuiviAsync</c>) ; aucun enregistrement ici.
/// Écriture : mêmes habilitations que le suivi du projet (observateur : 403). Session terminée : lecture seule (409).
/// Animateur de la session ou chef (rôle hiérarchique autre qu'agent) : clôture, minuteur, modification / suppression des post-its d'autrui.
/// Seul le service sait qui a écrit un post-it : l'auteur n'est jamais exposé par ces méthodes en mode anonyme (c'est l'orchestrateur qui mappe).
/// </summary>
public interface IAtelierService
{
    /// <summary>Vrai si l'appelant anime la session ou est chef.</summary>
    bool PeutAnimer(SessionAtelier session, Perimetre perimetre);

    Task CreerSessionAsync(Projet projet, SessionAtelier saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task OuvrirAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    Task CloreAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    Task DemarrerMinuteurAsync(Projet projet, SessionAtelier session, Perimetre perimetre, short dureeMin, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default);

    Task ArreterMinuteurAsync(Projet projet, SessionAtelier session, Perimetre perimetre, DateOnly jour, CancellationToken ct = default);

    /// <summary>Ajoute le post-it (texte et position de <paramref name="saisie"/>, auteur = acteur) : nombre de post-its borné (422).</summary>
    Task AjouterPostItAsync(Projet projet, SessionAtelier session, PostIt saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Texte et groupe : auteur du post-it, animateur ou chef (403 sinon).</summary>
    Task ModifierPostItAsync(Projet projet, SessionAtelier session, PostIt existant, string libelle, string? groupe, Perimetre perimetre, DateOnly jour, CancellationToken ct = default);

    /// <summary>Position et groupe : tout participant qui écrit (tableau collaboratif).</summary>
    Task DeplacerPostItAsync(Projet projet, SessionAtelier session, PostIt existant, decimal x, decimal y, string? groupe, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Auteur, animateur ou chef (403 sinon) ; les votes du post-it sont supprimés avec lui.</summary>
    Task SupprimerPostItAsync(Projet projet, SessionAtelier session, PostIt postIt, Perimetre perimetre, DateOnly jour, CancellationToken ct = default);

    /// <summary>Un vote par agent et par post-it (409), au plus <c>VotesParAgentEtSession</c> par session (422).</summary>
    Task VoterAsync(Projet projet, SessionAtelier session, PostIt postIt, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Retire le vote de l'acteur (404 s'il n'a pas voté).</summary>
    Task RetirerVoteAsync(Projet projet, SessionAtelier session, PostIt postIt, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
