using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;
using Scriban.Syntax;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Moteur de génération Scriban, pur (aucun accès base ni fichier) et déterministe : entrée = modèle chargé en entier, correspondances de types,
/// configuration et templates résolus ; sortie = fichiers {chemin, contenu} triés par chemin, fins de ligne <c>\n</c>, sans horodatage.
/// <list type="bullet">
/// <item>Portées : un template ENTITE est rendu une fois par entité, MODULE une fois par module (ou par énumération du module :
/// <see cref="DefinitionTemplate.ParEnumeration"/>), MODELE une fois ; variables <c>modele</c>, <c>config</c>, <c>module</c>, <c>entite</c> et
/// <c>enumeration</c> (null hors portée), fonctions <c>pascal</c>, <c>camel</c>, <c>snake</c>, <c>kebab</c>, <c>pluriel</c>, <c>chaine_cs</c> (littéral
/// C# échappé) et <c>commentaire</c> (texte sur une ligne, échappé pour un commentaire XML).</item>
/// <item><c>chemin_sortie</c> est lui-même un template, rendu avec le même modèle puis contrôlé (<see cref="ControleCheminSortie"/>) ; deux sorties sur le
/// même chemin (à la casse près) sont une erreur et aucune des deux n'est produite. Une sortie vide (blancs seuls) ne produit pas de fichier :
/// un template choisit ainsi ses éléments (<c>{{ if entite.generer_api }}…{{ end }}</c>).</item>
/// <item>Bac à sable : le modèle n'expose que des objets Scriban figés (aucun type .NET atteignable), aucun chargeur de templates (<c>include</c>
/// impossible, donc aucun accès fichier), fonctions <c>date</c> / <c>timespan</c> retirées (horloge non déterministe), variables inconnues en erreur,
/// limites de durée, d'itérations, de récursion, de taille du template et de la sortie (<see cref="LimitesGeneration"/>). Une erreur de syntaxe ou
/// d'exécution est rapportée avec sa ligne et sa colonne sans interrompre les autres rendus.</item>
/// </list>
/// </summary>
internal static class MoteurGeneration
{
    private static readonly string[] FonctionsRetirees = ["date", "timespan", "include"];

    public static ResultatGeneration Generer(ModeleDomaine modele, CorrespondancesTypes types, ConfigGeneration? config,
        IEnumerable<DefinitionTemplate> templates, LimitesGeneration? limites = null, IReadOnlyList<Ecran>? ecrans = null)
    {
        ArgumentNullException.ThrowIfNull(templates);
        limites ??= LimitesGeneration.Defaut;
        var erreurs = new List<ErreurGeneration>();
        ModeleRendu rendu;
        try
        {
            rendu = ModeleRendu.Construire(modele, types, config, ecrans);
        }
        catch (Exception ex) when (ex is InvalidOperationException or RegleMetierException) // MLD ou MPD (types physiques) invalide
        {
            return new ResultatGeneration([], [new ErreurGeneration("modele", null, ex.Message)]);
        }

        var socle = Socle();
        var fichiers = new List<FichierGenere>();
        foreach (var t in templates.OrderBy(t => t.Nom, StringComparer.Ordinal))
        {
            var chemin = Compiler(t.Nom, "chemin_sortie", t.CheminSortie, limites, erreurs);
            var contenu = Compiler(t.Nom, "contenu", t.Contenu, limites, erreurs);
            if (chemin is null || contenu is null)
            {
                continue;
            }

            foreach (var (element, donnees) in Elements(rendu, t.Portee, t.ParEnumeration))
            {
                if (fichiers.Count >= limites.FichiersMax)
                {
                    erreurs.Add(new ErreurGeneration(t.Nom, element, $"plus de {limites.FichiersMax} fichiers générés : génération interrompue"));
                    return Resultat(fichiers, erreurs);
                }

                var texte = Rendre(contenu, socle, donnees, limites, t.Nom, element, "contenu", erreurs);
                if (string.IsNullOrWhiteSpace(texte))
                {
                    continue;
                }

                var cheminRendu = Rendre(chemin, socle, donnees, limites, t.Nom, element, "chemin_sortie", erreurs)?.Trim();
                if (cheminRendu is null)
                {
                    continue;
                }

                if (ControleCheminSortie.Refus(cheminRendu) is { } motif)
                {
                    erreurs.Add(new ErreurGeneration(t.Nom, element, $"chemin_sortie « {cheminRendu} » refusé : {motif}"));
                    continue;
                }

                fichiers.Add(new FichierGenere(cheminRendu, texte.ReplaceLineEndings("\n").TrimStart('﻿'), t.Nom, t.GenereUneSeuleFois));
            }
        }

        return Resultat(fichiers, erreurs);
    }

    private static ResultatGeneration Resultat(List<FichierGenere> fichiers, List<ErreurGeneration> erreurs)
    {
        var collisions = fichiers.GroupBy(f => f.Chemin, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).ToList();
        foreach (var g in collisions.OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            erreurs.Add(new ErreurGeneration(string.Join(", ", g.Select(f => f.Template).Distinct().Order(StringComparer.Ordinal)), null,
                $"collision : {g.Count()} sorties sur le chemin « {g.Key} »"));
        }

        var exclus = collisions.SelectMany(g => g).ToHashSet();
        return new ResultatGeneration([.. fichiers.Where(f => !exclus.Contains(f)).OrderBy(f => f.Chemin, StringComparer.Ordinal)], erreurs);
    }

    /// <summary>Fonctions natives de Scriban (sans horloge ni include) et fonctions de nommage, figées pour toute la génération.</summary>
    private static ScriptObject Socle()
    {
        var socle = TemplateContext.GetDefaultBuiltinObject();
        foreach (var nom in FonctionsRetirees)
        {
            socle.Remove(nom);
        }

        socle.Import("pascal", new Func<string?, string>(FonctionsNommage.Pascal));
        socle.Import("camel", new Func<string?, string>(FonctionsNommage.Camel));
        socle.Import("snake", new Func<string?, string>(FonctionsNommage.Snake));
        socle.Import("kebab", new Func<string?, string>(FonctionsNommage.Kebab));
        socle.Import("pluriel", new Func<string?, string>(PlurielFrancais.Pluriel));
        socle.Import("chaine_cs", new Func<string?, string>(FonctionsTexte.ChaineCs));
        socle.Import("commentaire", new Func<string?, string>(FonctionsTexte.Commentaire));
        ModeleRendu.Figer(socle);
        return socle;
    }

    private static IEnumerable<(string? Element, ScriptObject Donnees)> Elements(ModeleRendu rendu, PorteeTemplate portee, bool parEnumeration)
    {
        ScriptObject Donnees(ScriptObject? module, ScriptObject? entite, ScriptObject? enumeration = null)
        {
            var d = ModeleRendu.Objet(("modele", rendu.Modele), ("config", rendu.Config), ("module", module), ("entite", entite), ("enumeration", enumeration));
            ModeleRendu.Figer(d);
            return d;
        }

        return portee switch
        {
            PorteeTemplate.Modele => [(null, Donnees(null, null))],
            PorteeTemplate.Module when parEnumeration => rendu.Modules.SelectMany(m => ((ScriptArray)m.Module["enumerations"]!).Cast<ScriptObject>()
                .Select(e => ((string?)$"enumeration:{m.Module["code"]}.{e["nom_technique"]}", Donnees(m.Module, null, e)))),
            PorteeTemplate.Module => rendu.Modules.Select(m => ((string?)m.Element, Donnees(m.Module, null))),
            _ => rendu.Modules.SelectMany(m => m.Entites.Select(e => ((string?)e.Element, Donnees(m.Module, e.Entite)))),
        };
    }

    private static Template? Compiler(string nom, string partie, string source, LimitesGeneration limites, List<ErreurGeneration> erreurs)
    {
        if (source.Length > limites.TailleMaxTemplate)
        {
            erreurs.Add(new ErreurGeneration(nom, null, $"{partie} : template de plus de {limites.TailleMaxTemplate} caractères"));
            return null;
        }

        var template = Template.Parse(source.ReplaceLineEndings("\n"), nom);
        if (!template.HasErrors)
        {
            return template;
        }

        foreach (var m in template.Messages.Where(m => m.Type == ParserMessageType.Error))
        {
            erreurs.Add(new ErreurGeneration(nom, null, $"{partie} : {m.Message}", m.Span.Start.Line + 1, m.Span.Start.Column + 1));
        }

        return null;
    }

    private static string? Rendre(Template template, ScriptObject socle, ScriptObject donnees, LimitesGeneration limites,
        string nom, string? element, string partie, List<ErreurGeneration> erreurs)
    {
        using var delai = new CancellationTokenSource(limites.DureeMaxRendu);
        var contexte = new TemplateContext(socle)
        {
            StrictVariables = true,
            LoopLimit = limites.IterationsMax,
            RecursiveLimit = limites.RecursionMax,
            LimitToString = limites.TailleMaxSortie,
            OutputLimit = limites.TailleMaxSortie,
            OnOutputLimit = ScriptLimitBehavior.Throw,
            OnStringLimit = ScriptLimitBehavior.Throw,
            RegexTimeOut = TimeSpan.FromSeconds(1),
            NewLine = "\n",
            TemplateLoader = null,
            CancellationToken = delai.Token,
        };
        contexte.PushGlobal(donnees);
        contexte.PushGlobal(new ScriptObject()); // variables propres au rendu (le modèle et le socle sont figés)
        try
        {
            return template.Render(contexte);
        }
        catch (ScriptAbortException)
        {
            erreurs.Add(new ErreurGeneration(nom, element, $"{partie} : rendu interrompu après {limites.DureeMaxRendu.TotalSeconds:0.###} s"));
        }
        catch (ScriptRuntimeException ex)
        {
            erreurs.Add(new ErreurGeneration(nom, element, $"{partie} : {ex.OriginalMessage}", ex.Span.Start.Line + 1, ex.Span.Start.Column + 1));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException or OverflowException
                                       or IndexOutOfRangeException or NullReferenceException or InvalidCastException
                                       or System.Text.RegularExpressions.RegexMatchTimeoutException)
        {
            erreurs.Add(new ErreurGeneration(nom, element, $"{partie} : {ex.Message}"));
        }

        return null;
    }
}
