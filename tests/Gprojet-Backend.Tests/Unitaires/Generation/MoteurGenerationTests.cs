using System.Text;
using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Moteur de génération Scriban (P11-T01), composant pur : rendu exact sur un modèle à 2 entités, portées, chemins de sortie (anti-traversée,
/// collisions), bac à sable, erreurs positionnées, résolution des surcharges et déterminisme.
/// </summary>
public sealed class MoteurGenerationTests
{
    /// <summary>Correspondances de database/02-donnees-reference.sql.</summary>
    internal static readonly CorrespondancesTypes Types = new(
        new Dictionary<TypeLogique, string>
        {
            [TypeLogique.Texte] = "varchar({longueur})", [TypeLogique.TexteLong] = "text", [TypeLogique.Entier] = "integer",
            [TypeLogique.Decimal] = "numeric({precision},{echelle})", [TypeLogique.Booleen] = "boolean", [TypeLogique.Date] = "date",
            [TypeLogique.DateHeure] = "timestamptz", [TypeLogique.Uuid] = "uuid", [TypeLogique.Enum] = "varchar(30)", [TypeLogique.Json] = "jsonb",
            [TypeLogique.Fichier] = "uuid",
        },
        new Dictionary<TypeLogique, string>
        {
            [TypeLogique.Texte] = "string", [TypeLogique.TexteLong] = "string", [TypeLogique.Entier] = "int", [TypeLogique.Decimal] = "decimal",
            [TypeLogique.Booleen] = "bool", [TypeLogique.Date] = "DateOnly", [TypeLogique.DateHeure] = "DateTimeOffset", [TypeLogique.Uuid] = "Guid",
            [TypeLogique.Enum] = "{enumeration}", [TypeLogique.Json] = "JsonDocument", [TypeLogique.Fichier] = "Guid",
        });

    private const string TemplateEntite = """
        {{ entite.classe }} ({{ entite.table.schema }}.{{ entite.table.nom }}) -> {{ entite.nom_technique | pluriel }}
        {{~ for a in entite.attributs ~}}
        - {{ a.propriete }} : {{ a.type_cs }} / {{ a.colonne }} {{ a.type_sql }}
        {{~ end ~}}
        {{~ for n in entite.navigations ~}}
        > {{ n.nom }} : {{ if n.est_collection }}ICollection<{{ n.cible }}>{{ else }}{{ n.cible }}{{ end }}{{ if n.colonne_fk }} via {{ n.colonne_fk }}{{ end }}
        {{~ end ~}}
        """;

    /// <summary>Modèle à 2 entités : projet (0,n) — (1,1) travail, une énumération utilisée par projet.</summary>
    internal static ModeleDomaine ModeleDeuxEntites(Guid? projetId = null)
    {
        var modele = new ModeleDomaine { Id = Guid.CreateVersion7(), ProjetId = projetId ?? Guid.CreateVersion7(), Nom = "Démo", NamespaceRacine = "Demo", Version = 3 };
        var module = new Module { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Code = "PROJETS", Nom = "Projets", SchemaBd = "projet", Namespace = "Projets" };
        modele.Modules.Add(module);
        var statut = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = module.Id, Nom = "Statut", NomTechnique = "statut_projet" };
        statut.ValeurEnumerations.Add(new ValeurEnumeration { Id = Guid.CreateVersion7(), EnumerationId = statut.Id, Code = "OUVERT", Libelle = "Ouvert", Ordre = 1 });
        statut.ValeurEnumerations.Add(new ValeurEnumeration { Id = Guid.CreateVersion7(), EnumerationId = statut.Id, Code = "CLOS", Libelle = "Clos", Ordre = 2 });
        module.Enumerations.Add(statut);
        var projet = Entite(module, "projet", "Projets");
        Attribut(projet, "code", TypeLogique.Texte, longueur: 30, obligatoire: true);
        Attribut(projet, "intitule", TypeLogique.Texte, longueur: 250, obligatoire: true);
        Attribut(projet, "date_debut", TypeLogique.Date);
        Attribut(projet, "statut", TypeLogique.Enum, obligatoire: true).EnumerationId = statut.Id;
        var travail = Entite(module, "travail", "Travaux");
        Attribut(travail, "libelle", TypeLogique.Texte, longueur: 100, obligatoire: true);
        var charge = Attribut(travail, "charge", TypeLogique.Decimal);
        (charge.PrecisionNum, charge.Echelle) = (5, 2);
        var association = new Association { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Nom = "Comporte", NomTechnique = "projet_travail" };
        association.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = association.Id, EntiteId = projet.Id, CardMin = 0, CardMax = CardinaliteMax.N, Ordre = 1 });
        association.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = association.Id, EntiteId = travail.Id, CardMin = 1, CardMax = CardinaliteMax.Un, Ordre = 2 });
        modele.Associations.Add(association);
        return modele;
    }

    private static Entite Entite(Module m, string nom, string pluriel)
    {
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom, NomPluriel = pluriel };
        m.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(Entite e, string nom, TypeLogique type, int? longueur = null, bool obligatoire = false)
    {
        var a = new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, Longueur = longueur, EstObligatoire = obligatoire,
            Ordre = (short)(e.Attributs.Count + 1),
        };
        e.Attributs.Add(a);
        return a;
    }

    private static DefinitionTemplate Template(string contenu, PorteeTemplate portee = PorteeTemplate.Entite, string chemin = "{{ module.namespace }}/{{ entite.classe }}.g.txt",
        string nom = "test") => new(nom, CoucheTemplate.Entite, portee, chemin, contenu, OrigineTemplate.Embarque);

    private static ResultatGeneration Generer(ModeleDomaine modele, LimitesGeneration? limites = null, params DefinitionTemplate[] templates) =>
        MoteurGeneration.Generer(modele, Types, null, templates, limites);

    private static ResultatGeneration Generer(params DefinitionTemplate[] templates) => Generer(ModeleDeuxEntites(), null, templates);

    [Fact]
    public void Rendu_d_un_template_sur_un_modele_a_deux_entites_donne_la_sortie_exacte()
    {
        var resultat = Generer(Template(TemplateEntite));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => (f.Chemin, f.Contenu)).Should().Equal(
            ("Projets/Projet.g.txt", """
                Projet (projet.projet) -> projets
                - Code : string / code varchar(30)
                - Intitule : string / intitule varchar(250)
                - DateDebut : DateOnly? / date_debut date
                - Statut : StatutProjet / statut varchar(30)
                > Travaux : ICollection<Travail>

                """.ReplaceLineEndings("\n")),
            ("Projets/Travail.g.txt", """
                Travail (projet.travail) -> travaux
                - Libelle : string / libelle varchar(100)
                - Charge : decimal? / charge numeric(5,2)
                > Projet : Projet via projet_id

                """.ReplaceLineEndings("\n")));
    }

    [Fact]
    public void Modele_de_rendu_expose_options_dto_enumerations_et_cardinalites()
    {
        const string contenu = """
            {{ entite.dto.lecture }} {{ entite.dto.creation }} {{ entite.dto.modification }} {{ entite.dto.liste }}
            audit={{ entite.avec_audit }} api={{ entite.generer_api }} stereotype={{ entite.stereotype }} config={{ config.stack_back }}/{{ config.architecture }}
            {{~ for n in entite.navigations ~}}
            {{ n.nom }} {{ n.card_min }},{{ n.card_max }} -> {{ n.cible_card_min }},{{ n.cible_card_max }} obligatoire={{ n.est_obligatoire }} {{ n.association }}
            {{~ end ~}}
            {{~ for e in modele.enumerations ~}}
            enum {{ e.classe }} ({{ e.stockage }}) : {{ for v in e.valeurs }}{{ v.code }}{{ if !for.last }}, {{ end }}{{ end }}
            {{~ end ~}}
            """;

        var resultat = Generer(Template(contenu));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Single(f => f.Chemin == "Projets/Travail.g.txt").Contenu.Should().Be("""
            TravailDto CreerTravailDto ModifierTravailDto TravailListeDto
            audit=true api=true stereotype=ENTITE config=DOTNET_10/COUCHES_GP
            Projet 1,1 -> 0,N obligatoire=true projet_travail
            enum StatutProjet (TEXTE) : OUVERT, CLOS

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Portees_entite_module_modele()
    {
        var modele = ModeleDeuxEntites();
        var second = new Module { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Code = "TEMPS", Nom = "Temps", SchemaBd = "temps", Namespace = "Temps", Ordre = 2 };
        modele.Modules.Add(second);
        Entite(second, "saisie", "Saisies");

        var resultat = Generer(modele, null,
            Template("{{ entite.nom_technique }}", PorteeTemplate.Entite, "e/{{ module.code }}/{{ entite.classe }}.txt", "a-entite"),
            Template("{{ module.code }}:{{ for e in module.entites }}{{ e.classe }};{{ end }}", PorteeTemplate.Module, "m/{{ module.code | kebab }}.txt", "b-module"),
            Template("{{ modele.nom }} v{{ modele.version }} {{ modele.modules.size }} modules {{ module == null }} {{ entite == null }}", PorteeTemplate.Modele,
                "{{ modele.nom | snake }}.txt", "c-modele"));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => $"{f.Chemin}={f.Contenu}").Should().Equal(
            "demo.txt=Démo v3 2 modules true true",
            "e/PROJETS/Projet.txt=projet",
            "e/PROJETS/Travail.txt=travail",
            "e/TEMPS/Saisie.txt=saisie",
            "m/projets.txt=PROJETS:Projet;Travail;",
            "m/temps.txt=TEMPS:Saisie;");
    }

    [Fact]
    public void Sortie_vide_ne_produit_pas_de_fichier()
    {
        var resultat = Generer(Template("{{ if entite.nom_technique == 'projet' }}contenu{{ end }}  \n"));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => f.Chemin).Should().Equal("Projets/Projet.g.txt");
    }

    [Theory]
    [InlineData("../{{ entite.classe }}.cs")]
    [InlineData("src/../../{{ entite.classe }}.cs")]
    [InlineData("src/./{{ entite.classe }}.cs")]
    [InlineData("/etc/{{ entite.classe }}")]
    [InlineData("C:/Windows/{{ entite.classe }}.cs")]
    [InlineData("src\\{{ entite.classe }}.cs")]
    [InlineData("~/{{ entite.classe }}.cs")]
    [InlineData("src//{{ entite.classe }}.cs")]
    [InlineData("src/{{ entite.classe }}?.cs")]
    [InlineData("src/CON/{{ entite.classe }}.cs")]
    [InlineData("src/{{ entite.classe }}.")]
    [InlineData("{{ '' }}")]
    public void Chemin_de_sortie_dangereux_est_refuse(string chemin)
    {
        var resultat = Generer(Template("x", chemin: chemin));

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Should().HaveCount(2).And.OnlyContain(e => e.Message.Contains("refusé", StringComparison.Ordinal) && e.Template == "test");
    }

    [Fact]
    public void Chemin_de_sortie_est_un_template_resolu_avec_le_modele()
    {
        var resultat = Generer(Template("x", chemin: "src/{{ modele.namespace_racine }}-Backend/{{ module.namespace }}/{{ entite.nom_technique | pluriel | pascal }}/{{ entite.classe }}Dto.g.cs"));

        resultat.Fichiers.Select(f => f.Chemin).Should().Equal("src/Demo-Backend/Projets/Projets/ProjetDto.g.cs", "src/Demo-Backend/Projets/Travaux/TravailDto.g.cs");
    }

    [Fact]
    public void Collision_de_deux_sorties_sur_le_meme_chemin_est_une_erreur()
    {
        var resultat = Generer(
            Template("a", PorteeTemplate.Module, "commun/sortie.cs", "t1"),
            Template("b", PorteeTemplate.Modele, "commun/SORTIE.cs", "t2"),
            Template("c", PorteeTemplate.Entite, "meme.cs", "t3"),
            Template("ok", PorteeTemplate.Modele, "autre.cs", "t4"));

        resultat.EstReussi.Should().BeFalse();
        resultat.Fichiers.Select(f => f.Chemin).Should().Equal("autre.cs");
        resultat.Erreurs.Select(e => $"{e.Template} | {e.Message}").Should().Equal(
            "t1, t2 | collision : 2 sorties sur le chemin « commun/sortie.cs »",
            "t3 | collision : 2 sorties sur le chemin « meme.cs »");
    }

    [Fact]
    public void Erreur_de_syntaxe_est_rapportee_avec_sa_position()
    {
        var resultat = Generer(Template("ligne 1\nligne 2 {{ for a in entite.attributs }}\n{{ a.nom"));

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Should().NotBeEmpty().And.OnlyContain(e => e.Template == "test" && e.Ligne >= 2 && e.Colonne >= 1 && e.Message.StartsWith("contenu : ", StringComparison.Ordinal));
    }

    [Fact]
    public void Erreur_d_execution_est_rapportee_avec_element_et_position_sans_interrompre_les_autres_templates()
    {
        var resultat = Generer(
            Template("ok\n{{ variable_inconnue }}", nom: "casse"),
            Template("{{ entite.classe }}", chemin: "ok/{{ entite.classe }}.txt", nom: "sain"));

        resultat.Fichiers.Select(f => f.Chemin).Should().Equal("ok/Projet.txt", "ok/Travail.txt");
        resultat.Erreurs.Select(e => (e.Template, e.Element, e.Ligne, e.Colonne)).Should().Equal(
            ("casse", "entite:PROJETS.projet", 2, 4),
            ("casse", "entite:PROJETS.travail", 2, 4));
    }

    [Theory]
    [InlineData("{{ System.IO.File.ReadAllText 'C:/Windows/win.ini' }}")]
    [InlineData("{{ include 'C:/Windows/win.ini' }}")]
    [InlineData("{{ date.now }}")]
    [InlineData("{{ object.eval_template \"{{ include 'secret.txt' }}\" }}")]
    [InlineData("{{ entite.GetType }}{{ System.Environment.Exit 1 }}")]
    [InlineData("{{ modele.nom = 'pirate' }}")]
    [InlineData("{{ pascal = 'remplacee' }}{{ string.upcase = 'x' }}")]
    public void Bac_a_sable_refuse_fichiers_types_dotnet_horloge_et_modification_du_modele(string contenu)
    {
        var resultat = Generer(ModeleDeuxEntites(), null, Template(contenu, PorteeTemplate.Modele, "sortie.txt"));

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Should().ContainSingle().Which.Template.Should().Be("test");
    }

    [Fact]
    public void Objets_dotnet_ne_sont_pas_atteignables_par_reflexion()
    {
        var resultat = Generer(Template("[{{ entite.GetType }}][{{ entite.Id }}][{{ entite.Module }}][{{ entite.module.Modele }}][{{ entite.attributs[0].Attributs }}]",
            PorteeTemplate.Entite));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Should().OnlyContain(f => f.Contenu == "[][][][][]");
    }

    [Fact]
    public void Boucle_infinie_est_interrompue_proprement()
    {
        var resultat = Generer(ModeleDeuxEntites(), null, Template("{{ while true }}x{{ end }}", PorteeTemplate.Modele, "boucle.txt"));

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Should().ContainSingle().Which.Message.Should().Contain("contenu : ");
    }

    [Fact]
    public async Task Duree_maximale_interrompt_un_rendu_meme_sans_limite_d_iterations()
    {
        var limites = LimitesGeneration.Defaut with { DureeMaxRendu = TimeSpan.FromMilliseconds(200), IterationsMax = 0 };
        var resultat = await Task.Run(() => Generer(ModeleDeuxEntites(), limites, Template("{{ while true }}{{ end }}", PorteeTemplate.Modele, "boucle.txt")))
            .WaitAsync(TimeSpan.FromSeconds(20)); // TimeoutException si le délai n'interrompt pas le rendu

        resultat.Erreurs.Should().ContainSingle().Which.Message.Should().Contain("interrompu");
    }

    [Fact]
    public void Recursion_infinie_et_sortie_trop_grosse_sont_refusees()
    {
        var limites = LimitesGeneration.Defaut with { TailleMaxSortie = 1000 };
        var resultat = Generer(ModeleDeuxEntites(), limites,
            Template("{{ func f; ret f; end; f }}", PorteeTemplate.Modele, "recursion.txt", "recursion"),
            Template("{{ for i in 1..5000 }}xx{{ end }}", PorteeTemplate.Modele, "gros.txt", "gros"));

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Select(e => e.Template).Should().Equal("gros", "recursion");
    }

    [Fact]
    public void Template_trop_grand_et_trop_de_fichiers_sont_refuses()
    {
        var limites = LimitesGeneration.Defaut with { TailleMaxTemplate = 60, FichiersMax = 1 };
        var resultat = Generer(ModeleDeuxEntites(), limites, Template(new string('x', 61), nom: "a"), Template("x", nom: "b"));

        resultat.Fichiers.Select(f => f.Chemin).Should().Equal("Projets/Projet.g.txt");
        resultat.Erreurs.Select(e => e.Template).Should().Equal("a", "b");
    }

    [Fact]
    public void Generation_est_deterministe_octet_par_octet_en_utf8_sans_bom_et_fins_de_ligne_lf()
    {
        var modele = ModeleDeuxEntites();
        var templates = TemplatesEmbarques.Tous.Append(Template("\uFEFFligne\r\nautre\rfin é\r\n" + TemplateEntite.ReplaceLineEndings("\r\n"))).ToArray();

        var premier = MoteurGeneration.Generer(modele, Types, null, templates);
        var second = MoteurGeneration.Generer(modele, Types, null, templates.AsEnumerable().Reverse());

        premier.Erreurs.Should().BeEmpty();
        premier.Fichiers.Select(f => f.Chemin).Should().BeInAscendingOrder(StringComparer.Ordinal);
        premier.Fichiers.Select(f => (f.Chemin, Convert.ToHexString(f.EnOctets())))
            .Should().Equal(second.Fichiers.Select(f => (f.Chemin, Convert.ToHexString(f.EnOctets()))));
        premier.Fichiers.Should().OnlyContain(f => !f.Contenu.Contains('\r') && !f.Contenu.StartsWith('\uFEFF'));
        var octets = premier.Fichiers.Single(f => f.Chemin == "Projets/Projet.g.txt").EnOctets();
        octets.Take(3).Should().NotEqual(new byte[] { 0xEF, 0xBB, 0xBF });
        Encoding.UTF8.GetString(octets).Should().StartWith("ligne\nautre\nfin é\nProjet (projet.projet)");
    }

    [Fact]
    public void Templates_embarques_de_demonstration_se_chargent_et_se_rendent()
    {
        TemplatesEmbarques.Tous.Select(t => (t.Nom, t.Portee, t.Origine)).Should().Equal(
            ("demonstration-entite", PorteeTemplate.Entite, OrigineTemplate.Embarque),
            ("demonstration-module", PorteeTemplate.Module, OrigineTemplate.Embarque),
            ("demonstration-modele", PorteeTemplate.Modele, OrigineTemplate.Embarque));

        var resultat = MoteurGeneration.Generer(ModeleDeuxEntites(), Types, null, TemplatesEmbarques.Tous);

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => f.Chemin).Should().Equal(
            "demonstration/Projets/ModuleProjets.g.cs", "demonstration/Projets/Projet.g.cs", "demonstration/Projets/Travail.g.cs", "demonstration/schemas.sql");
        resultat.Fichiers.Single(f => f.Chemin.EndsWith("Travail.g.cs", StringComparison.Ordinal)).Contenu.Should().Contain("public Projet? Projet { get; set; }")
            .And.Contain("public decimal? Charge { get; set; }");
        resultat.Fichiers.Single(f => f.Chemin.EndsWith("Projet.g.cs", StringComparison.Ordinal)).Contenu.Should().Contain("public ICollection<Travail> Travaux { get; set; }");
        resultat.Fichiers.Single(f => f.Chemin.EndsWith("schemas.sql", StringComparison.Ordinal)).Contenu.Should().Contain("CREATE SCHEMA IF NOT EXISTS projet;");
    }

    [Fact]
    public void Resolution_projet_puis_global_puis_embarque_par_nom()
    {
        var config = Guid.CreateVersion7();
        var embarques = new[] { Template("embarque-a", nom: "a"), Template("embarque-b", nom: "b"), Template("embarque-c", nom: "c") };
        TemplateGeneration EnBase(string nom, Guid? cfg, string contenu, int version = 1) => new()
        {
            Id = Guid.CreateVersion7(), ConfigId = cfg, Nom = nom, Couche = CoucheTemplate.Dto, Portee = PorteeTemplate.Module, CheminSortie = "x", Contenu = contenu, Version = version,
        };

        var resolus = ResolutionTemplates.Resoudre(embarques,
            [
                EnBase("a", config, "projet-a"), EnBase("a", null, "global-a", version: 9),
                EnBase("b", null, "global-b-v1"), EnBase("b", null, "global-b-v2", version: 2),
                EnBase("b", Guid.CreateVersion7(), "autre-projet-b"),
                EnBase("d", null, "global-d"),
            ], config);

        resolus.Select(t => (t.Nom, t.Contenu, t.Origine)).Should().Equal(
            ("a", "projet-a", OrigineTemplate.Projet),
            ("b", "global-b-v2", OrigineTemplate.Global),
            ("c", "embarque-c", OrigineTemplate.Embarque),
            ("d", "global-d", OrigineTemplate.Global));
        resolus[0].Portee.Should().Be(PorteeTemplate.Module);
    }
}
