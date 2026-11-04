using FluentAssertions;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Modelisation;

/// <summary>Rétro-ingénierie (P10-T05) sur un catalogue synthétique : N:N pure, N:N porteuse, FK réflexive, énumération CHECK, puis MLD dérivé identique.</summary>
public sealed class RetroIngenierieMcdTests
{
    private static readonly string[] AuditEtSuppression = ["cree_le", "cree_par", "modifie_le", "modifie_par", "est_supprime", "supprime_le", "supprime_par"];

    private static ColonneCatalogue Col(string nom, string type, bool nullable = false, string? defaut = null) => new(nom, type, nullable, defaut, false);

    private static TableCatalogue Table(string schema, string nom, ColonneCatalogue[] colonnes, CleEtrangereCatalogue[]? fks = null, UniciteCatalogue[]? unicites = null,
        string[]? checks = null) =>
        new(schema, nom,
            [Col("id", "uuid", defaut: "uuidv7()"), .. colonnes, .. AuditEtSuppression.Select(a => Col(a, a.EndsWith("_le", StringComparison.Ordinal) ? "timestamp with time zone" : a == "est_supprime" ? "boolean" : "uuid", a is not ("cree_le" or "est_supprime")))],
            ["id"], fks ?? [], unicites ?? [], checks ?? []);

    private static CleEtrangereCatalogue Fk(string table, string colonne, string schemaCible, string cible, string suppression = "RESTRICT") =>
        new($"{table}_{colonne}_fkey", [colonne], schemaCible, cible, ["id"], suppression);

    /// <summary>org.entite (réflexive parent_id, énumération niveau), org.agent (FK entite_id NOT NULL), org.competence, org.agent_competence (porteuse :
    /// unicité sur la paire + niveau), org.agent_role (pure) ; projet.projet référencé par projet.membre (porteuse vers un autre schéma).</summary>
    private static List<TableCatalogue> Catalogue() =>
    [
        Table("org", "entite", [Col("code", "character varying(30)"), Col("libelle", "character varying(200)"), Col("niveau", "character varying(20)", defaut: "'SERVICE'::character varying"),
                Col("parent_id", "uuid", nullable: true)],
            [Fk("entite", "parent_id", "org", "entite")], [new UniciteCatalogue("ux_entite_code", ["code"])],
            ["CHECK (((niveau)::text = ANY ((ARRAY['DIRECTION'::character varying, 'DIVISION'::character varying, 'SERVICE'::character varying])::text[])))",
             "CHECK (((parent_id IS NULL) OR (parent_id <> id)))"]),
        Table("org", "agent", [Col("matricule", "character varying(30)"), Col("nom", "character varying(100)"), Col("entite_id", "uuid"),
                Col("capacite", "numeric(5,2)", defaut: "40"), Col("tags", "text[]", defaut: "'{}'::text[]")],
            [Fk("agent", "entite_id", "org", "entite")]),
        Table("org", "competence", [Col("code", "character varying(30)"), Col("libelle", "character varying(150)")]),
        Table("org", "agent_competence", [Col("agent_id", "uuid"), Col("competence_id", "uuid"), Col("niveau", "smallint")],
            [Fk("agent_competence", "agent_id", "org", "agent", "CASCADE"), Fk("agent_competence", "competence_id", "org", "competence", "CASCADE")],
            [new UniciteCatalogue("ux_agent_competence", ["agent_id", "competence_id"])]),
        Table("org", "agent_role", [Col("agent_id", "uuid"), Col("role_id", "uuid")],
            [Fk("agent_role", "agent_id", "org", "agent"), Fk("agent_role", "role_id", "org", "competence")]),
        Table("projet", "projet", [Col("code", "character varying(30)"), Col("intitule", "character varying(200)")]),
        Table("projet", "membre", [Col("agent_id", "uuid"), Col("projet_id", "uuid"), Col("role", "character varying(20)")],
            [Fk("membre", "agent_id", "org", "agent"), Fk("membre", "projet_id", "projet", "projet", "CASCADE")],
            [new UniciteCatalogue("ux_membre", ["projet_id", "agent_id"])]),
        // 2 FK sans unicité sur la paire et avec une colonne métier : entité (historique d'un rattachement).
        Table("org", "rattachement", [Col("agent_id", "uuid"), Col("entite_id", "uuid"), Col("date_debut", "date")],
            [Fk("rattachement", "agent_id", "org", "agent"), Fk("rattachement", "entite_id", "org", "entite")]),
    ];

    private static ModeleDomaine Transformer() => RetroIngenierieMcd.Transformer(Catalogue(), "Retro", "Acme");

    [Fact]
    public void Tables_d_association_reconnues_en_N_N_pure_et_porteuse_les_autres_en_entites()
    {
        var m = Transformer();
        m.Modules.Select(x => (x.Code, x.SchemaBd)).Should().Equal(("ORG", "org"), ("PROJET", "projet"));
        // Espace de noms relatif au namespace racine (convention du générateur : {racine}.Backend.Entities.{module}).
        m.Modules.Select(x => x.Namespace).Should().Equal("Org", "Projet");
        m.Modules.SelectMany(x => x.Entites).Select(e => e.NomTechnique).Should().BeEquivalentTo("agent", "competence", "entite", "projet", "rattachement");

        var nn = m.Associations.Where(a => a.Pattes.All(p => p.CardMax == CardinaliteMax.N)).ToDictionary(a => a.NomTechnique);
        nn.Keys.Should().BeEquivalentTo("agent_competence", "agent_role", "membre");
        nn["agent_role"].Attributs.Should().BeEmpty();
        nn["agent_role"].Pattes.Select(p => p.Role).Should().Equal(null, "role");
        nn["agent_competence"].Attributs.Select(a => (a.NomTechnique, a.TypeLogique, a.EstObligatoire)).Should().Equal(("niveau", TypeLogique.Entier, true));
        nn["agent_competence"].RegleSuppression.Should().Be(RegleSuppression.Cascade);
        // Table dans le schéma de sa 1re patte : la patte vers projet.projet passe devant celle vers org.agent.
        var entites = m.Modules.SelectMany(x => x.Entites).ToDictionary(e => e.Id, e => e.NomTechnique);
        nn["membre"].Pattes.OrderBy(p => p.Ordre).Select(p => entites[p.EntiteId]).Should().Equal("projet", "agent");
        nn["membre"].Attributs.Select(a => a.NomTechnique).Should().Equal("role");
    }

    [Fact]
    public void FK_reflexive_FK_simple_enumeration_CHECK_types_et_defauts()
    {
        var m = Transformer();
        var entites = m.Modules.SelectMany(x => x.Entites).ToDictionary(e => e.NomTechnique);
        var entite = entites["entite"];

        var parent = m.Associations.Single(a => a.NomTechnique == "fk_entite_parent");
        parent.Pattes.OrderBy(p => p.Ordre).Select(p => (p.EntiteId, p.CardMin, p.CardMax, p.Role)).Should().Equal(
            (entite.Id, (short)0, CardinaliteMax.N, "parent"), (entite.Id, (short)0, CardinaliteMax.Un, "entite"));
        var rattache = m.Associations.Single(a => a.NomTechnique == "fk_agent_entite");
        rattache.Pattes.OrderBy(p => p.Ordre).Select(p => (p.EntiteId, p.CardMin, p.CardMax, p.Role)).Should().Equal(
            (entite.Id, (short)0, CardinaliteMax.N, (string?)null), (entites["agent"].Id, (short)1, CardinaliteMax.Un, (string?)null));

        entite.Attributs.Select(a => a.NomTechnique).Should().Equal("id", "code", "libelle", "niveau");
        entite.Attributs.Single(a => a.NomTechnique == "id").Should().Match<Attribut>(a => a.EstIdentifiant && a.TypeLogique == TypeLogique.Uuid);
        entite.Attributs.Single(a => a.NomTechnique == "code").Should().Match<Attribut>(a => a.EstUnique && a.Longueur == 30 && a.EstObligatoire);
        entite.AttributLibelleId.Should().Be(entite.Attributs.Single(a => a.NomTechnique == "libelle").Id);
        entite.AvecAudit.Should().BeTrue();
        entite.AvecSuppressionLogique.Should().BeTrue();

        var niveau = entite.Attributs.Single(a => a.NomTechnique == "niveau");
        niveau.TypeLogique.Should().Be(TypeLogique.Enum);
        niveau.Longueur.Should().BeNull();
        niveau.ValeurDefaut.Should().Be("'SERVICE'");
        var enumeration = m.Modules.Single(x => x.Code == "ORG").Enumerations.Single();
        enumeration.Id.Should().Be(niveau.EnumerationId!.Value);
        enumeration.NomTechnique.Should().Be("entite_niveau");
        enumeration.ValeurEnumerations.OrderBy(v => v.Ordre).Select(v => v.Code).Should().Equal("DIRECTION", "DIVISION", "SERVICE");

        var agent = entites["agent"];
        agent.Attributs.Single(a => a.NomTechnique == "capacite").Should().Match<Attribut>(a =>
            a.TypeLogique == TypeLogique.Decimal && a.PrecisionNum == 5 && a.Echelle == 2 && a.ValeurDefaut == "40");
        agent.Attributs.Single(a => a.NomTechnique == "tags").Should().Match<Attribut>(a => a.TypeLogique == TypeLogique.Json && a.ValeurDefaut == null);
        agent.AttributLibelleId.Should().Be(agent.Attributs.Single(a => a.NomTechnique == "nom").Id);
    }

    [Fact]
    public void Le_modele_produit_est_coherent_et_redonne_les_memes_tables_et_colonnes_de_FK()
    {
        var m = Transformer();
        ControleCoherence.Controler(m).Where(d => d.Gravite == GraviteDefaut.Erreur).Should().BeEmpty();

        var mld = TransformationMcdMld.Calculer(m);
        mld.Select(t => $"{t.Schema}.{t.Nom}").Should().BeEquivalentTo(Catalogue().Select(t => $"{t.Schema}.{t.Nom}"));
        foreach (var t in Catalogue())
        {
            mld.Single(x => x.Schema == t.Schema && x.Nom == t.Nom).Colonnes.Select(c => c.Nom)
                .Should().BeEquivalentTo(t.Colonnes.Select(c => c.Nom), $"la table {t.Schema}.{t.Nom} doit garder ses colonnes");
        }
    }

    [Theory]
    [InlineData("'A'::character varying", "'A'")]
    [InlineData("'l''x'::text", "'l''x'")]
    [InlineData("now()", "now()")]
    [InlineData("(0)::numeric", "0")]
    [InlineData("'{}'::text[]", null)]
    [InlineData("(probabilite * impact)", null)]
    [InlineData("nextval('s'::regclass)", null)]
    public void Defauts_hors_liste_blanche_ecartes(string expression, string? attendu) => RetroIngenierieMcd.Defaut(expression).Should().Be(attendu);
}
