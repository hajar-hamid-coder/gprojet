using FluentAssertions;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Orchestration.Cadrage;
using Gprojet.Backend.Services.Cadrage;

namespace Gprojet.Backend.Tests.Unitaires.Cadrage;

public sealed class CatalogueEtNoteTests
{
    [Fact]
    public void Le_catalogue_contient_les_six_modeles_avec_leurs_colonnes_exactes()
    {
        var attendu = new Dictionary<TypeDAtelier, string[]>
        {
            [TypeDAtelier.Swot] = ["FORCES", "FAIBLESSES", "OPPORTUNITES", "MENACES"],
            [TypeDAtelier.CinqPourquoi] = ["POURQUOI_1", "POURQUOI_2", "POURQUOI_3", "POURQUOI_4", "POURQUOI_5", "CAUSE_RACINE"],
            [TypeDAtelier.Persona] = ["PROFIL", "OBJECTIFS", "FRUSTRATIONS", "BESOINS", "SCENARIO"],
            [TypeDAtelier.LeanCanvas] = ["PROBLEME", "SEGMENTS_CLIENTS", "PROPOSITION_VALEUR", "SOLUTION", "CANAUX", "FLUX_REVENUS", "STRUCTURE_COUTS", "INDICATEURS_CLES", "AVANTAGE_CONCURRENTIEL"],
            [TypeDAtelier.Moscow] = ["MUST", "SHOULD", "COULD", "WONT"],
            [TypeDAtelier.PartiesPrenantes] = ["GERER_DE_PRES", "SATISFAIRE", "INFORMER", "SURVEILLER"],
        };
        CatalogueModelesAtelier.Modeles.Select(m => m.Type).Should().BeEquivalentTo(attendu.Keys);
        foreach (var (type, colonnes) in attendu)
        {
            CatalogueModelesAtelier.Pour(type)!.Colonnes.Select(c => c.Code).Should().Equal(colonnes);
        }

        CatalogueModelesAtelier.Pour(TypeDAtelier.Libre).Should().BeNull();
    }

    private static Projet UnProjet(string? description = "Moderniser le guichet") =>
        new() { Code = "PRJ/2026 <x>", Intitule = "Portail", Description = description };

    private static SessionAtelier Session(TypeAtelier type, StatutSessionAtelier statut = StatutSessionAtelier.Terminee) =>
        new() { Titre = "S", TypeAtelier = type, Statut = statut, EstAnonyme = true };

    [Fact]
    public void La_note_contient_toutes_les_sections_dans_l_ordre_et_aucune_donnee_quand_vide()
    {
        var md = NoteCadrage.Generer(UnProjet(null), [], [], []);
        var positions = NoteCadrage.Sections.Select(s => md.IndexOf(s, StringComparison.Ordinal)).ToList();
        positions.Should().OnlyContain(p => p >= 0).And.BeInAscendingOrder();
        NoteCadrage.Sections.Should().HaveCount(7);
        md.Split(NoteCadrage.AucuneDonnee).Length.Should().Be(8, "les sept sections sont vides");
    }

    [Fact]
    public void La_note_echappe_un_contenu_hostile_sur_une_seule_ligne_et_ne_montre_aucun_auteur()
    {
        var hostile = "<script>alert(1)</script>\n# Faux titre\n![img](http://evil/x.png) [lien](javascript:alert(1)) https://evil.example";
        var idee = new Idee { Numero = 1, Titre = hostile, Statut = StatutIdee.Retenue, Reach = 10, Impact = 1, Confiance = 1, Effort = 2, Auteur = new Agent { Prenom = "Aya", Nom = "Alami" } };
        var postIt = new PostIt { Libelle = hostile, Groupe = "MENACES", Auteur = new Agent { Prenom = "Karim", Nom = "Idrissi" } };
        var md = NoteCadrage.Generer(UnProjet(hostile), Priorisation.Classer([idee], MethodeClassement.Rice), [], [new AtelierAvecPostIts(Session(TypeAtelier.Swot), [postIt])]);

        md.Should().NotContain("<script>").And.NotContain("](").And.NotContain("\n# Faux").And.NotContain("https://").And.NotContain("Idrissi").And.NotContain("Alami");
        md.Split('\n').Where(l => l.StartsWith('#')).Should().OnlyContain(l => l.StartsWith("# Note de cadrage") || l.StartsWith("## "), "aucun titre injecté");
        md.Should().Contain("score RICE : 5.00").And.Contain("Menaces :");
    }

    [Fact]
    public void La_note_ne_reprend_que_les_idees_retenues_les_exigences_must_et_les_colonnes_utiles()
    {
        var retenue = new Idee { Numero = 1, Titre = "Retenue", Statut = StatutIdee.Retenue };
        var proposee = new Idee { Numero = 2, Titre = "Proposee", Statut = StatutIdee.Proposee };
        var must = new Exigence { Numero = 1, Titre = "Indispensable", Priorite = PrioriteExigence.Must, Statut = StatutExigence.Brouillon };
        var could = new Exigence { Numero = 2, Titre = "Facultative", Priorite = PrioriteExigence.Could, Statut = StatutExigence.Brouillon };
        var swot = new AtelierAvecPostIts(Session(TypeAtelier.Swot), [new PostIt { Libelle = "Notre force", Groupe = "FORCES" }, new PostIt { Libelle = "Notre faiblesse", Groupe = "FAIBLESSES" }]);
        var md = NoteCadrage.Generer(UnProjet(), Priorisation.Classer([retenue, proposee], MethodeClassement.Rice), [must, could], [swot]);

        md.Should().Contain("IDE-001").And.NotContain("Proposee").And.Contain("Indispensable").And.NotContain("Facultative");
        md.Should().Contain("Notre faiblesse").And.NotContain("Notre force", "seules les faiblesses et menaces sont des risques");
        md.Should().Contain("1 idée(s) proposée(s) à arbitrer").And.Contain("2 exigence(s) en brouillon à valider");
    }

    [Fact]
    public void Le_nom_de_fichier_est_assaini() =>
        NoteCadrage.NomFichier("../PRJ 2026\"<x>\r\n").Should().MatchRegex("^note-de-cadrage-[A-Za-z0-9_-]+\\.md$");
}
