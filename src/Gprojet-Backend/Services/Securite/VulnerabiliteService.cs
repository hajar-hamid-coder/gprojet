using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Securite;

public sealed class VulnerabiliteService(
    IVulnerabiliteRepository vulnerabilites,
    ITicketRepository tickets,
    ITicketService ticketService,
    ISuiviProjetService suivi) : IVulnerabiliteService
{
    private const string CodeType = "VULNERABILITE";

    public async Task<(int Creees, int Doublons)> ImporterAsync(Projet projet, Tache tache, SourceVulnerabilite source, string rapport, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (source is SourceVulnerabilite.Manuelle or SourceVulnerabilite.Secrets or SourceVulnerabilite.Pentest)
        {
            throw new RequeteInvalideException("Source d'import non prise en charge : SAST, DAST, DEPENDANCES ou CONTENEURS.");
        }

        var constats = RapportGitlabSecurite.Lire(rapport, source);
        var type = await tickets.ObtenirTypeParCodeAsync(CodeType, ct) ?? throw new RegleMetierException("Le type de ticket VULNERABILITE est absent du référentiel.");
        var connues = await vulnerabilites.EmpreintesAsync(projet.Id, ct);
        var creees = 0;
        foreach (var c in constats)
        {
            if (!connues.Add(c.Empreinte))
            {
                continue;
            }

            var criticite = c.Criticite;
            var echeance = DelaiCorrection.Echeance(criticite, jour);
            var ticket = new Ticket
            {
                TypeTicketId = type.Id,
                Titre = c.Titre,
                Description = c.Description,
                Priorite = criticite switch
                {
                    CriticiteVulnerabilite.Critique => Priorite.Critique,
                    CriticiteVulnerabilite.Elevee => Priorite.Haute,
                    CriticiteVulnerabilite.Moyenne => Priorite.Normale,
                    _ => Priorite.Basse,
                },
                Severite = criticite switch
                {
                    CriticiteVulnerabilite.Critique => Severite.Critique,
                    CriticiteVulnerabilite.Elevee => Severite.Majeure,
                    _ => Severite.Mineure,
                },
                DateEcheance = echeance,
            };
            await ticketService.CreerAsync(projet, tache, ticket, null, acteurId, jour, ct);
            vulnerabilites.Ajouter(new Vulnerabilite
            {
                Ticket = ticket,
                ProjetId = projet.Id,
                Source = source,
                CvssVecteur = c.CvssVecteur,
                CvssScore = c.CvssVecteur is null ? null : CalculCvss.Score(c.CvssVecteur),
                Criticite = criticite,
                Cwe = c.Cwe,
                Cve = c.Cve,
                Actif = c.Actif,
                Emplacement = c.Emplacement,
                Outil = c.Outil,
                Empreinte = c.Empreinte,
                DetecteeLe = maintenant,
                EcheanceCorrection = echeance,
            });
            creees++;
        }

        return (creees, constats.Count - creees);
    }
}
