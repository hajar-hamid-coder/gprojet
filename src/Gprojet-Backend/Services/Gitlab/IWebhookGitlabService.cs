using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;

namespace Gprojet.Backend.Services.Gitlab;

/// <summary>
/// Règles des webhooks GitLab entrants. Tout est fait au nom de l'agent identifié, dans son périmètre ; pas de commit (le cas d'usage s'en charge).
/// </summary>
public interface IWebhookGitlabService
{
    /// <summary>Premier agent actif dont le courriel est dans la liste (insensible à la casse) ; null si aucun.</summary>
    Task<Guid?> IdentifierAgentAsync(IReadOnlyList<string> emails, CancellationToken ct = default);

    /// <summary>Numéros de ticket (PRJ-2026-0042-T153) cités dans le texte, en majuscules, sans doublon.</summary>
    IReadOnlyList<string> NumerosDeTickets(string texte);

    /// <summary>
    /// Dans la transaction du cas d'usage : verrouille le projet du ticket, ajoute un commentaire de lien (une seule fois par référence) puis applique la
    /// transition de l'action (MR ouverte : EN_REVUE, fusionnée : A_TESTER) par <c>ITicketService</c> ; une transition refusée est ignorée.
    /// Null si le ticket n'existe pas dans le périmètre.
    /// </summary>
    Task<ResultatRattachement?> RattacherAsync(ElementGitlab element, ActionGitlab action, string numero, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>
    /// Dans la transaction du cas d'usage : « Time 2h » dans le texte de temps du ticket donné = saisie de source GITLAB du jour, sauf si cette référence a
    /// déjà été imputée. Vrai si une saisie a été ajoutée. Les règles de saisie habituelles s'appliquent (feuille modifiable, 24 h, équipe : 422).
    /// </summary>
    Task<bool> ImputerTempsAsync(ElementGitlab element, Guid ticketId, Perimetre perimetre, CancellationToken ct = default);
}
