using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Tests.Unitaires.Entites;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Ajustements déclaratifs du modèle de la plateforme après rétro-ingénierie de database/01-schema.sql (P10-T06), seule source avec le schéma
/// de database/modele-plateforme.json. Chaque ajustement vise un élément nommé et échoue s'il ne le trouve pas (le schéma a changé : revoir la liste).
/// Ce que la rétro-ingénierie restitue déjà fidèlement n'est pas ajusté : rôles des pattes (noms des colonnes de FK, réflexives), règles ON DELETE,
/// options audit / suppression logique (colonnes présentes) et concurrence (xmin, option par défaut sauf l'historique), types et longueurs, défauts, énumérations.
/// </summary>
internal static class AjustementsModelePlateforme
{
    /// <summary>
    /// Unicités conditionnelles (index unique partiel à prédicat métier : <c>WHERE date_fin IS NULL</c>, <c>est_initial</c>, <c>est_defaut</c>,
    /// <c>est_active</c>) que la rétro-ingénierie lit comme des unicités simples : le métamodèle n'exprime pas le prédicat, et les garder rendrait le
    /// schéma régénéré plus strict que la référence (un seul rattachement par agent, historique compris). Retirées : <c>schema.table.colonne</c>.
    /// </summary>
    private static readonly string[] UnicitesConditionnelles =
    [
        "org.rattachement.agent_id",
        "planif.statut_workflow.workflow_id",
        "planif.workflow.type_element",
        "projet.affectation_projet.projet_id",
    ];

    /// <summary>
    /// CHECK d'énumération que la rétro-ingénierie ne reconnaît pas : <c>IN</c> à une seule valeur (PostgreSQL le normalise en <c>col = 'X'</c>) et
    /// <c>IN</c> numérique. Déclarés énumérations (codes et valeurs de 01-schema.sql) : le CHECK régénéré a la même définition normalisée.
    /// </summary>
    private static readonly (string Colonne, StockageEnumeration Stockage, (string Code, int? Valeur)[] Valeurs)[] EnumerationsNonReconnues =
    [
        ("modelisation.modele_domaine.sgbd_cible", StockageEnumeration.Texte, [("POSTGRESQL", null)]),
        ("modelisation.config_generation.stack_back", StockageEnumeration.Texte, [("DOTNET_10", null)]),
        ("modelisation.config_generation.stack_front", StockageEnumeration.Texte, [("BLAZOR_WASM", null)]),
        ("modelisation.config_generation.architecture", StockageEnumeration.Texte, [("COUCHES_GP", null)]),
        ("modelisation.patte.card_min", StockageEnumeration.Entier, [("ZERO", 0), ("UN", 1)]),
    ];

    public static void Appliquer(ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(modele);
        // Nom lisible et espace de noms (relatif) : les modules métier de CLAUDE.md.
        foreach (var module in modele.Modules)
        {
            var nom = SchemaSql.Modules.TryGetValue(module.SchemaBd, out var n) ? n : throw new InvalidOperationException($"Module inattendu : {module.SchemaBd}.");
            (module.Nom, module.Namespace) = (nom, nom);
        }

        // R8 à l'envers : la nature dit l'intention, la règle de suppression n'est plus qu'une conséquence (même ON DELETE régénéré).
        foreach (var a in modele.Associations)
        {
            a.Nature = a.RegleSuppression switch
            {
                RegleSuppression.Cascade => NatureAssociation.Composition,
                RegleSuppression.SetNull => NatureAssociation.Agregation,
                _ => a.Nature,
            };
        }

        // Concurrence : xmin, colonne système, est invisible au catalogue ; l'historique (ajout seul) n'a pas de jeton dans le code réel (P11-T07).
        modele.Modules.Single(m => m.SchemaBd == "commun").Entites.Single(e => e.NomTechnique == "historique").AvecConcurrence = false;

        foreach (var cible in UnicitesConditionnelles)
        {
            RetirerUnicite(modele, cible);
        }

        foreach (var (colonne, stockage, valeurs) in EnumerationsNonReconnues)
        {
            DeclarerEnumeration(modele, colonne, stockage, valeurs);
        }
    }

    private static (Module Module, Entite Entite, string Colonne) Cible(ModeleDomaine modele, string cible)
    {
        var (schema, table, colonne) = cible.Split('.') is [var s, var t, var c] ? (s, t, c) : throw new ArgumentException(cible);
        var module = modele.Modules.Single(m => m.SchemaBd == schema);
        return (module, module.Entites.Single(e => e.NomTechnique == table), colonne);
    }

    /// <summary>Énumération <c>table_colonne</c> du module (convention de la rétro-ingénierie), portée par l'attribut.</summary>
    private static void DeclarerEnumeration(ModeleDomaine modele, string cible, StockageEnumeration stockage, (string Code, int? Valeur)[] valeurs)
    {
        var (module, entite, colonne) = Cible(modele, cible);
        var attribut = entite.Attributs.Single(a => a.NomTechnique == colonne && a.EnumerationId is null);
        var enumeration = new Enumeration { ModuleId = module.Id, Nom = $"{entite.NomTechnique}_{colonne}", NomTechnique = $"{entite.NomTechnique}_{colonne}", Stockage = stockage };
        for (var i = 0; i < valeurs.Length; i++)
        {
            enumeration.ValeurEnumerations.Add(new ValeurEnumeration
            {
                EnumerationId = enumeration.Id, Code = valeurs[i].Code, Libelle = valeurs[i].Code, Valeur = valeurs[i].Valeur, Ordre = (short)(i + 1),
            });
        }

        module.Enumerations.Add(enumeration);
        (attribut.TypeLogique, attribut.Longueur, attribut.EnumerationId) = (TypeLogique.Enum, null, enumeration.Id);
    }

    /// <summary>Attribut : plus unique ; colonne de FK : la patte référencée repasse en (0,N).</summary>
    private static void RetirerUnicite(ModeleDomaine modele, string cible)
    {
        var (_, entite, colonne) = Cible(modele, cible);
        if (entite.Attributs.SingleOrDefault(a => a.NomTechnique == colonne) is { EstUnique: true } attribut)
        {
            attribut.EstUnique = false;
            return;
        }

        var entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.Id);
        var referencee = modele.Associations
            .Where(a => a.Pattes.Count == 2 && a.Attributs.Count == 0 && a.Pattes.Any(p => p.EntiteId == entite.Id && p.CardMax == CardinaliteMax.Un))
            .SelectMany(a => a.Pattes.Where(p => p.EntiteId != entite.Id)) // shortcut: binaires non réflexives seulement (les 4 cibles le sont)
            .Single(p => p.CardMax == CardinaliteMax.Un && (p.Role ?? entites[p.EntiteId].NomTechnique) + "_id" == colonne);
        referencee.CardMax = CardinaliteMax.N;
    }
}
