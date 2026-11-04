using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Régressions des corrections du rendu révélées par le dogfooding (P11-T07, docs/modules/generation.md) : chaque cas reproduit, sur le modèle
/// d'exemple, une construction du modèle de la plateforme qui ne compilait pas. La compilation du squelette complet : <c>DogfoodingGenerationTests</c>.
/// </summary>
public sealed class TemplatesDogfoodingTests
{
    private static ResultatGeneration Generer(ModeleDomaine modele)
    {
        var resultat = MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, TemplatesEmbarques.Tous);
        resultat.Erreurs.Should().BeEmpty();
        return resultat;
    }

    private static string Contenu(ResultatGeneration resultat, string chemin) => resultat.Fichiers.Single(f => f.Chemin == chemin).Contenu;

    [Fact]
    public void Code_de_valeur_qui_ne_commence_pas_par_une_lettre_donne_un_membre_Valeur_prefixe()
    {
        // Plateforme : patte.card_max (codes « 1 » et « N »).
        var modele = ModeleExempleBackend.Construire();
        var niveau = modele.Modules.SelectMany(m => m.Enumerations).Single();
        niveau.ValeurEnumerations.Add(new ValeurEnumeration { EnumerationId = niveau.Id, Code = "1", Libelle = "Premier cycle", Ordre = 4 });

        var resultat = Generer(modele);

        Contenu(resultat, "src/Ecole-Backend/Entities/Scolarite/Niveau.g.cs").Should().Contain("\n    Valeur1,\n").And.Contain("\n    Licence,\n");
        Contenu(resultat, "src/Ecole-Backend/Contracts/Scolarite/Niveau.g.cs").Should().Contain("\n    Valeur1,\n");
        Contenu(resultat, "src/Ecole-Backend/Repositories/Configurations/Scolarite/NiveauConversion.g.cs")
            .Should().Contain("Niveau.Valeur1 => \"1\",").And.Contain("\"1\" => Niveau.Valeur1,");
    }

    [Fact]
    public void Attribut_version_ne_masque_pas_le_jeton_de_concurrence_qui_devient_VersionLigne()
    {
        // Plateforme : modele_domaine.version, diagramme.version, template_generation.version.
        var sans = Generer(ModeleExempleBackend.Construire());
        Contenu(sans, "src/Ecole-Backend/Contracts/Scolarite/EtudiantDto.g.cs").Should().Contain("uint Version)").And.NotContain("VersionLigne");

        var modele = ModeleExempleBackend.Construire();
        var etudiant = modele.Modules.SelectMany(m => m.Entites).Single(e => e.NomTechnique == "etudiant");
        etudiant.Attributs.Add(new Attribut { EntiteId = etudiant.Id, Nom = "version", NomTechnique = "version", TypeLogique = TypeLogique.Entier, Ordre = 50 });

        var resultat = Generer(modele);

        Contenu(resultat, "src/Ecole-Backend/Contracts/Scolarite/EtudiantDto.g.cs").Should().Contain("int? Version,").And.Contain("uint VersionLigne)");
        Contenu(resultat, "src/Ecole-Backend/Contracts/Scolarite/ModifierEtudiantDto.g.cs").Should().Contain("int? Version,").And.Contain("uint VersionLigne)");
        Contenu(resultat, "src/Ecole-Backend/Mapping/Scolarite/EtudiantMapper.g.cs").Should().Contain("nameof(EtudiantDto.VersionLigne)");
        Contenu(resultat, "src/Ecole-Backend/Orchestration/Scolarite/EtudiantOrchestrator.g.cs").Should().Contain("depot.AppliquerVersionAttendue(entite, dto.VersionLigne);");
        Contenu(resultat, "src/Ecole-Front/Models/Scolarite/EtudiantFormulaire.g.cs").Should().Contain("public uint VersionLigne { get; set; }")
            .And.Contain("VersionLigne = d.VersionLigne");
    }

    [Fact]
    public void Deux_associations_vers_la_meme_cible_donnent_des_navigations_distinctes_par_role_puis_par_association()
    {
        // Plateforme : agent (0,N) — projet via chef_projet_id et createur_id : deux collections « Projets » sur Agent.
        var modele = ModeleExempleBackend.Construire();
        var entites = modele.Modules.SelectMany(m => m.Entites).ToDictionary(e => e.NomTechnique);
        var supplee = new Association { ModeleId = modele.Id, Nom = "supplee", NomTechnique = "supplee" };
        supplee.Pattes.Add(new Patte { AssociationId = supplee.Id, EntiteId = entites["enseignant"].Id, CardMin = 0, CardMax = CardinaliteMax.N, Role = "suppleant", Ordre = 1 });
        supplee.Pattes.Add(new Patte { AssociationId = supplee.Id, EntiteId = entites["cours"].Id, CardMin = 0, CardMax = CardinaliteMax.Un, Ordre = 2 });
        modele.Associations.Add(supplee);

        var resultat = Generer(modele);

        Contenu(resultat, "src/Ecole-Backend/Entities/Personnel/Enseignant.g.cs").Should().Contain("public ICollection<Cours> CoursEnseigne { get; } = [];")
            .And.Contain("public ICollection<Cours> CoursSuppleant { get; } = [];").And.NotContain("ICollection<Cours> Cours {");
        var configuration = Contenu(resultat, "src/Ecole-Backend/Repositories/Configurations/Scolarite/CoursConfiguration.g.cs");
        configuration.Should().Contain("x => x.CoursEnseigne").And.Contain("x => x.CoursSuppleant");
        Contenu(resultat, "src/Ecole-Backend/Entities/Scolarite/Cours.g.cs").Should().Contain(" Suppleant {").And.Contain(" Enseignant {");

        // Sans collision, le nom brut est gardé (modèle d'exemple inchangé).
        Contenu(Generer(ModeleExempleBackend.Construire()), "src/Ecole-Backend/Entities/Personnel/Enseignant.g.cs")
            .Should().Contain("public ICollection<Cours> Cours { get; } = [];");
    }
}
