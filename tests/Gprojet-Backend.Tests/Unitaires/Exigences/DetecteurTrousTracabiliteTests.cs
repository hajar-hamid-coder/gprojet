using Gprojet.Backend.Common;
using System.Text;
using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Orchestration.Exigences;
using Gprojet.Backend.Services.Exigences;

namespace Gprojet.Backend.Tests.Unitaires.Exigences;

/// <summary>Détection des trous de traçabilité (P14-T06, fonction pure), marque GitLab et export CSV.</summary>
public sealed class DetecteurTrousTracabiliteTests
{
    private static readonly Guid Entite1 = Guid.CreateVersion7();

    private static ExigenceTracee Exg(int numero, StatutExigence statut = StatutExigence.Validee, TypeExigence type = TypeExigence.Fonctionnelle) =>
        new(Guid.CreateVersion7(), numero, $"Exigence {numero}", type, statut);

    private static EcranTrace Ecr(int numero, Guid? entite = null) => new(Guid.CreateVersion7(), numero, $"Écran {numero}", entite, entite is null ? null : "dossier", entite is null ? null : "Dossier");

    private static LienTrace L(ExigenceTracee e, TypeLienTracabilite type, Guid cible) => new(e.Id, type, cible, "C", "L");

    private static IEnumerable<LienTrace> Complets(ExigenceTracee e, EcranTrace ecran) =>
        [L(e, TypeLienTracabilite.Ecran, ecran.Id), L(e, TypeLienTracabilite.Entite, Entite1), L(e, TypeLienTracabilite.Ticket, Guid.CreateVersion7())];

    [Fact]
    public void Matrice_complete_aucun_trou()
    {
        var e = Exg(1);
        var ecran = Ecr(1, Entite1);
        DetecteurTrousTracabilite.Detecter(new([e], [ecran], [.. Complets(e, ecran)])).Should().BeEmpty();
    }

    [Fact]
    public void Trois_trous_connus_exactement_dans_un_ordre_deterministe()
    {
        var complete = Exg(1);
        var sansEcran = Exg(2);
        var sansTicket = Exg(3, StatutExigence.AValider);
        var (e1, e2, orphelin) = (Ecr(1, Entite1), Ecr(2), Ecr(3));
        var liens = Complets(complete, e1)
            .Concat([L(sansEcran, TypeLienTracabilite.Entite, Entite1), L(sansEcran, TypeLienTracabilite.Ticket, Guid.CreateVersion7())])
            .Concat([L(sansTicket, TypeLienTracabilite.Ecran, e2.Id), L(sansTicket, TypeLienTracabilite.Entite, Entite1)])
            .ToList();

        var trous = DetecteurTrousTracabilite.Detecter(new([sansTicket, complete, sansEcran], [orphelin, e2, e1], liens));

        trous.Select(t => (t.Type, t.ObjetId, t.Code)).Should().Equal(
            (TypeTrouTracabilite.ExigenceSansEcran, sansEcran.Id, "EXG-002"),
            (TypeTrouTracabilite.ExigenceSansTicket, sansTicket.Id, "EXG-003"),
            (TypeTrouTracabilite.EcranSansExigence, orphelin.Id, "ECR-003"));
        DetecteurTrousTracabilite.Detecter(new([complete, sansEcran, sansTicket], [e1, e2, orphelin], liens)).Should().Equal(trous, "même résultat quel que soit l'ordre d'entrée");
    }

    [Theory]
    [InlineData(StatutExigence.Brouillon)]
    [InlineData(StatutExigence.Rejetee)]
    [InlineData(StatutExigence.Obsolete)]
    public void Statut_exclu_ni_trou_ni_couverture(StatutExigence statut)
    {
        var exclue = Exg(1, statut);
        var ecran = Ecr(1);
        var trous = DetecteurTrousTracabilite.Detecter(new([exclue], [ecran], [L(exclue, TypeLienTracabilite.Ecran, ecran.Id)]));
        trous.Should().ContainSingle().Which.Type.Should().Be(TypeTrouTracabilite.EcranSansExigence, "un lien depuis une exigence exclue ne couvre pas l'écran");
    }

    [Fact]
    public void Non_fonctionnelle_sans_ecran_ni_entite_seul_le_ticket_est_exige_et_jamais_de_trou_test()
    {
        var nf = Exg(1, type: TypeExigence.NonFonctionnelle);
        DetecteurTrousTracabilite.Detecter(new([nf], [], [])).Should().ContainSingle().Which.Type.Should().Be(TypeTrouTracabilite.ExigenceSansTicket);
        DetecteurTrousTracabilite.TestsModelises.Should().BeFalse();
        DetecteurTrousTracabilite.Detecter(new([Exg(2)], [], [])).Should().NotContain(t => t.Type == TypeTrouTracabilite.ExigenceSansTest);
    }

    [Fact]
    public void Entite_d_un_ecran_sans_exigence()
    {
        var e = Exg(1);
        var ecran = Ecr(1, Entite1);
        var liens = new[] { L(e, TypeLienTracabilite.Ecran, ecran.Id), L(e, TypeLienTracabilite.Ticket, Guid.CreateVersion7()) };
        DetecteurTrousTracabilite.Detecter(new([e], [ecran], liens)).Select(t => t.Type)
            .Should().Equal(TypeTrouTracabilite.ExigenceSansEntite, TypeTrouTracabilite.EntiteSansExigence);
    }

    [Fact]
    public void Marque_gitlab_ne_retient_que_les_merge_requests()
    {
        var texte = "MR\nhttps://x\n[gitlab:groupe/app!12] [gitlab:0123abcd] [gitlab:pipeline:3:9] [gitlab:groupe/app!12] [gitlab:a/b!7]";
        MarqueGitlab.MergeRequests(texte).Should().Equal("groupe/app!12", "a/b!7");
        MarqueGitlab.Formater("a/b!7").Should().Be("[gitlab:a/b!7]");
    }

    [Theory]
    [InlineData("simple", "simple")]
    [InlineData("=cmd|' /C calc'!A0", "'=cmd|' /C calc'!A0")]
    [InlineData("+1", "'+1")]
    [InlineData("-1", "'-1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("\tx", "'\tx")]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("dit \"oui\"", "\"dit \"\"oui\"\"\"")]
    [InlineData("deux\nlignes", "\"deux\nlignes\"")]
    [InlineData("\r=x", "\"'\r=x\"")]
    public void Cellule_csv_neutralise_les_formules_et_echappe(string valeur, string attendu) =>
        ExportCsvTracabilite.Cellule(valeur).Should().Be(attendu);

    [Fact]
    public void Export_csv_bom_entetes_crlf_et_nom_assaini()
    {
        var ligne = new LigneTracabiliteDto(Guid.NewGuid(), 1, "=HYPERLINK(\"x\")", TypeDeExigence.Fonctionnelle, StatutDeExigence.Validee, StatutDeCouverture.Couverte,
            [new("ECR-001", "É", Guid.NewGuid())], [], [new("T-1", "t", Guid.NewGuid()), new("T-2", "t", Guid.NewGuid())], [], []);
        var octets = ExportCsvTracabilite.Generer(new MatriceTracabiliteDto(Guid.NewGuid(), [ligne], [], 0));

        octets.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        var lignes = Encoding.UTF8.GetString(octets, 3, octets.Length - 3).Split("\r\n");
        lignes[0].Should().Be("Exigence;Titre;Type;Statut;Couverture;Cas d'utilisation;Écrans;Entités;Tickets;Tests;Merge requests;Règles de gestion");
        lignes[1].Should().Be("EXG-001;\"'=HYPERLINK(\"\"x\"\")\";Fonctionnelle;Validée;Couverte;non disponible;ECR-001;;T-1, T-2;non disponible;;");
        ExportCsvTracabilite.NomFichier("PRJ/../2026 \"x\"").Should().Be("tracabilite-PRJ____2026__x.csv");
        ExportCsvTracabilite.NomFichier("***").Should().Be("tracabilite-projet.csv");
    }
}
