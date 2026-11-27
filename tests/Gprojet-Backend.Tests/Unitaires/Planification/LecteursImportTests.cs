using System.Text;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification.Importation;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>Lecture des fichiers sources (P16-T06) : CSV, JSON borné, neutralisation des formules, correspondance des statuts.</summary>
public sealed class LecteursImportTests
{
    private static byte[] Octets(string s) => Encoding.UTF8.GetBytes(s);

    [Fact]
    public void Csv_gere_guillemets_retours_a_la_ligne_et_separateur_detecte()
    {
        var lignes = LecteurCsv.Lire("a;b;c\r\n1;\"x;y\";\"l1\nl2 \"\"q\"\"\"\r\n\r\n");
        lignes.Should().HaveCount(2);
        lignes[1].Should().Equal("1", "x;y", "l1\nl2 \"q\"");
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+cmd", "'+cmd")]
    [InlineData("-2+3", "'-2+3")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("normal", "normal")]
    public void Texte_commencant_par_un_operateur_de_formule_est_neutralise(string entree, string attendu) =>
        LecteursImport.Nettoyer(entree, 100).Should().Be(attendu);

    [Fact]
    public void Texte_est_borne_et_sans_caracteres_de_controle() =>
        LecteursImport.Nettoyer("a\u0000b" + new string('x', 500), 10).Should().Be("ab" + new string('x', 8));

    [Fact]
    public void Jira_CSV_lit_les_colonnes_usuelles_et_convertit_les_secondes_en_heures()
    {
        var r = LecteursImport.Lire(TypeFichierImport.Table, Octets("Summary,Issue key,Status,Original Estimate,Labels,Labels\nA,P-1,Done,5400,,x\n"), null);
        r.Elements.Should().ContainSingle().Which.Should().Match<ElementSource>(e => e.Cle == "P-1" && e.Titre == "A" && e.Statut == "Done" && e.EstimationH == 1.5m);
    }

    [Fact]
    public void Json_trop_profond_ou_invalide_est_refuse()
    {
        var profond = "{\"issues\":" + string.Concat(Enumerable.Repeat("[", 50)) + string.Concat(Enumerable.Repeat("]", 50)) + "}";
        var act = () => LecteursImport.Lire(TypeFichierImport.Table, Octets(profond), null);
        act.Should().Throw<RequeteInvalideException>();
        var act2 = () => LecteursImport.Lire(TypeFichierImport.Table, Octets("{\"issues\":[{"), null);
        act2.Should().Throw<RequeteInvalideException>();
    }

    [Fact]
    public void Statuts_explicite_puis_nom_puis_categorie_puis_defaut()
    {
        var wf = new Workflow();
        StatutWorkflow S(string code, string libelle, CategorieStatut cat, short ordre, bool initial = false) =>
            new() { Code = code, Libelle = libelle, Categorie = cat, Ordre = ordre, EstInitial = initial, Workflow = wf };
        List<StatutWorkflow> statuts =
        [
            S("A_FAIRE", "À faire", CategorieStatut.AFaire, 1, true), S("EN_COURS", "En cours", CategorieStatut.EnCours, 2),
            S("EN_REVUE", "En revue", CategorieStatut.EnCours, 3), S("TERMINEE", "Terminée", CategorieStatut.Termine, 4),
        ];
        var explicite = new Dictionary<string, string> { ["Waiting"] = "EN_REVUE", ["Won't do"] = "TERMINE" };

        CorrespondanceStatuts.Resoudre("Waiting", statuts, explicite).Should().Match<(StatutWorkflow Statut, string Origine)>(r => r.Statut.Code == "EN_REVUE" && r.Origine == "EXPLICITE");
        CorrespondanceStatuts.Resoudre("won't do", statuts, explicite).Should().Match<(StatutWorkflow Statut, string Origine)>(r => r.Statut.Code == "TERMINEE" && r.Origine == "EXPLICITE");
        CorrespondanceStatuts.Resoudre("EN COURS", statuts, null).Should().Match<(StatutWorkflow Statut, string Origine)>(r => r.Statut.Code == "EN_COURS" && r.Origine == "NOM");
        CorrespondanceStatuts.Resoudre("Résolu", statuts, null).Should().Match<(StatutWorkflow Statut, string Origine)>(r => r.Statut.Code == "TERMINEE" && r.Origine == "CATEGORIE");
        CorrespondanceStatuts.Resoudre("In Progress", statuts, null).Statut.Code.Should().Be("EN_COURS");
        CorrespondanceStatuts.Resoudre("Backlog", statuts, null).Should().Match<(StatutWorkflow Statut, string Origine)>(r => r.Statut.Code == "A_FAIRE" && r.Origine == "DEFAUT");
        CorrespondanceStatuts.Resoudre(null, statuts, null).Origine.Should().Be("DEFAUT");
    }
}
