using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Commun;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class ModeleValidationService(IModeleRepository modeles, ICommentaireRepository commentaires, ISuiviProjetService suivi) : IModeleValidationService
{
    private static readonly (StatutModeleDomaine De, StatutModeleDomaine Vers)[] Autorisees =
    [
        (StatutModeleDomaine.Brouillon, StatutModeleDomaine.EnValidation),
        (StatutModeleDomaine.EnValidation, StatutModeleDomaine.Valide),
        (StatutModeleDomaine.EnValidation, StatutModeleDomaine.Brouillon),
        (StatutModeleDomaine.Valide, StatutModeleDomaine.Fige),
        (StatutModeleDomaine.Valide, StatutModeleDomaine.Brouillon),
    ];

    public async Task<IReadOnlyList<Guid>> TransitionnerAsync(ContexteEcriture c, StatutModeleDomaine cible, string? motif, CancellationToken ct = default)
    {
        var modele = c.ModeleRequis;
        if (modele.Statut == StatutModeleDomaine.Fige)
        {
            throw new RegleMetierException("Un modèle figé est définitif : plus aucune transition n'est possible.");
        }

        if (!Autorisees.Contains((modele.Statut, cible)))
        {
            throw new RegleMetierException("Cette transition de statut n'existe pas dans le circuit de validation.");
        }

        var valideurs = await ValideursAsync(c.Projet, c.Jour, ct);
        if (cible == StatutModeleDomaine.EnValidation)
        {
            await suivi.ExigerEcritureVueAsync(c, ct);
        }
        else if (!await PeutDeciderAsync(c.Projet, c.ActeurId, c.Jour, valideurs, ct))
        {
            throw c.Projet.Statut is StatutProjet.Cloture or StatutProjet.Archive
                ? new RegleMetierException("Un projet clôturé ou archivé est en lecture seule.")
                : new AccesRefuseException("Seuls le chef de projet et les architectes du projet décident de la validation d'un modèle.");
        }

        if (cible == StatutModeleDomaine.Brouillon && string.IsNullOrWhiteSpace(motif))
        {
            throw new RequeteInvalideException("Le retour en brouillon doit être motivé.");
        }

        if (cible is StatutModeleDomaine.EnValidation or StatutModeleDomaine.Valide)
        {
            var complet = await modeles.ChargerModeleCompletAsync(c.Projet.Id, modele.Id, ct) ?? throw new IntrouvableException("Modèle introuvable.");
            var erreurs = ControleCoherence.Controler(complet).Count(d => d.Gravite == GraviteDefaut.Erreur);
            if (erreurs > 0)
            {
                throw new RegleMetierException($"Le contrôle de cohérence relève {erreurs} erreur(s) : corrigez-les avant de soumettre ou de valider le modèle.");
            }
        }

        // Le changement de statut (qui, quand, ancienne et nouvelle valeur) est tracé par l'audit ; le motif l'est en commentaire du projet.
        modele.Statut = cible;
        if (cible == StatutModeleDomaine.Brouillon)
        {
            commentaires.Ajouter(new Commentaire
            {
                TypeCible = TypeCibleCommentaire.Projet,
                CibleId = c.Projet.Id,
                AuteurId = c.ActeurId,
                Contenu = $"Modèle « {modele.Nom} » (version {modele.Version}) renvoyé en brouillon. Motif : {motif!.Trim()}",
            });
        }

        return valideurs;
    }

    public async Task<EtatValidationModele> EtatAsync(Projet projet, Guid acteurId, DateOnly jour, CancellationToken ct = default) =>
        new(await suivi.PeutEcrireAsync(projet, acteurId, jour, ct),
            await PeutDeciderAsync(projet, acteurId, jour, await ValideursAsync(projet, jour, ct), ct));

    /// <summary>Chef de projet et architectes membres du projet ; sans aucun des deux, le droit d'écriture décide (pas d'impasse).</summary>
    private async Task<IReadOnlyList<Guid>> ValideursAsync(Projet projet, DateOnly jour, CancellationToken ct)
    {
        var ids = (await modeles.ArchitectesActifsAsync(projet.Id, jour, ct)).ToList();
        if (projet.ChefProjetId is { } chef)
        {
            ids.Add(chef);
        }

        return [.. ids.Distinct()];
    }

    private async Task<bool> PeutDeciderAsync(Projet projet, Guid acteurId, DateOnly jour, IReadOnlyList<Guid> valideurs, CancellationToken ct) =>
        valideurs.Count > 0 ? valideurs.Contains(acteurId) : await suivi.PeutEcrireAsync(projet, acteurId, jour, ct);
}
