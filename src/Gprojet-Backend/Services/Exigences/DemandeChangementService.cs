using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Exigences;

public sealed class DemandeChangementService(IDemandeChangementRepository demandes, IExigenceRepository exigences, ISuiviProjetService suivi) : IDemandeChangementService
{
    public async Task AjouterAsync(Projet projet, DemandeChangement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (saisie.ExigenceId is { } id && await exigences.ObtenirAsync(projet.Id, id, ct) is null)
        {
            throw new RegleMetierException("L'exigence ciblée doit appartenir au même projet.");
        }

        saisie.ProjetId = projet.Id;
        saisie.DemandeurId = acteurId;
        saisie.Statut = StatutDemandeChangement.Soumise;
        saisie.Numero = await demandes.ProchainNumeroAsync(projet.Id, ct);
        demandes.Ajouter(saisie);
    }

    public async Task AnalyserAsync(Projet projet, DemandeChangement demande, string analyse, decimal impactJh, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (demande.Statut is not (StatutDemandeChangement.Soumise or StatutDemandeChangement.EnAnalyse))
        {
            throw new ConflitException("Cette demande a déjà été traitée.");
        }

        demande.AnalyseImpact = analyse;
        demande.ImpactChargeJh = impactJh;
        demande.Statut = StatutDemandeChangement.EnAnalyse;
    }

    public async Task<Exigence?> AccepterAsync(Projet projet, DemandeChangement demande, string? motif, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        ExigerDecideur(demande, perimetre);
        if (demande.Statut != StatutDemandeChangement.EnAnalyse)
        {
            throw new RegleMetierException("L'analyse d'impact doit être enregistrée avant la décision.");
        }

        Exigence? nouvelle = null;
        if (demande.ExigenceId is { } id)
        {
            await exigences.VerrouillerAsync(projet.Id, ct);
            var cible = await exigences.ObtenirAsync(projet.Id, id, ct) ?? throw new RegleMetierException("L'exigence ciblée n'existe plus.");
            // La demande peut viser une version déjà remplacée par une autre demande : on fait évoluer la version courante du même numéro.
            var courante = cible.EstCourante ? cible : await exigences.ObtenirCouranteAsync(projet.Id, cible.Numero, ct) ?? throw new RegleMetierException("L'exigence ciblée n'existe plus.");
            if (courante.Statut == StatutExigence.Obsolete)
            {
                throw new RegleMetierException("L'exigence ciblée est obsolète.");
            }

            await exigences.ArchiverAsync(courante, perimetre.AgentId, maintenant, ct);
            nouvelle = new Exigence
            {
                ProjetId = projet.Id,
                Numero = courante.Numero,
                TypeExigence = courante.TypeExigence,
                Titre = demande.TitrePropose ?? courante.Titre,
                Description = demande.DescriptionProposee ?? courante.Description,
                Priorite = courante.Priorite,
                Source = courante.Source,
                Statut = StatutExigence.Validee,
                ValideParId = perimetre.AgentId,
                ValideLe = maintenant,
                Version = courante.Version + 1,
                VersionPrecedenteId = courante.Id,
                EstCourante = true,
            };
            exigences.Ajouter(nouvelle);
            await exigences.ReaffecterAsync(courante.Id, nouvelle, ct);
        }

        demande.Statut = StatutDemandeChangement.Acceptee;
        demande.DecideurId = perimetre.AgentId;
        demande.DecideLe = maintenant;
        demande.MotifDecision = string.IsNullOrWhiteSpace(motif) ? null : motif.Trim();
        return nouvelle;
    }

    public void Rejeter(DemandeChangement demande, string? motif, Perimetre perimetre, DateTimeOffset maintenant)
    {
        ExigerDecideur(demande, perimetre);
        if (string.IsNullOrWhiteSpace(motif))
        {
            throw new RequeteInvalideException("Le motif du rejet est obligatoire.");
        }

        demande.Statut = StatutDemandeChangement.Rejetee;
        demande.DecideurId = perimetre.AgentId;
        demande.DecideLe = maintenant;
        demande.MotifDecision = motif.Trim();
    }

    // Séparation des tâches : chef (service, division, direction) dont le périmètre contient le projet (garanti par le verrou), jamais le demandeur.
    private static void ExigerDecideur(DemandeChangement demande, Perimetre perimetre)
    {
        if (perimetre.Role == RoleHierarchique.Agent)
        {
            throw new AccesRefuseException("La décision sur une demande de changement est réservée aux chefs (service, division, direction).");
        }

        if (demande.DemandeurId == perimetre.AgentId)
        {
            throw new AccesRefuseException("Vous ne pouvez pas décider de votre propre demande de changement.");
        }

        if (demande.Statut is StatutDemandeChangement.Acceptee or StatutDemandeChangement.Rejetee or StatutDemandeChangement.Realisee)
        {
            throw new ConflitException("Cette demande a déjà été traitée.");
        }
    }
}
