using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Qualite;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Reporting;
using UglyToad.PdfPig;

namespace Gprojet.Backend.Tests.Unitaires.Reporting;

/// <summary>Livrables documentaires (P16-T02) : dictionnaire complet, Word valide OpenXML avec les titres attendus, PDF lisible avec diagrammes en annexe.</summary>
[Trait("Category", "Unitaires")]
public sealed class LivrablesTests
{
    private static readonly EnTeteLivrable EnTete = new("PRJ-1 - Portail", "Division des systèmes d'information", new DateOnly(2095, 6, 15));
    private readonly LivrableService _service = new(new ExportDiagrammeService());

    [Fact]
    public void Dictionnaire_de_donnees_contient_toutes_les_entites_du_modele_en_Word_et_PDF()
    {
        var modele = Modele();
        var livrable = _service.DictionnaireDonnees(EnTete, modele);

        var (titres1, titres2, texte) = OuvrirWordValide(_service.Word(livrable));
        titres1.Should().Equal("Entités", "Module Projets (schéma projet)", "Module Référentiel (schéma ref)");
        foreach (var e in modele.Modules.SelectMany(m => m.Entites))
        {
            titres2.Should().Contain(t => t.StartsWith(e.Nom + " (", StringComparison.Ordinal), $"l'entité {e.Nom} doit avoir sa section");
        }

        titres2.Should().Contain("Énumération Statut");
        texte.Should().Contain("date_debut").And.Contain("Texte(150)").And.Contain("Decimal(10,2)");

        using var pdf = PdfDocument.Open(_service.Pdf(livrable).Contenu);
        var brut = string.Concat(pdf.GetPages().Select(p => p.Text)).Replace(" ", "", StringComparison.Ordinal);
        foreach (var e in modele.Modules.SelectMany(m => m.Entites))
        {
            brut.Should().Contain(e.Nom.Replace(" ", "", StringComparison.Ordinal));
        }
    }

    public static TheoryData<string, string[]> Livrables => new()
    {
        { "sfg", ["Présentation du projet", "Exigences", "Glossaire"] },
        { "sfd", ["User stories", "Règles de gestion", "Écrans"] },
        { "conception", ["Modèle de domaine", "Entités et associations", "Diagrammes"] },
        { "dat", ["Architecture logicielle", "Données", "Environnements", "Dépôts de code"] },
        { "dictionnaire", ["Entités", "Module Projets (schéma projet)", "Module Référentiel (schéma ref)"] },
        { "recette", ["Plans de test", "Cas de test", "Campagnes"] },
    };

    [Theory]
    [MemberData(nameof(Livrables))]
    public void Chaque_livrable_Word_s_ouvre_est_valide_et_porte_les_titres_attendus_et_le_PDF_est_lisible(string code, string[] titres)
    {
        var livrable = Construire(code);

        var word = _service.Word(livrable);
        word.Nom.Should().Be($"{code}-PRJ1-20950615.docx");
        var (titres1, _, texte) = OuvrirWordValide(word);
        titres1.Should().Equal(titres);
        texte.Should().Contain(livrable.Titre).And.Contain("PRJ-1 - Portail").And.Contain("Division des systèmes d'information");

        var f = _service.Pdf(livrable);
        f.TypeMime.Should().Be("application/pdf");
        using var pdf = PdfDocument.Open(f.Contenu);
        string.Concat(pdf.GetPages().Select(p => p.Text)).Replace(" ", "", StringComparison.Ordinal).Should().Contain(livrable.Titre.Replace(" ", "", StringComparison.Ordinal));
    }

    [Fact]
    public void Dossier_de_conception_inclut_les_diagrammes_en_SVG_dans_Word_et_en_annexe_du_PDF()
    {
        var modele = Modele();
        var livrable = _service.DossierConception(EnTete, modele, Diagrammes(modele));

        using (var doc = WordprocessingDocument.Open(new MemoryStream(_service.Word(livrable).Contenu), false))
        {
            doc.MainDocumentPart!.ImageParts.Select(p => p.ContentType).Should().Contain("image/svg+xml");
            doc.MainDocumentPart.Document.Body!.InnerText.Should().Contain("Figure 1 : MCD principal (Mcd)").And.Contain("Figure 2 : Séquence (Sequence)").And.Contain("@startuml");
        }

        var sansDiagramme = _service.Pdf(_service.DossierConception(EnTete, modele, []));
        using var avec = PdfDocument.Open(_service.Pdf(livrable).Contenu);
        using var sans = PdfDocument.Open(sansDiagramme.Contenu);
        avec.NumberOfPages.Should().BeGreaterThanOrEqualTo(sans.NumberOfPages + 2, "chaque diagramme ajoute au moins une page d'annexe");
    }

    [Fact]
    public void Sans_modele_les_livrables_le_signalent_et_restent_valides()
    {
        var (_, _, texte) = OuvrirWordValide(_service.Word(_service.DictionnaireDonnees(EnTete, null)));
        texte.Should().Contain("Aucun modèle de domaine");
    }

    private LivrableDocumentaire Construire(string code)
    {
        var modele = Modele();
        var projet = new Projet { Code = "PRJ-1", Intitule = "Portail", Description = "Portail citoyen\nligne 2 \u0001 caractère de contrôle", Objectifs = "Dématérialiser" };
        var ex = new Exigence { Numero = 1, TypeExigence = TypeExigence.Fonctionnelle, Titre = "Se connecter", Description = "Par OIDC" };
        var nf = new Exigence { Numero = 2, TypeExigence = TypeExigence.NonFonctionnelle, Titre = "Disponibilité 99 %" };
        var us = new UserStory { Id = Guid.NewGuid(), Numero = 1, EnTantQue = "agent", JeVeux = "me connecter", AfinDe = "travailler" };
        var plan = new PlanTest { Id = Guid.NewGuid(), Numero = 1, Titre = "Recette V1" };
        return code switch
        {
            "sfg" => _service.Sfg(EnTete, projet, [ex, nf], [new TermeGlossaire { Terme = "Agent", Definition = "Personne de l'organigramme" }]),
            "sfd" => _service.Sfd(EnTete, [us], [new CritereAcceptation { UserStoryId = us.Id, Ordre = 1, EtantDonne = "un compte", Quand = "je me connecte", Alors = "j'accède" }],
                [new RegleGestion { Numero = 1, Titre = "Unicité", Description = "Matricule unique" }], [new Ecran { Numero = 1, Nom = "Connexion", TypeEcran = TypeEcran.Formulaire }]),
            "conception" => _service.DossierConception(EnTete, modele, Diagrammes(modele)),
            "dat" => _service.Dat(EnTete, new ConfigGeneration(), modele, [new Environnement { TypeEnvironnement = TypeEnvironnement.Recette, Nom = "Recette", Url = "https://recette.local" }],
                [new DepotGitlab { TypeDepot = TypeDepotGitlab.Backend, Chemin = "etat/portail", UrlWeb = "https://gitlab.local/etat/portail" }]),
            "dictionnaire" => _service.DictionnaireDonnees(EnTete, modele),
            _ => _service.CahierRecette(EnTete, [plan], [new CasTest { PlanTestId = plan.Id, Numero = 1, Titre = "Connexion nominale", Etapes = "1. Saisir\n2. Valider", ResultatAttendu = "Accueil" }],
                [new CampagneTest { Numero = 1, Titre = "VABF V1", Version = "1.0" }]),
        };
    }

    /// <summary>Ouvre le .docx, exige zéro erreur de validation OpenXML et renvoie les titres de niveau 1 et 2 et le texte complet.</summary>
    private static (List<string> Titres1, List<string> Titres2, string Texte) OuvrirWordValide(FichierExport f)
    {
        f.TypeMime.Should().Be("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        using var doc = WordprocessingDocument.Open(new MemoryStream(f.Contenu), false);
        var erreurs = new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(doc).Select(e => $"{e.Path?.XPath} : {e.Description}").ToList();
        erreurs.Should().BeEmpty();
        var corps = doc.MainDocumentPart!.Document.Body!;
        List<string> Titres(string style) => [.. corps.Elements<Paragraph>().Where(p => p.ParagraphProperties?.ParagraphStyleId?.Val?.Value == style).Select(p => p.InnerText)];
        return (Titres("Heading1"), Titres("Heading2"), corps.InnerText + doc.MainDocumentPart.HeaderParts.Single().Header.InnerText);
    }

    private static ModeleDomaine Modele()
    {
        var modele = new ModeleDomaine { Id = Guid.NewGuid(), Nom = "Domaine", NamespaceRacine = "Portail" };
        var projets = new Module { Id = Guid.NewGuid(), Code = "PRJ", Nom = "Projets", SchemaBd = "projet", Namespace = "Projets", Ordre = 1 };
        var referentiel = new Module { Id = Guid.NewGuid(), Code = "REF", Nom = "Référentiel", SchemaBd = "ref", Namespace = "Ref", Ordre = 2 };
        var projet = Entite(projets, "Projet", "projet");
        projet.Attributs.Add(new Attribut { Nom = "Intitulé", NomTechnique = "intitule", TypeLogique = TypeLogique.Texte, Longueur = 150, EstObligatoire = true, Ordre = 1 });
        projet.Attributs.Add(new Attribut { Nom = "Début", NomTechnique = "date_debut", TypeLogique = TypeLogique.Date, Ordre = 2 });
        projet.Attributs.Add(new Attribut { Nom = "Charge", NomTechnique = "charge", TypeLogique = TypeLogique.Decimal, PrecisionNum = 10, Echelle = 2, Ordre = 3 });
        var phase = Entite(projets, "Phase", "phase");
        Entite(referentiel, "Type de projet", "type_projet");
        var statut = new Enumeration { Nom = "Statut", NomTechnique = "statut" };
        statut.ValeurEnumerations.Add(new ValeurEnumeration { Code = "BROUILLON", Libelle = "Brouillon", Ordre = 1 });
        projets.Enumerations.Add(statut);
        modele.Modules.Add(projets);
        modele.Modules.Add(referentiel);
        var asso = new Association { Id = Guid.NewGuid(), Nom = "Comporte", NomTechnique = "comporte" };
        asso.Pattes.Add(new Patte { EntiteId = projet.Id, CardMin = 0, CardMax = CardinaliteMax.N, Ordre = 1 });
        asso.Pattes.Add(new Patte { EntiteId = phase.Id, CardMin = 1, CardMax = CardinaliteMax.Un, Ordre = 2 });
        modele.Associations.Add(asso);
        return modele;
    }

    private static Entite Entite(Module module, string nom, string technique)
    {
        var e = new Entite { Id = Guid.NewGuid(), ModuleId = module.Id, Nom = nom, NomTechnique = technique, NomPluriel = nom + "s", Description = $"Description de {nom}" };
        module.Entites.Add(e);
        return e;
    }

    private static List<Diagramme> Diagrammes(ModeleDomaine modele)
    {
        var mcd = new Diagramme { Id = Guid.NewGuid(), Type = TypeDiagramme.Mcd, Nom = "MCD principal" };
        var x = 0m;
        foreach (var e in modele.Modules.SelectMany(m => m.Entites))
        {
            mcd.ElementDiagrammes.Add(new ElementDiagramme { Id = Guid.NewGuid(), TypeElement = TypeElementDiagramme.Entite, ElementId = e.Id, X = x += 220, Y = 100 });
        }

        mcd.ElementDiagrammes.Add(new ElementDiagramme { Id = Guid.NewGuid(), TypeElement = TypeElementDiagramme.Association, ElementId = modele.Associations.Single().Id, X = 330, Y = 260 });
        var sequence = new Diagramme { Id = Guid.NewGuid(), Type = TypeDiagramme.Sequence, Nom = "Séquence", SourceTexte = "@startuml\nAgent -> Portail : connexion\n@enduml" };
        return [mcd, sequence];
    }
}
