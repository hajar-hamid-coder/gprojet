using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>
/// Détection des trous de la matrice de traçabilité (fonction pure). Règles :
/// <list type="bullet">
/// <item>seules les exigences courantes au statut « À valider » ou « Validée » sont prises en compte (brouillon, rejetée, obsolète : jamais) ;</item>
/// <item>exigence fonctionnelle sans écran, sans entité du modèle ; toute exigence prise en compte sans ticket ;</item>
/// <item>exigence sans test : jamais émis tant que les cas de test ne sont pas modélisés (<see cref="TestsModelises"/>) ;</item>
/// <item>écran du projet qu'aucune exigence prise en compte ne lie ; entité principale d'un écran qu'aucune exigence prise en compte ne lie.</item>
/// </list>
/// Ordre déterministe : par type de trou, puis numéro (exigences, écrans) ou nom technique (entités), puis identifiant.
/// </summary>
public static class DetecteurTrousTracabilite
{
    /// <summary>Faux tant que la recette (cas de test) n'existe pas : la colonne « test » reste « non disponible ».</summary>
    public static readonly bool TestsModelises;

    public static bool EstPriseEnCompte(ExigenceTracee exigence) => exigence.Statut is StatutExigence.AValider or StatutExigence.Validee;

    /// <summary>Vrai si la colonne <paramref name="type"/> doit être couverte pour <paramref name="exigence"/> (écran et entité : exigences fonctionnelles seulement).</summary>
    public static bool EstExige(ExigenceTracee exigence, TypeLienTracabilite type) => EstPriseEnCompte(exigence) && type switch
    {
        TypeLienTracabilite.Ecran or TypeLienTracabilite.Entite => exigence.Type == TypeExigence.Fonctionnelle,
        TypeLienTracabilite.Ticket => true,
        _ => false,
    };

    public static IReadOnlyList<TrouTracabilite> Detecter(DonneesTracabilite donnees)
    {
        ArgumentNullException.ThrowIfNull(donnees);
        var retenues = donnees.Exigences.Where(EstPriseEnCompte).OrderBy(e => e.Numero).ThenBy(e => e.Id).ToList();
        var ids = retenues.Select(e => e.Id).ToHashSet();
        var liens = donnees.Liens.Where(l => ids.Contains(l.ExigenceId)).ToList();
        var parExigence = liens.ToLookup(l => l.ExigenceId);
        var trous = new List<TrouTracabilite>();

        foreach (var e in retenues)
        {
            var types = parExigence[e.Id].Select(l => l.Type).ToHashSet();
            foreach (var (type, trou) in new[]
            {
                (TypeLienTracabilite.Ecran, TypeTrouTracabilite.ExigenceSansEcran),
                (TypeLienTracabilite.Entite, TypeTrouTracabilite.ExigenceSansEntite),
                (TypeLienTracabilite.Ticket, TypeTrouTracabilite.ExigenceSansTicket),
            })
            {
                if (EstExige(e, type) && !types.Contains(type))
                {
                    trous.Add(new TrouTracabilite(trou, e.Id, e.Code, e.Titre));
                }
            }
        }

        var cibles = liens.Where(l => l.CibleId is not null).Select(l => (l.Type, l.CibleId!.Value)).ToHashSet();
        foreach (var ecran in donnees.Ecrans.OrderBy(x => x.Numero).ThenBy(x => x.Id))
        {
            if (!cibles.Contains((TypeLienTracabilite.Ecran, ecran.Id)))
            {
                trous.Add(new TrouTracabilite(TypeTrouTracabilite.EcranSansExigence, ecran.Id, ecran.Code, ecran.Nom));
            }
        }

        var entites = donnees.Ecrans.Where(x => x.EntiteId is not null)
            .DistinctBy(x => x.EntiteId)
            .OrderBy(x => x.EntiteNomTechnique, StringComparer.Ordinal).ThenBy(x => x.EntiteId);
        foreach (var ecran in entites)
        {
            if (!cibles.Contains((TypeLienTracabilite.Entite, ecran.EntiteId!.Value)))
            {
                trous.Add(new TrouTracabilite(TypeTrouTracabilite.EntiteSansExigence, ecran.EntiteId.Value, ecran.EntiteNomTechnique ?? "", ecran.EntiteNom ?? ""));
            }
        }

        // Tri stable : l'ordre par numéro ou nom posé ci-dessus est conservé à type égal.
        return [.. trous.OrderBy(t => t.Type)];
    }
}
