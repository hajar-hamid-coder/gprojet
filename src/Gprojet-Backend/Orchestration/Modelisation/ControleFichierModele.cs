using System.Text.Json;
using FluentValidation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>
/// Contrôle d'un fichier d'import avant toute écriture (P10-T05) : chaque élément passe par le validateur de son DTO de saisie (mêmes règles que l'API),
/// puis structure propre au fichier : éléments nuls, clés logiques en double (code de module, noms techniques), références inconnues (parent, énumération,
/// attribut libellé, attribut d'index, entité de patte) et héritage cyclique. Toutes les erreurs sont rendues, chacune avec son chemin JSON.
/// Les règles qui dépendent de la base (unicités entre éléments, rôles d'une réflexive…) restent aux services, à la création.
/// </summary>
internal sealed class ControleFichierModele
{
    /// <summary>Identifiant fictif des références (résolues seulement à la création) : satisfait les validateurs qui exigent un identifiant.</summary>
    private static readonly Guid Fictif = new("00000000-0000-0000-0000-000000000001");

    /// <summary>Propriétés des DTO de saisie qui portent une référence : nom de la propriété correspondante du fichier.</summary>
    private static readonly Dictionary<string, string> References = new(StringComparer.Ordinal)
    {
        ["EnumerationId"] = "enumeration",
        ["EntiteId"] = "entite",
        ["EntiteParentId"] = "parent",
        ["AttributId"] = "attribut",
        ["AttributLibelleId"] = "attributLibelle",
    };

    private static readonly SaisieModeleDtoValidator ValidateurModele = new();
    private static readonly SaisieModuleDtoValidator ValidateurModule = new();
    private static readonly SaisieEnumerationDtoValidator ValidateurEnumeration = new();
    private static readonly SaisieValeurEnumerationDtoValidator ValidateurValeur = new();
    private static readonly SaisieEntiteDtoValidator ValidateurEntite = new();
    private static readonly SaisieAttributDtoValidator ValidateurAttribut = new();
    private static readonly SaisieIndexDtoValidator ValidateurIndex = new();
    private static readonly SaisieIndexAttributDtoValidator ValidateurLigneIndex = new();
    private static readonly SaisieMethodeDtoValidator ValidateurMethode = new();
    private static readonly SaisieParametreMethodeDtoValidator ValidateurParametre = new();
    private static readonly SaisieAssociationDtoValidator ValidateurAssociation = new();
    private static readonly SaisiePatteDtoValidator ValidateurPatte = new();

    private readonly List<ErreurImportDto> _erreurs = [];
    private readonly HashSet<(string Module, string Nom)> _enumerations = [];
    private readonly Dictionary<(string Module, string Nom), ReferenceElementDto?> _parents = [];

    private ControleFichierModele()
    {
    }

    /// <summary>Erreurs du fichier, dans l'ordre du document (vide si le fichier peut être importé).</summary>
    public static IReadOnlyList<ErreurImportDto> Controler(ModeleEchangeDto fichier)
    {
        var c = new ControleFichierModele();
        c.Valider(ValidateurModele, EchangeModeleMapper.VersSaisie(fichier), "$");
        var modules = c.Elements(fichier.Modules, "$.modules", m => m.Code, "code");
        foreach (var (m, chemin) in modules)
        {
            c.Valider(ValidateurModule, EchangeModeleMapper.VersSaisie(m), chemin);
            foreach (var (e, ce) in c.Elements(m.Enumerations, chemin + ".enumerations", e => e.NomTechnique, "nomTechnique"))
            {
                c._enumerations.Add((m.Code, e.NomTechnique));
                c.Valider(ValidateurEnumeration, EchangeModeleMapper.VersSaisie(e, Fictif), ce);
                foreach (var (v, cv) in c.Elements(e.Valeurs, ce + ".valeurs", v => v.Code, "code"))
                {
                    c.Valider(ValidateurValeur, EchangeModeleMapper.VersSaisie(v), cv);
                }
            }
        }

        var entites = modules.SelectMany(m => c.Elements(m.Element.Entites, m.Chemin + ".entites", e => e.NomTechnique, "nomTechnique")
            .Select(e => (Module: m.Element.Code, e.Element, e.Chemin))).ToList();
        foreach (var (module, e, _) in entites)
        {
            c._parents.TryAdd((module, e.NomTechnique), e.Parent);
        }

        foreach (var (module, e, chemin) in entites)
        {
            c.ControlerEntite(module, e, chemin);
        }

        foreach (var (a, chemin) in c.Elements(fichier.Associations, "$.associations", a => a.NomTechnique, "nomTechnique"))
        {
            c.Valider(ValidateurAssociation, EchangeModeleMapper.VersSaisie(a), chemin);
            c.ControlerAttributs(a.Attributs, chemin);
            foreach (var (p, cp) in c.Elements(a.Pattes, chemin + ".pattes"))
            {
                c.Valider(ValidateurPatte, EchangeModeleMapper.VersSaisie(p, Fictif), cp);
                c.ExigerEntite(p.Entite, cp + ".entite");
            }
        }

        return c._erreurs;
    }

    private void ControlerEntite(string module, EntiteEchangeDto e, string chemin)
    {
        Valider(ValidateurEntite, EchangeModeleMapper.VersSaisie(e, Fictif, e.Parent is null ? null : Fictif), chemin);
        if (e.Parent is { } parent && ExigerEntite(parent, chemin + ".parent") && EstCyclique((module, e.NomTechnique)))
        {
            Erreur(chemin + ".parent", "Cet héritage forme un cycle.");
        }

        var attributs = ControlerAttributs(e.Attributs, chemin);
        if (e.AttributLibelle is { } libelle && !attributs.Contains(libelle))
        {
            Erreur(chemin + ".attributLibelle", $"L'attribut libellé « {libelle} » n'est pas un attribut de l'entité.");
        }

        foreach (var (i, ci) in Elements(e.Index, chemin + ".index", i => i.Nom, "nom"))
        {
            Valider(ValidateurIndex, EchangeModeleMapper.VersSaisie(i), ci);
            foreach (var (l, cl) in Elements(i.Attributs, ci + ".attributs", l => l.Attribut, "attribut"))
            {
                Valider(ValidateurLigneIndex, EchangeModeleMapper.VersSaisie(l, Fictif), cl);
                if (!attributs.Contains(l.Attribut))
                {
                    Erreur(cl + ".attribut", $"L'attribut « {l.Attribut} » n'est pas un attribut de l'entité.");
                }
            }
        }

        foreach (var (m, cm) in Elements(e.Methodes, chemin + ".methodes"))
        {
            Valider(ValidateurMethode, EchangeModeleMapper.VersSaisie(m), cm);
            foreach (var (p, cp) in Elements(m.Parametres, cm + ".parametres", p => p.Nom, "nom"))
            {
                Valider(ValidateurParametre, EchangeModeleMapper.VersSaisie(p), cp);
            }
        }
    }

    /// <summary>Attributs d'un propriétaire ; rend leurs noms techniques.</summary>
    private HashSet<string> ControlerAttributs(IReadOnlyList<AttributEchangeDto> attributs, string chemin)
    {
        var noms = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (a, ca) in Elements(attributs, chemin + ".attributs", a => a.NomTechnique, "nomTechnique"))
        {
            noms.Add(a.NomTechnique);
            Valider(ValidateurAttribut, EchangeModeleMapper.VersSaisie(a, a.Enumeration is null ? null : Fictif), ca);
            if (a.Enumeration is { } r && !_enumerations.Contains((r.Module, r.NomTechnique)))
            {
                Erreur(ca + ".enumeration", $"Énumération inconnue : {r.Module}.{r.NomTechnique}.");
            }
        }

        return noms;
    }

    private bool ExigerEntite(ReferenceElementDto r, string chemin)
    {
        if (_parents.ContainsKey((r.Module, r.NomTechnique)))
        {
            return true;
        }

        Erreur(chemin, $"Entité inconnue : {r.Module}.{r.NomTechnique}.");
        return false;
    }

    /// <summary>Vrai si la chaîne des parents de <paramref name="depart"/> revient à lui (chaque entité d'un cycle est signalée).</summary>
    private bool EstCyclique((string, string) depart)
    {
        var vus = new HashSet<(string, string)>();
        for (var courant = depart; _parents.TryGetValue(courant, out var p) && p is not null && vus.Add(courant);)
        {
            courant = (p.Module, p.NomTechnique);
            if (courant == depart)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Éléments non nuls d'une liste avec leur chemin ; un élément nul ou une clé logique en double (après la première) est une erreur.</summary>
    private List<(T Element, string Chemin)> Elements<T>(IReadOnlyList<T> liste, string chemin, Func<T, string>? cle = null, string? propriete = null)
        where T : class
    {
        var elements = new List<(T, string)>();
        var cles = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < liste.Count; i++)
        {
            var ce = $"{chemin}[{i}]";
            if (liste[i] is not { } x)
            {
                Erreur(ce, "Élément vide.");
                continue;
            }

            if (cle is not null && !cles.Add(cle(x)))
            {
                Erreur($"{ce}.{propriete}", $"« {cle(x)} » figure déjà dans cette liste.");
                continue;
            }

            elements.Add((x, ce));
        }

        return elements;
    }

    private void Valider<T>(IValidator<T> validateur, T saisie, string chemin)
    {
        foreach (var f in validateur.Validate(saisie).Errors)
        {
            var nom = References.GetValueOrDefault(f.PropertyName) ?? JsonNamingPolicy.CamelCase.ConvertName(f.PropertyName);
            Erreur($"{chemin}.{nom}", f.ErrorMessage);
        }
    }

    private void Erreur(string chemin, string message) => _erreurs.Add(new ErreurImportDto(chemin, message));
}
