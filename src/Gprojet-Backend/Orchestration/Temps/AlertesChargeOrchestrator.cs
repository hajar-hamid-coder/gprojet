using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Temps;
using Gprojet.Backend.Services.Temps.Evenements;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>
/// Cas d'usage du job quotidien d'alerte de charge consommée (H-120) : pour chaque projet EN_COURS, une <see cref="AlerteChargeConsommee"/>
/// par projet, phase ou tâche qui atteint le seuil sans l'avoir déjà signalé. La trace (<c>temps.alerte_charge</c>) est supprimée quand
/// l'élément repasse sous le seuil, ce qui réarme l'alerte : une alerte par franchissement, pas une par exécution. Les événements partent
/// après validation de la trace. Tourne hors requête, donc hors périmètre utilisateur ; les destinataires sont ceux du projet lui-même.
/// </summary>
public sealed class AlertesChargeOrchestrator(
    IChargeTempsRepository charges,
    ISyntheseChargeService synthese,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements)
{
    /// <summary>Publie les alertes et renvoie leur nombre.</summary>
    public async Task<int> AlerterAsync(CancellationToken ct = default)
    {
        var alertes = 0;
        foreach (var projet in await charges.ListerProjetsEnCoursAsync(ct))
        {
            if (await synthese.CalculerAsync(projet.Id, horloge.Aujourdhui, ct) is not { } s)
            {
                continue;
            }

            var enAlerte = new[] { (Type: TypeElementCharge.Projet, Ligne: s.Projet) }
                .Concat(s.Phases.Select(l => (Type: TypeElementCharge.Phase, Ligne: l)))
                .Concat(s.Taches.Select(l => (Type: TypeElementCharge.Tache, Ligne: l)))
                .Where(x => x.Ligne.EnAlerte)
                .ToList();
            var emises = await charges.ListerAlertesAsync(projet.Id, ct);
            foreach (var obsolete in emises.Where(a => enAlerte.All(x => x.Ligne.Id != a.ElementId)))
            {
                charges.SupprimerAlerte(obsolete);
            }

            var nouvelles = new List<AlerteChargeConsommee>();
            foreach (var (type, ligne) in enAlerte.Where(x => emises.All(a => a.ElementId != x.Ligne.Id)))
            {
                charges.AjouterAlerte(new AlerteCharge { ProjetId = projet.Id, TypeElement = type, ElementId = ligne.Id });
                nouvelles.Add(new AlerteChargeConsommee(projet.Id, projet.Code, type, ligne.Id, ligne.Libelle, ligne.EstimeJ, ligne.ConsommeJ,
                    ligne.PctConsomme ?? 0m, s.SeuilPct, projet.ChefProjetId, projet.ResponsableEntiteId));
            }

            await unite.CommitAsync(ct);
            foreach (var alerte in nouvelles)
            {
                await evenements.PublierAsync(alerte, ct);
            }

            alertes += nouvelles.Count;
        }

        return alertes;
    }
}
