using FluentAssertions;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Test de validation P14-T05 : une page générée (formulaire d'édition) respecte l'ordre des champs de la fiche écran et ses contraintes effectives
/// (obligatoire hérité de l'attribut) ; sans fiche, la sortie est strictement inchangée.
/// </summary>
public sealed class FicheEcranGenerationTests
{
    private const string Edition = "src/Ecole-Front/Pages/Scolarite/EtudiantEdition.razor";

    private static string Page(ModeleDomaine modele, IReadOnlyList<Ecran>? ecrans) =>
        MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, TemplatesEmbarques.Tous, ecrans: ecrans).Fichiers.Single(f => f.Chemin == Edition).Contenu;

    private static Ecran Fiche(ModeleDomaine modele, params (string Attribut, bool Obligatoire)[] champs)
    {
        var etudiant = modele.Modules.SelectMany(m => m.Entites).Single(e => e.NomTechnique == "etudiant");
        var ecran = new Ecran { ProjetId = modele.ProjetId, Numero = 1, Nom = "Fiche étudiant", EntiteId = etudiant.Id };
        short ordre = 0;
        foreach (var (nom, obligatoire) in champs)
        {
            var a = etudiant.Attributs.Single(x => x.NomTechnique == nom);
            ecran.Champs.Add(new ChampEcran { EcranId = ecran.Id, Ordre = ++ordre, Libelle = nom, NomTechnique = nom, AttributId = a.Id, Attribut = a, EstObligatoire = obligatoire });
        }

        return ecran;
    }

    [Fact]
    public void La_page_generee_respecte_l_ordre_de_la_fiche_et_les_contraintes_heritees()
    {
        var modele = ModeleExempleBackend.Construire();
        // Ordre du modèle : nom, biographie, age (puis les autres). La fiche l'inverse.
        var page = Page(modele, [Fiche(modele, ("age", false), ("biographie", true), ("nom", false))]);

        var age = page.IndexOf("id=\"champ-Age\"", StringComparison.Ordinal);
        var biographie = page.IndexOf("id=\"champ-Biographie\"", StringComparison.Ordinal);
        var nom = page.IndexOf("id=\"champ-Nom\"", StringComparison.Ordinal);
        var reste = page.IndexOf("id=\"champ-Boursier\"", StringComparison.Ordinal);
        age.Should().BeGreaterThan(0);
        age.Should().BeLessThan(biographie);
        biographie.Should().BeLessThan(nom);
        nom.Should().BeLessThan(reste, "les attributs absents de la fiche suivent, dans l'ordre du modèle");

        // « nom » est obligatoire dans le modèle : exigence héritée même si la fiche ne le dit pas ; « biographie » est rendue plus stricte par la fiche.
        page[age..biographie].Should().NotContain("aria-required");
        page[biographie..nom].Should().Contain("aria-required=\"true\"");
        page[nom..reste].Should().Contain("aria-required=\"true\"");
    }

    [Fact]
    public void Sans_fiche_la_sortie_est_inchangee()
    {
        var modele = ModeleExempleBackend.Construire();
        var reference = Page(modele, null);
        Page(modele, []).Should().Be(reference);
        reference.IndexOf("id=\"champ-Nom\"", StringComparison.Ordinal).Should().BeLessThan(reference.IndexOf("id=\"champ-Age\"", StringComparison.Ordinal));

        // Une fiche liée à une autre entité ne change rien non plus.
        var autre = new Ecran { ProjetId = modele.ProjetId, Numero = 2, Nom = "Autre", EntiteId = Guid.CreateVersion7() };
        Page(modele, [autre]).Should().Be(reference);
    }

    [Fact]
    public void Le_modele_de_rendu_est_deterministe_avec_une_fiche()
    {
        var modele = ModeleExempleBackend.Construire();
        var ecrans = new[] { Fiche(modele, ("nom", false), ("age", false)) };
        Page(modele, ecrans).Should().Be(Page(modele, ecrans));
    }
}
