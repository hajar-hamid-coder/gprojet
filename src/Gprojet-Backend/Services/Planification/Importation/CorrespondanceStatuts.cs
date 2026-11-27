using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Statut source → statut du workflow : saisie explicite (code ou catégorie), puis même code ou libellé, puis catégorie déduite du mot, sinon statut initial.</summary>
public static class CorrespondanceStatuts
{
    private static readonly string[] MotsTermine = ["done", "closed", "resolu", "resolved", "termin", "clos", "ferm", "fini", "complete", "livr", "rejet", "wont", "annul", "cancel"];
    private static readonly string[] MotsEnCours = ["progress", "cours", "review", "revue", "test", "doing", "develop", "valid"];

    /// <summary>Un code de statut de l'un des workflows ou une catégorie (A_FAIRE, EN_COURS, TERMINE) : sinon null.</summary>
    public static bool CibleConnue(string cible, params IReadOnlyList<StatutWorkflow>[] workflows) =>
        Categorie(cible) is not null || workflows.Any(w => w.Any(s => Egal(s.Code, cible)));

    public static (StatutWorkflow Statut, string Origine) Resoudre(string? source, IReadOnlyList<StatutWorkflow> statuts, IReadOnlyDictionary<string, string>? explicite)
    {
        var initial = statuts.First(s => s.EstInitial);
        var cle = Normaliser(source);
        if (cle.Length == 0)
        {
            return (initial, "DEFAUT");
        }

        if (explicite?.FirstOrDefault(kv => Normaliser(kv.Key) == cle).Value is { } cible)
        {
            if (statuts.FirstOrDefault(s => Egal(s.Code, cible)) is { } parCode)
            {
                return (parCode, "EXPLICITE");
            }

            if (Categorie(cible) is { } c)
            {
                return (Choisir(statuts, c), "EXPLICITE");
            }
        }

        if (statuts.FirstOrDefault(s => Normaliser(s.Code) == cle || Normaliser(s.Libelle) == cle) is { } parNom)
        {
            return (parNom, "NOM");
        }

        if (MotsTermine.Any(cle.Contains))
        {
            return (Choisir(statuts, CategorieStatut.Termine), "CATEGORIE");
        }

        return MotsEnCours.Any(cle.Contains) ? (Choisir(statuts, CategorieStatut.EnCours), "CATEGORIE") : (initial, "DEFAUT");
    }

    /// <summary>Minuscules, sans accents ni ponctuation : « À faire », « A_FAIRE » et « a faire » se valent.</summary>
    public static string Normaliser(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return string.Empty;
        }

        var d = texte.Normalize(System.Text.NormalizationForm.FormD);
        return string.Concat(d.Where(c => char.IsLetterOrDigit(c) && System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)).ToLowerInvariant();
    }

    private static bool Egal(string a, string b) => Normaliser(a) == Normaliser(b);

    private static CategorieStatut? Categorie(string cible) => Normaliser(cible) switch
    {
        "afaire" => CategorieStatut.AFaire,
        "encours" => CategorieStatut.EnCours,
        "termine" => CategorieStatut.Termine,
        _ => null,
    };

    private static StatutWorkflow Choisir(IReadOnlyList<StatutWorkflow> statuts, CategorieStatut categorie) =>
        categorie == CategorieStatut.AFaire
            ? statuts.First(s => s.EstInitial)
            : statuts.Where(s => s.Categorie == categorie).OrderBy(s => s.Ordre).FirstOrDefault() ?? statuts.First(s => s.EstInitial);
}
