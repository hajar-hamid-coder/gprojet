using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Deploiement;
using Gprojet.Backend.Services.Gitlab;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Gitlab;

/// <summary>
/// Webhooks GitLab entrants (le jeton est vérifié en amont, par le contrôleur). Pas d'utilisateur de session : on agit au nom de l'agent dont le courriel
/// correspond (inconnu : événement ignoré), donc dans son périmètre. Chaque ticket est rattaché dans sa propre transaction ; les temps sont imputés en
/// dernier, un refus (feuille soumise, plafond, hors équipe) n'annule pas les liens. Les livraisons rejouées ne changent rien (référence de l'élément).
/// </summary>
public sealed class WebhookGitlabOrchestrator(
    IWebhookGitlabService service,
    IDeploiementService deploiements,
    IPerimetreService perimetres,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements)
{
    public async Task<ResumeWebhookGitlabDto> TraiterAsync(string corps, CancellationToken ct = default)
    {
        var evenement = LecteurEvenementGitlab.Lire(corps);
        if (evenement.Pipeline is { } pipeline)
        {
            // Indépendant de l'auteur du pipeline : le déploiement suit son pipeline, même déclenché par un compte inconnu de la plateforme.
            await unite.ExecuterDansTransactionAsync(async c =>
            {
                if (await deploiements.AppliquerPipelineAsync(pipeline.Id, pipeline.Statut, horloge.Maintenant, c))
                {
                    await unite.CommitAsync(c);
                }
            }, ct);
        }

        if (await service.IdentifierAgentAsync(evenement.Emails, ct) is not { } agentId)
        {
            return new ResumeWebhookGitlabDto(0, 0, 0);
        }

        var perimetre = await perimetres.CalculerAsync(agentId, horloge.Aujourdhui, ct);
        int liens = 0, transitions = 0, temps = 0;
        var aImputer = new List<(ElementGitlab Element, Guid TicketId)>();
        foreach (var element in evenement.Elements)
        {
            var premier = true;
            foreach (var numero in service.NumerosDeTickets(element.Texte))
            {
                ResultatRattachement? resultat = null;
                await unite.ExecuterDansTransactionAsync(async c =>
                {
                    resultat = await service.RattacherAsync(element, evenement.Action, numero, perimetre, c);
                    await unite.CommitAsync(c);
                }, ct);
                if (resultat is null)
                {
                    continue;
                }

                liens += resultat.LienCree ? 1 : 0;
                if (resultat.Transite)
                {
                    transitions++;
                    await evenements.PublierAsync(new StatutElementModifie(TypeCibleCommentaire.Ticket, resultat.TicketId, resultat.ProjetId, agentId), ct);
                }

                if (premier)
                {
                    aImputer.Add((element, resultat.TicketId));
                    premier = false;
                }
            }
        }

        foreach (var (element, ticketId) in aImputer)
        {
            try
            {
                var imputee = false;
                await unite.ExecuterDansTransactionAsync(async c =>
                {
                    imputee = await service.ImputerTempsAsync(element, ticketId, perimetre, c);
                    await unite.CommitAsync(c);
                }, ct);
                temps += imputee ? 1 : 0;
            }
            catch (Exception e) when (e is RegleMetierException or IntrouvableException or AccesRefuseException)
            {
                // Temps refusé par les règles de saisie : le lien et la transition restent acquis.
            }
        }

        return new ResumeWebhookGitlabDto(liens, transitions, temps);
    }
}
