using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Conception;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Conception;

public sealed class EcranService(IEcranRepository ecrans, ISuiviProjetService suivi) : IEcranService
{
    public async Task<Ecran> CreerAsync(Projet projet, Ecran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ecrans.VerrouillerAsync(projet.Id, ct);
        await ExigerEntiteAsync(projet.Id, saisie.EntiteId, ct);
        var ecran = new Ecran { ProjetId = projet.Id, Numero = await ecrans.ProchainNumeroAsync(projet.Id, ct) };
        Appliquer(ecran, saisie);
        ecrans.Ajouter(ecran);
        return ecran;
    }

    public async Task<Ecran> ModifierAsync(Projet projet, Guid ecranId, Ecran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: false, ct);
        await ExigerEntiteAsync(projet.Id, saisie.EntiteId, ct);
        Appliquer(ecran, saisie);
        return ecran;
    }

    public async Task SupprimerAsync(Projet projet, Guid ecranId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        foreach (var champ in ecran.Champs.ToList())
        {
            ecrans.Supprimer(champ);
        }

        foreach (var action in ecran.Actions.ToList())
        {
            ecrans.Supprimer(action);
        }

        await ecrans.DetacherCibleAsync(ecran.Id, ct); // les parcours qui menaient à cet écran perdent leur cible
        ecrans.Supprimer(ecran);
    }

    public async Task<Ecran> AjouterChampAsync(Projet projet, Guid ecranId, SaisieChamp saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        var attribut = await ResoudreAttributAsync(projet.Id, saisie.AttributId, ct);
        ExigerNomLibre(ecran, saisie.NomTechnique, null);
        if (ecran.Champs.Count >= 200)
        {
            throw new RegleMetierException("Nombre maximal de champs par écran atteint.");
        }

        ecrans.AjouterChamp(NouveauChamp(ecran, saisie, attribut, (short)(ecran.Champs.Count + 1)));
        return ecran;
    }

    public async Task<Ecran> ModifierChampAsync(Projet projet, Guid ecranId, Guid champId, SaisieChamp saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        var champ = ecran.Champs.FirstOrDefault(c => c.Id == champId) ?? throw new IntrouvableException("Champ introuvable.");
        var attribut = await ResoudreAttributAsync(projet.Id, saisie.AttributId, ct);
        ExigerNomLibre(ecran, saisie.NomTechnique, champ.Id);
        ContraintesChamp.ExigerNonRelache(attribut, saisie.EstObligatoire);
        champ.Libelle = saisie.Libelle.Trim();
        champ.NomTechnique = saisie.NomTechnique.Trim();
        champ.AttributId = attribut?.Id;
        champ.Attribut = attribut;
        champ.TypeChamp = saisie.TypeChamp ?? ContraintesChamp.ComposantParDefaut(attribut);
        champ.EstObligatoire = ContraintesChamp.ObligatoireAEnregistrer(attribut, saisie.EstObligatoire);
        champ.RegleValidation = Nettoye(saisie.RegleValidation);
        champ.Source = Nettoye(saisie.Source);
        return ecran;
    }

    public async Task<Ecran> SupprimerChampAsync(Projet projet, Guid ecranId, Guid champId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        var champ = ecran.Champs.FirstOrDefault(c => c.Id == champId) ?? throw new IntrouvableException("Champ introuvable.");
        ecrans.Supprimer(champ);
        ecran.Champs.Remove(champ);
        Renumeroter([.. ecran.Champs.OrderBy(c => c.Ordre)]);
        return ecran;
    }

    public async Task<Ecran> ReordonnerChampsAsync(Projet projet, Guid ecranId, IReadOnlyList<Guid> champIds, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        if (champIds.Count != ecran.Champs.Count || champIds.Distinct().Count() != champIds.Count || ecran.Champs.Any(c => !champIds.Contains(c.Id)))
        {
            throw new RegleMetierException("L'ordre doit citer chaque champ de l'écran exactement une fois.");
        }

        var parId = ecran.Champs.ToDictionary(c => c.Id);
        Renumeroter([.. champIds.Select(id => parId[id])]);
        return ecran;
    }

    public async Task<Ecran> CreerChampsDepuisEntiteAsync(Projet projet, Guid ecranId, Guid entiteId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        var entite = await ecrans.ObtenirEntiteAsync(projet.Id, entiteId, ct) ?? throw new RegleMetierException("Entité introuvable dans le modèle du projet.");
        var deja = ecran.Champs.Where(c => c.AttributId is not null).Select(c => c.AttributId!.Value).ToHashSet();
        var ordre = (short)ecran.Champs.Count;
        // Ordre du modèle : celui du générateur (ordre, nom technique, id).
        foreach (var a in entite.Attributs.Where(a => !a.EstIdentifiant && !deja.Contains(a.Id))
                     .OrderBy(a => a.Ordre).ThenBy(a => a.NomTechnique, StringComparer.Ordinal).ThenBy(a => a.Id))
        {
            ExigerNomLibre(ecran, a.NomTechnique, null);
            var saisie = new SaisieChamp(a.LibelleUi ?? a.Nom, a.NomTechnique, a.Id, null, null, null, null);
            ecrans.AjouterChamp(NouveauChamp(ecran, saisie, a, ++ordre));
        }

        return ecran;
    }

    public async Task<Ecran> AjouterActionAsync(Projet projet, Guid ecranId, ActionEcran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        await ExigerCibleAsync(projet.Id, saisie.EcranCibleId, ct);
        var action = new ActionEcran { EcranId = ecran.Id, Ordre = (short)(ecran.Actions.Count + 1) };
        AppliquerAction(action, saisie);
        ecrans.AjouterAction(action);
        return ecran;
    }

    public async Task<Ecran> ModifierActionAsync(Projet projet, Guid ecranId, Guid actionId, ActionEcran saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: false, ct);
        var action = ecran.Actions.FirstOrDefault(a => a.Id == actionId) ?? throw new IntrouvableException("Action introuvable.");
        await ExigerCibleAsync(projet.Id, saisie.EcranCibleId, ct);
        AppliquerAction(action, saisie);
        return ecran;
    }

    public async Task<Ecran> SupprimerActionAsync(Projet projet, Guid ecranId, Guid actionId, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var ecran = await ChargerAsync(projet, ecranId, verrou: true, ct);
        var action = ecran.Actions.FirstOrDefault(a => a.Id == actionId) ?? throw new IntrouvableException("Action introuvable.");
        ecrans.Supprimer(action);
        ecran.Actions.Remove(action);
        short ordre = 0;
        foreach (var a in ecran.Actions.OrderBy(a => a.Ordre))
        {
            a.Ordre = ++ordre;
        }

        return ecran;
    }

    private async Task<Ecran> ChargerAsync(Projet projet, Guid ecranId, bool verrou, CancellationToken ct)
    {
        if (verrou)
        {
            await ecrans.VerrouillerEcranAsync(ecranId, ct); // avant la lecture : deux modifications simultanées se sérialisent
        }

        return await ecrans.ObtenirFicheAsync(projet.Id, ecranId, ct) ?? throw new IntrouvableException("Écran introuvable.");
    }

    private async Task ExigerEntiteAsync(Guid projetId, Guid? entiteId, CancellationToken ct)
    {
        if (entiteId is { } id && await ecrans.ObtenirEntiteAsync(projetId, id, ct) is null)
        {
            throw new RegleMetierException("Entité introuvable dans le modèle du projet.");
        }
    }

    private async Task ExigerCibleAsync(Guid projetId, Guid? cibleId, CancellationToken ct)
    {
        if (cibleId is { } id && !await ecrans.ExisteAsync(projetId, id, ct))
        {
            throw new RegleMetierException("L'écran cible n'existe pas dans ce projet.");
        }
    }

    /// <summary>Attribut du modèle DU MÊME projet ; un autre projet ou un attribut inconnu : 422 (jamais d'indication sur l'existence ailleurs).</summary>
    private async Task<Attribut?> ResoudreAttributAsync(Guid projetId, Guid? attributId, CancellationToken ct) =>
        attributId is { } id
            ? await ecrans.ObtenirAttributAsync(projetId, id, ct) ?? throw new RegleMetierException("Attribut introuvable dans le modèle du projet.")
            : null;

    private static void ExigerNomLibre(Ecran ecran, string nomTechnique, Guid? sauf)
    {
        if (ecran.Champs.Any(c => c.Id != sauf && string.Equals(c.NomTechnique, nomTechnique.Trim(), StringComparison.Ordinal)))
        {
            throw new ConflitException($"Un champ « {nomTechnique.Trim()} » existe déjà sur cet écran.");
        }
    }

    private static ChampEcran NouveauChamp(Ecran ecran, SaisieChamp saisie, Attribut? attribut, short ordre)
    {
        ContraintesChamp.ExigerNonRelache(attribut, saisie.EstObligatoire);
        return new ChampEcran
        {
            EcranId = ecran.Id,
            Ordre = ordre,
            Libelle = saisie.Libelle.Trim(),
            NomTechnique = saisie.NomTechnique.Trim(),
            AttributId = attribut?.Id,
            Attribut = attribut,
            TypeChamp = saisie.TypeChamp ?? ContraintesChamp.ComposantParDefaut(attribut),
            EstObligatoire = ContraintesChamp.ObligatoireAEnregistrer(attribut, saisie.EstObligatoire),
            RegleValidation = Nettoye(saisie.RegleValidation),
            Source = Nettoye(saisie.Source),
        };
    }

    private static void Renumeroter(List<ChampEcran> ordonnes)
    {
        short ordre = 0;
        foreach (var c in ordonnes)
        {
            c.Ordre = ++ordre;
        }
    }

    private static void Appliquer(Ecran ecran, Ecran saisie)
    {
        ecran.Nom = saisie.Nom.Trim();
        ecran.ModuleFonctionnel = Nettoye(saisie.ModuleFonctionnel);
        ecran.Description = Nettoye(saisie.Description);
        ecran.ProfilsAutorises = Nettoye(saisie.ProfilsAutorises);
        ecran.TypeEcran = saisie.TypeEcran;
        ecran.Statut = saisie.Statut;
        ecran.EntiteId = saisie.EntiteId;
    }

    private static void AppliquerAction(ActionEcran action, ActionEcran saisie)
    {
        action.Libelle = saisie.Libelle.Trim();
        action.TypeAction = saisie.TypeAction;
        action.EndpointApi = Nettoye(saisie.EndpointApi);
        action.Message = Nettoye(saisie.Message);
        action.EcranCibleId = saisie.EcranCibleId;
    }

    private static string? Nettoye(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
