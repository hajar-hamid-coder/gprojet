using FluentAssertions;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Tests.Unitaires.Generation;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Surcharge des templates du générateur en base (P11-T01) : template de la configuration du projet &gt; template global (<c>config_id</c> NULL)
/// &gt; template embarqué ; un template d'une autre configuration est ignoré ; correspondances de types lues dans <c>modelisation.correspondance_type</c>.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class GenerationSurchargeTests(PgTestFixture pg)
{
    private async Task ExecuterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    /// <summary>Projet minimal (entité, agent, type) avec sa configuration de génération ; rend (projet, configuration).</summary>
    private async Task<(Guid Projet, Guid Config)> SemerProjetAsync()
    {
        var (projet, config, entite, agent, type) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var s = projet.ToString("N")[^12..];
        await ExecuterAsync($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{entite}', 'GE{s}', 'D', 'DIRECTION', '{entite:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{agent}', 'GA{s}', 'Chef', 'P', 'g{s}@x.ma', '{entite}');
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'G{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PG-{s}', 'Projet généré', '{type}', '{agent}', '{entite}', '{entite:N}');
            INSERT INTO modelisation.config_generation (id, projet_id, branche_cible) VALUES ('{config}', '{projet}', 'generation/{s}');
            """);
        return (projet, config);
    }

    private static string Template(Guid? config, string nom, string portee, string chemin, string contenu, int version = 1) =>
        $"INSERT INTO modelisation.template_generation (config_id, couche, portee, nom, chemin_sortie, contenu, version) VALUES " +
        $"({(config is { } c ? $"'{c}'" : "NULL")}, 'DTO', '{portee}', '{nom}', '{chemin}', '{contenu}', {version});";

    /// <summary>Modèle à 2 entités rendu cohérent (le service bloque une entité sans identifiant) : code et libellé identifiants.</summary>
    private static Entities.Modelisation.ModeleDomaine Modele(Guid? projet = null)
    {
        var modele = MoteurGenerationTests.ModeleDeuxEntites(projet);
        foreach (var e in modele.Modules.SelectMany(m => m.Entites))
        {
            e.Attributs.First().EstIdentifiant = true;
        }

        return modele;
    }

    [Fact]
    public async Task Surcharge_projet_puis_globale_puis_embarquee_et_types_lus_en_base()
    {
        var (projet, config) = await SemerProjetAsync();
        var (autre, autreConfig) = await SemerProjetAsync();
        var s = projet.ToString("N")[^8..];
        await ExecuterAsync(string.Concat(
            // Surcharge globale d'un template embarqué de portée MODELE (DbContext), puis surcharge du même nom par le projet.
            Template(null, "backend-commun-contexte", "MODELE", "global/schemas.sql", "global"),
            Template(config, "backend-commun-contexte", "MODELE", "projet/schemas.sql", "-- {{ config.branche_cible }} {{ modele.nom }}"),
            // Template global sans homologue embarqué : ajouté ; version la plus haute retenue.
            Template(null, $"it-{s}", "ENTITE", $"it-{s}/{{{{ entite.classe }}}}.txt", "v1", version: 1),
            Template(null, $"it-{s}", "ENTITE", $"it-{s}/{{{{ entite.classe }}}}.txt", "{{ for a in entite.attributs }}{{ a.type_cs }} {{ a.type_sql }};{{ end }}", version: 2),
            // Template d'une autre configuration : ignoré.
            Template(autreConfig, "backend-entite", "ENTITE", "autre/{{ entite.classe }}.cs", "autre")));

        await using var db = pg.Contexte();
        var service = new GenerationService(new GenerationRepository(db));

        var resultat = await service.GenererAsync(Modele(projet));
        var resultatAutre = await service.GenererAsync(Modele(autre));

        resultat.Erreurs.Should().BeEmpty();
        resultat.Fichiers.Select(f => f.Chemin).Should().Contain(["projet/schemas.sql", "src/Demo-Backend/Entities/Projets/Projet.g.cs", $"it-{s}/Projet.txt", $"it-{s}/Travail.txt"])
            .And.NotContain(c => c.StartsWith("global/", StringComparison.Ordinal) || c.StartsWith("autre/", StringComparison.Ordinal)
                                 || c == "src/Demo-Backend/Repositories/DemoDbContext.g.cs");
        resultat.Fichiers.Single(f => f.Chemin == "projet/schemas.sql").Contenu.Should().Be($"-- generation/{projet.ToString("N")[^12..]} Démo");
        resultat.Fichiers.Single(f => f.Chemin == $"it-{s}/Travail.txt").Contenu.Should().Be("string varchar(100);decimal? numeric(5,2);");
        resultat.Fichiers.Single(f => f.Chemin == $"it-{s}/Projet.txt").Contenu.Should().Be("string varchar(30);string varchar(250);DateOnly? date;StatutProjet varchar(30);");

        resultatAutre.Erreurs.Should().BeEmpty();
        resultatAutre.Fichiers.Select(f => f.Chemin).Should().Contain(["global/schemas.sql", "autre/Projet.cs", "autre/Travail.cs"])
            .And.NotContain(["projet/schemas.sql", "src/Demo-Backend/Entities/Projets/Projet.g.cs"]);
    }

    [Fact]
    public async Task Modele_incoherent_bloque_la_generation()
    {
        var modele = Modele();
        modele.Associations.First().Pattes.Clear();

        await using var db = pg.Contexte();
        var resultat = await new GenerationService(new GenerationRepository(db)).GenererAsync(modele);

        resultat.Fichiers.Should().BeEmpty();
        resultat.Erreurs.Should().NotBeEmpty().And.OnlyContain(e => e.Template == "coherence");
    }
}
