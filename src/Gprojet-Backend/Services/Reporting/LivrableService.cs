using System.Globalization;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Services.Reporting;

public sealed class LivrableService(IExportDiagrammeService diagrammes) : ILivrableService
{
    private const string AucunModele = "Aucun modèle de domaine n'est saisi pour ce projet.";

    public LivrableDocumentaire Sfg(EnTeteLivrable entete, Projet projet, IReadOnlyList<Exigence> exigences, IReadOnlyList<TermeGlossaire> glossaire)
    {
        string[] colonnes = ["N°", "Titre", "Priorité", "Statut", "Source", "Description"];
        IReadOnlyList<string> Ligne(Exigence e) => [$"EX-{e.Numero}", e.Titre, e.Priorite.ToString(), e.Statut.ToString(), e.Source ?? "", e.Description ?? ""];
        return new("Spécifications fonctionnelles générales", "sfg", entete,
        [
            Chapitre("Présentation du projet",
            [
                $"Projet : {projet.Code} - {projet.Intitule}",
                $"Description : {projet.Description ?? "non renseignée"}",
                $"Objectifs : {projet.Objectifs ?? "non renseignés"}",
                $"Périmètre : {projet.Perimetre ?? "non renseigné"}",
                $"Dates prévues : {Date(projet.DateDebutPrevue)} au {Date(projet.DateFinPrevue)}",
            ]),
            Chapitre("Exigences", [$"{exigences.Count} exigence(s) en version courante."],
            [
                new SectionExport("Exigences fonctionnelles", colonnes, [.. exigences.Where(e => e.TypeExigence == TypeExigence.Fonctionnelle).Select(Ligne)]),
                new SectionExport("Exigences non fonctionnelles", colonnes, [.. exigences.Where(e => e.TypeExigence == TypeExigence.NonFonctionnelle).Select(Ligne)]),
            ]),
            Chapitre("Glossaire", [], [new SectionExport("Termes", ["Terme", "Définition", "Synonymes"], [.. glossaire.OrderBy(t => t.Terme, StringComparer.CurrentCulture).Select(t => (IReadOnlyList<string>)[t.Terme, t.Definition, t.Synonymes ?? ""])])]),
        ]);
    }

    public LivrableDocumentaire Sfd(EnTeteLivrable entete, IReadOnlyList<UserStory> stories, IReadOnlyList<CritereAcceptation> criteres, IReadOnlyList<RegleGestion> regles, IReadOnlyList<Ecran> ecrans)
    {
        var numeros = stories.ToDictionary(s => s.Id, s => s.Numero);
        return new("Spécifications fonctionnelles détaillées", "sfd", entete,
        [
            Chapitre("User stories", [],
            [
                new SectionExport("Récits utilisateur", ["N°", "En tant que", "Je veux", "Afin de", "Priorité", "Statut"],
                    [.. stories.OrderBy(s => s.Numero).Select(s => (IReadOnlyList<string>)[$"US-{s.Numero}", s.EnTantQue, s.JeVeux, s.AfinDe ?? "", s.Priorite.ToString(), s.Statut.ToString()])]),
                new SectionExport("Critères d'acceptation", ["Story", "Étant donné", "Quand", "Alors"],
                    [.. criteres.Where(c => numeros.ContainsKey(c.UserStoryId)).OrderBy(c => numeros[c.UserStoryId]).ThenBy(c => c.Ordre)
                        .Select(c => (IReadOnlyList<string>)[$"US-{numeros[c.UserStoryId]}", c.EtantDonne, c.Quand, c.Alors])]),
            ]),
            Chapitre("Règles de gestion", [], [new SectionExport("Règles", ["N°", "Titre", "Description"], [.. regles.OrderBy(r => r.Numero).Select(r => (IReadOnlyList<string>)[$"RG-{r.Numero}", r.Titre, r.Description])])]),
            Chapitre("Écrans", [], [new SectionExport("Maquettes d'écrans", ["N°", "Nom", "Type", "Module", "Profils", "Description"],
                [.. ecrans.OrderBy(e => e.Numero).Select(e => (IReadOnlyList<string>)[$"EC-{e.Numero}", e.Nom, e.TypeEcran.ToString(), e.ModuleFonctionnel ?? "", e.ProfilsAutorises ?? "", e.Description ?? ""])])]),
        ]);
    }

    public LivrableDocumentaire DossierConception(EnTeteLivrable entete, ModeleDomaine? modele, IReadOnlyList<Diagramme> diagrammes)
    {
        if (modele is null)
        {
            return new("Dossier de conception", "conception", entete, [Chapitre("Modèle de domaine", [AucunModele])]);
        }

        var entites = Entites(modele);
        var noms = entites.ToDictionary(e => e.Id, e => e.Nom);
        return new("Dossier de conception", "conception", entete,
        [
            Chapitre("Modèle de domaine", [$"Modèle : {modele.Nom} (version {modele.Version}, {modele.Statut})", $"Espace de noms racine : {modele.NamespaceRacine}", $"SGBD cible : {modele.SgbdCible}", modele.Description ?? ""],
                [new SectionExport("Modules", ["Code", "Nom", "Schéma", "Espace de noms"], [.. modele.Modules.OrderBy(m => m.Ordre).Select(m => (IReadOnlyList<string>)[m.Code, m.Nom, m.SchemaBd, m.Namespace])])]),
            Chapitre("Entités et associations", [],
            [
                TableauEntites(modele),
                new SectionExport("Associations", ["Association", "Nature", "Pattes (cardinalités)", "Suppression"],
                    [.. modele.Associations.OrderBy(a => a.Nom, StringComparer.Ordinal).Select(a => (IReadOnlyList<string>)[a.Nom, a.Nature.ToString(), Pattes(a, noms), a.RegleSuppression.ToString()])]),
            ]),
            Chapitre("Diagrammes", diagrammes.Count == 0 ? ["Aucun diagramme n'est saisi pour ce modèle."] : [], [], [.. diagrammes.Select(d => Figure(d, modele))]),
        ]);
    }

    public LivrableDocumentaire Dat(EnTeteLivrable entete, ConfigGeneration? config, ModeleDomaine? modele, IReadOnlyList<Environnement> environnements, IReadOnlyList<DepotGitlab> depots) =>
        new("Dossier d'architecture technique", "dat", entete,
        [
            Chapitre("Architecture logicielle", config is null
                ? ["Aucune configuration de génération n'est saisie : architecture par défaut de la plateforme (couches Web, Orchestration, Services, Repositories, Entities)."]
                : [$"Socle serveur : {config.StackBack}", $"Socle client : {config.StackFront}", $"Architecture : {config.Architecture}", $"Branche cible du code généré : {config.BrancheCible}"]),
            Chapitre("Données", modele is null ? [AucunModele] : [$"SGBD cible : {modele.SgbdCible} ; un schéma par module."],
                modele is null ? [] : [new SectionExport("Schémas de base de données", ["Module", "Schéma", "Entités"], [.. modele.Modules.OrderBy(m => m.Ordre).Select(m => (IReadOnlyList<string>)[m.Nom, m.SchemaBd, m.Entites.Count.ToString(CultureInfo.InvariantCulture)])])]),
            Chapitre("Environnements", [], [new SectionExport("Environnements", ["Type", "Nom", "URL", "Serveurs"], [.. environnements.OrderBy(e => e.TypeEnvironnement).Select(e => (IReadOnlyList<string>)[e.TypeEnvironnement.ToString(), e.Nom, e.Url ?? "", e.Serveurs ?? ""])])]),
            Chapitre("Dépôts de code", [], [new SectionExport("Dépôts GitLab", ["Type", "Chemin", "URL"], [.. depots.Select(d => (IReadOnlyList<string>)[d.TypeDepot.ToString(), d.Chemin, d.UrlWeb])])]),
        ]);

    public LivrableDocumentaire DictionnaireDonnees(EnTeteLivrable entete, ModeleDomaine? modele)
    {
        if (modele is null)
        {
            return new("Dictionnaire de données", "dictionnaire", entete, [Chapitre("Entités", [AucunModele])]);
        }

        var chapitres = new List<ChapitreLivrable> { Chapitre("Entités", [$"Modèle : {modele.Nom} (version {modele.Version}) ; {Entites(modele).Count} entité(s)."], [TableauEntites(modele)]) };
        foreach (var module in modele.Modules.OrderBy(m => m.Ordre).ThenBy(m => m.Code, StringComparer.Ordinal))
        {
            chapitres.Add(Chapitre($"Module {module.Nom} (schéma {module.SchemaBd})", [],
            [
                .. module.Entites.OrderBy(e => e.Nom, StringComparer.Ordinal).Select(e => new SectionExport($"{e.Nom} ({module.SchemaBd}.{e.NomTechnique})",
                    ["Attribut", "Nom technique", "Type", "Obligatoire", "Identifiant", "Unique", "Défaut"],
                    [.. e.Attributs.OrderBy(a => a.Ordre).Select(a => (IReadOnlyList<string>)[a.Nom, a.NomTechnique, TypeAttribut(a), OuiNon(a.EstObligatoire), OuiNon(a.EstIdentifiant), OuiNon(a.EstUnique), a.ValeurDefaut ?? ""])])),
                .. module.Enumerations.OrderBy(e => e.Nom, StringComparer.Ordinal).Select(e => new SectionExport($"Énumération {e.Nom}", ["Code", "Libellé", "Valeur"],
                    [.. e.ValeurEnumerations.OrderBy(v => v.Ordre).Select(v => (IReadOnlyList<string>)[v.Code, v.Libelle, v.Valeur?.ToString(CultureInfo.InvariantCulture) ?? ""])])),
            ]));
        }

        return new("Dictionnaire de données", "dictionnaire", entete, chapitres);
    }

    public LivrableDocumentaire CahierRecette(EnTeteLivrable entete, IReadOnlyList<PlanTest> plans, IReadOnlyList<CasTest> cas, IReadOnlyList<CampagneTest> campagnes) =>
        new("Cahier de recette", "recette", entete,
        [
            Chapitre("Plans de test", [], [new SectionExport("Plans", ["N°", "Titre", "Version cible", "Statut", "Description"], [.. plans.OrderBy(p => p.Numero).Select(p => (IReadOnlyList<string>)[$"PT-{p.Numero}", p.Titre, p.VersionCible ?? "", p.Statut.ToString(), p.Description ?? ""])])]),
            Chapitre("Cas de test", cas.Count == 0 ? ["Aucun cas de test n'est saisi."] : [],
            [
                .. plans.OrderBy(p => p.Numero).Select(p => new SectionExport($"PT-{p.Numero} {p.Titre}", ["N°", "Titre", "Préconditions", "Étapes", "Résultat attendu", "Type"],
                    [.. cas.Where(c => c.PlanTestId == p.Id).OrderBy(c => c.Numero).Select(c => (IReadOnlyList<string>)[$"CT-{c.Numero}", c.Titre, c.Preconditions ?? "", c.Etapes ?? "", c.ResultatAttendu ?? "", c.TypeCas.ToString()])])),
            ]),
            Chapitre("Campagnes", [], [new SectionExport("Campagnes de recette", ["N°", "Titre", "Type", "Version", "Statut", "Début", "Fin", "Réserves"],
                [.. campagnes.OrderBy(c => c.Numero).Select(c => (IReadOnlyList<string>)[$"CA-{c.Numero}", c.Titre, c.TypeCampagne.ToString(), c.Version, c.Statut.ToString(), Date(c.DebutLe), Date(c.FinLe), c.Reserves ?? ""])])]),
        ]);

    public FichierExport Word(LivrableDocumentaire livrable) =>
        new(RenduWordLivrable.Produire(livrable), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", Nom(livrable, "docx"));

    public FichierExport Pdf(LivrableDocumentaire livrable) => new(RenduPdfLivrable.Produire(livrable), "application/pdf", Nom(livrable, "pdf"));

    private FigureLivrable Figure(Diagramme d, ModeleDomaine modele)
    {
        var titre = $"{d.Nom} ({d.Type})";
        if (d.Type is TypeDiagramme.Mcd or TypeDiagramme.Classes)
        {
            var schema = MiseEnPageDiagramme.Calculer(d, modele);
            return new FigureLivrable(titre, diagrammes.Svg(d, modele), schema.Largeur, schema.Hauteur, null, diagrammes.Pdf(d, modele));
        }

        return new FigureLivrable(titre, null, 0, 0, d.SourceTexte ?? "", diagrammes.Pdf(d, modele));
    }

    private static List<Entite> Entites(ModeleDomaine modele) => [.. modele.Modules.SelectMany(m => m.Entites).OrderBy(e => e.Nom, StringComparer.Ordinal)];

    private static SectionExport TableauEntites(ModeleDomaine modele)
    {
        var noms = Entites(modele).ToDictionary(e => e.Id, e => e.Nom);
        return new SectionExport("Liste des entités", ["Entité", "Nom technique", "Module", "Stéréotype", "Parent", "Description"],
            [.. modele.Modules.SelectMany(m => m.Entites.Select(e => (m, e))).OrderBy(x => x.e.Nom, StringComparer.Ordinal)
                .Select(x => (IReadOnlyList<string>)[x.e.Nom, x.e.NomTechnique, x.m.Nom, x.e.Stereotype.ToString(), x.e.EntiteParentId is { } p && noms.TryGetValue(p, out var n) ? n : "", x.e.Description ?? ""])]);
    }

    private static string Pattes(Association a, Dictionary<Guid, string> noms) =>
        string.Join(" ; ", a.Pattes.OrderBy(p => p.Ordre).Select(p => $"{noms.GetValueOrDefault(p.EntiteId, "?")} ({p.CardMin},{(p.CardMax == CardinaliteMax.N ? "n" : "1")})"));

    private static string TypeAttribut(Attribut a) => a switch
    {
        { Longueur: { } l } => $"{a.TypeLogique}({l})",
        { PrecisionNum: { } p } => $"{a.TypeLogique}({p},{a.Echelle ?? 0})",
        _ => a.TypeLogique.ToString(),
    };

    private static string OuiNon(bool v) => v ? "Oui" : "Non";

    private static string Date(DateOnly? d) => d?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "-";

    private static string Date(DateTimeOffset? d) => d?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";

    private static ChapitreLivrable Chapitre(string titre, IReadOnlyList<string> paragraphes, IReadOnlyList<SectionExport>? tableaux = null, IReadOnlyList<FigureLivrable>? figures = null) =>
        new(titre, [.. paragraphes.Where(p => p.Length > 0)], tableaux ?? [], figures ?? []);

    private static string Nom(LivrableDocumentaire l, string extension) =>
        $"{l.Code}-{new string([.. l.EnTete.Projet.TakeWhile(c => c != ' ').Where(char.IsLetterOrDigit)])}-{l.EnTete.Date:yyyyMMdd}.{extension}";
}
