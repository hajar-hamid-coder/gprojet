using System.Security.Cryptography;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Webhooks;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Commun;

public sealed class WebhookService(IWebhookRepository webhooks, IDroitsService droits) : IWebhookService
{
    public async Task<string> CreerAsync(Projet projet, WebhookSortant saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        ExigerUrl(saisie.Url);
        if ((await webhooks.ListerAsync(projet.Id, ct)).Count >= LimitesApiPublique.WebhooksParProjetMax)
        {
            throw new RegleMetierException($"Au plus {LimitesApiPublique.WebhooksParProjetMax} webhooks par projet.");
        }

        saisie.ProjetId = projet.Id;
        saisie.Secret = "whsec_" + JetonService.Base64Url(RandomNumberGenerator.GetBytes(32));
        webhooks.Ajouter(saisie);
        return saisie.Secret;
    }

    public async Task ModifierAsync(Projet projet, WebhookSortant existant, WebhookSortant saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        ExigerUrl(saisie.Url);
        existant.Nom = saisie.Nom;
        existant.Url = saisie.Url;
        existant.Evenements = saisie.Evenements;
        existant.EstActif = saisie.EstActif;
    }

    public async Task SupprimerAsync(Projet projet, WebhookSortant webhook, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerGestionAsync(projet, acteurId, jour, ct);
        webhooks.Supprimer(webhook);
    }

    private static void ExigerUrl(string url)
    {
        if (!ControleDestinationWebhook.UrlAcceptable(url))
        {
            throw new RequeteInvalideException("L'URL doit être en https vers une adresse publique (réseau interne, loopback et métadonnées refusés).");
        }
    }

    private async Task ExigerGestionAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct)
    {
        var detentrice = projet.EntitePorteuseId ?? projet.EntiteCreatriceId;
        if (projet.ChefProjetId != acteurId && !(await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Affecter, jour, ct)).Any(e => e.Id == detentrice))
        {
            throw new AccesRefuseException("Seuls le chef de projet et le chef de l'entité détentrice (et ses délégataires) gèrent les webhooks.");
        }

        if (projet.Statut is StatutProjet.Cloture or StatutProjet.Archive)
        {
            throw new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.");
        }
    }
}
