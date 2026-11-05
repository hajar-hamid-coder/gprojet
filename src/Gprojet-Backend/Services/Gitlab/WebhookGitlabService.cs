using System.Globalization;
using System.Text.RegularExpressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Commun;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Services.Gitlab;

public sealed partial class WebhookGitlabService(
    IAgentRepository agents,
    ITicketRepository tickets,
    IProjetRepository projets,
    ICommentaireRepository commentairesLecture,
    ICommentaireService commentaires,
    ITicketService ticketService,
    IFeuilleTempsRepository feuilles,
    ISaisieTempsService saisies,
    ICategorieActiviteRepository categories,
    IHorloge horloge) : IWebhookGitlabService
{
    private const string CategorieTemps = "DEVELOPPEMENT";

    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z][A-Za-z0-9]*-\d{4}-\d{4}-T\d+(?![0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumeroTicket();

    [GeneratedRegex(@"\bTime\s+(\d+(?:[.,]\d{1,2})?)\s*h\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TempsImpute();

    public async Task<Guid?> IdentifierAgentAsync(IReadOnlyList<string> emails, CancellationToken ct = default)
    {
        foreach (var email in emails.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (await agents.ObtenirActifParEmailAsync(email, ct) is { } agent)
            {
                return agent.Id;
            }
        }

        return null;
    }

    public IReadOnlyList<string> NumerosDeTickets(string texte) =>
        [.. NumeroTicket().Matches(texte).Select(m => m.Value.ToUpperInvariant()).Distinct()];

    public async Task<ResultatRattachement?> RattacherAsync(ElementGitlab element, ActionGitlab action, string numero, Perimetre perimetre, CancellationToken ct = default)
    {
        var visible = await tickets.ObtenirParNumeroAsync(numero, perimetre, ct);
        if (visible is null)
        {
            return null;
        }

        var projet = await projets.VerrouillerPourSuiviAsync(visible.ProjetId, perimetre, ct);
        var ticket = projet is null ? null : await tickets.ObtenirAsync(projet.Id, visible.Id, ct);
        if (projet is null || ticket is null)
        {
            return null;
        }

        var marque = $"[gitlab:{element.Reference}]";
        var lienCree = !(await commentairesLecture.ListerAsync(TypeCibleCommentaire.Ticket, ticket.Id, ct)).Any(c => c.Contenu.Contains(marque, StringComparison.Ordinal));
        if (lienCree)
        {
            await commentaires.AjouterAsync(TypeCibleCommentaire.Ticket, ticket.Id, null, $"{element.Libelle}\n{element.Url}\n{marque}", perimetre, ct);
        }

        var transite = false;
        var cible = action switch { ActionGitlab.MergeRequestOuverte => "EN_REVUE", ActionGitlab.MergeRequestFusionnee => "A_TESTER", _ => null };
        if (cible is not null && await tickets.StatutIdParCodeAsync(ticket.StatutId, cible, ct) is { } versId && versId != ticket.StatutId)
        {
            try
            {
                await ticketService.TransiterAsync(projet, ticket, versId, perimetre.AgentId, horloge.Aujourdhui, ct);
                transite = true;
            }
            catch (Exception e) when (e is RegleMetierException or AccesRefuseException)
            {
                // Transition non déclarée au workflow ou rôle insuffisant : le webhook ne force rien, le lien reste.
            }
        }

        return new ResultatRattachement(projet.Id, ticket.Id, lienCree, transite);
    }

    public async Task<bool> ImputerTempsAsync(ElementGitlab element, Guid ticketId, Perimetre perimetre, CancellationToken ct = default)
    {
        var correspondance = element.TexteTemps is null ? null : TempsImpute().Match(element.TexteTemps);
        if (correspondance is not { Success: true }
            || !decimal.TryParse(correspondance.Groups[1].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var heures)
            || heures is <= 0 or > 24)
        {
            return false;
        }

        var ticket = await feuilles.ObtenirTicketAsync(ticketId, perimetre, ct) ?? throw new IntrouvableException("Ticket introuvable.");
        var categorie = await categories.ObtenirParCodeAsync(CategorieTemps, ct) ?? throw new RegleMetierException($"Catégorie d'activité {CategorieTemps} absente.");
        var jour = horloge.Aujourdhui;
        var semaine = SemaineTemps.LundiDe(jour);
        var feuille = await feuilles.VerrouillerAsync(perimetre.AgentId, semaine, ct);
        // Après le verrou de la feuille : deux livraisons simultanées ne peuvent plus imputer deux fois la même référence.
        if (await feuilles.SaisieGitlabExisteAsync(perimetre.AgentId, element.Reference, ct))
        {
            return false;
        }

        var saisie = new SaisieTemps
        {
            DateSaisie = jour,
            DureeH = heures,
            CategorieId = categorie.Id,
            TacheId = ticket.TacheId,
            TicketId = ticket.Id,
            Commentaire = element.Libelle.Length > 500 ? element.Libelle[..500] : element.Libelle,
            Source = SourceSaisie.Gitlab,
            ReferenceGitlab = element.Reference,
        };
        await saisies.AjouterAsync(feuille ?? saisies.CreerFeuille(perimetre.AgentId, semaine), saisie, perimetre, ct);
        return true;
    }
}
