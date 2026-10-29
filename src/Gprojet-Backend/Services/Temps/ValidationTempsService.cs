using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services.Temps;

public sealed class ValidationTempsService(
    IFeuilleTempsRepository feuilles,
    IEntiteOrganisationnelleRepository entites,
    IDroitsService droits) : IValidationTempsService
{
    public async Task SoumettreAsync(FeuilleTemps? feuille, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        if (feuille is null || !await feuilles.ASaisieAsync(feuille.Id, ct))
        {
            throw new RegleMetierException("Une feuille de temps vide ne peut pas être soumise.");
        }

        if (feuille.Statut is not (StatutFeuilleTemps.Brouillon or StatutFeuilleTemps.Rejetee))
        {
            throw new RegleMetierException("Seule une feuille en brouillon ou rejetée peut être soumise.");
        }

        // Premier chef au-dessus de l'agent, en partant de son entité de la semaine (un chef ne valide pas sa propre feuille).
        var entite = await EntiteDeLaSemaineAsync(feuille, ct)
                     ?? throw new RegleMetierException("L'agent n'a aucun rattachement pendant cette semaine.");
        while (entite.ResponsableId is null || entite.ResponsableId == feuille.AgentId)
        {
            entite = (entite.ParentId is { } parent ? await entites.GetByIdAsync(parent, ct) : null)
                     ?? throw new RegleMetierException("Aucun chef ne peut valider cette feuille de temps.");
        }

        feuille.Statut = StatutFeuilleTemps.Soumise;
        feuille.DateSoumission = maintenant;
        feuille.ValideurId = entite.ResponsableId;
        feuille.DateValidation = null;
    }

    public async Task ExigerValideurAsync(FeuilleTemps feuille, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        if (feuille.AgentId == acteurId)
        {
            throw new AccesRefuseException("Un agent ne valide pas sa propre feuille de temps.");
        }

        if (await EntiteDeLaSemaineAsync(feuille, ct) is not { } entite || !await droits.PeutAsync(acteurId, DroitDelegable.Valider, entite.Chemin, jour, ct))
        {
            throw new IntrouvableException("Feuille de temps introuvable.");
        }
    }

    public async Task DeciderAsync(FeuilleTemps feuille, bool valider, string? motif, Guid acteurId, DateTimeOffset maintenant, DateOnly jour, CancellationToken ct = default)
    {
        await ExigerValideurAsync(feuille, acteurId, jour, ct);
        if (feuille.Statut != StatutFeuilleTemps.Soumise)
        {
            throw new ConflitException("Cette feuille de temps n'est pas en attente de validation.");
        }

        if (!valider && string.IsNullOrWhiteSpace(motif))
        {
            throw new RequeteInvalideException("Un rejet doit être motivé.");
        }

        // valideur_id reste le valideur attendu (figé à la soumission) ; l'acteur réel est tracé par modifie_par et l'historique.
        feuille.Statut = valider ? StatutFeuilleTemps.Validee : StatutFeuilleTemps.Rejetee;
        feuille.MotifRejet = valider ? null : motif!.Trim();
        feuille.DateValidation = maintenant;
    }

    public async Task<IReadOnlyList<string>> CheminsDeValidationAsync(Guid acteurId, DateOnly jour, CancellationToken ct = default) =>
        [.. (await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Valider, jour, ct)).Select(e => e.Chemin)];

    public async Task<IReadOnlyList<string>> CheminsDePilotageAsync(Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        var chemins = (await droits.EntitesAutoriseesAsync(acteurId, DroitDelegable.Valider, jour, ct))
            .Where(e => e.Niveau is NiveauEntite.Division or NiveauEntite.Direction).Select(e => e.Chemin).ToList();
        return chemins.Count > 0
            ? chemins
            : throw new AccesRefuseException("Seuls les chefs de division et directeurs (ou leurs délégataires habilités à valider) verrouillent et consolident les temps.");
    }

    public void Verrouiller(FeuilleTemps feuille)
    {
        if (feuille.Statut != StatutFeuilleTemps.Validee)
        {
            throw new RegleMetierException("Seule une feuille validée peut être verrouillée.");
        }

        feuille.Statut = StatutFeuilleTemps.Verrouillee;
    }

    private Task<EntiteOrganisationnelle?> EntiteDeLaSemaineAsync(FeuilleTemps feuille, CancellationToken ct) =>
        feuilles.ObtenirEntiteDeRattachementAsync(feuille.AgentId, feuille.SemaineDebut, ct);
}
