using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Services.Securite;

namespace Gprojet.Backend.Tests.Unitaires.Securite;

/// <summary>CVSS 3.1 (P15-T04) : scores de référence de la spécification FIRST / NVD, SLA par criticité, rapport GitLab.</summary>
public sealed class CalculCvssTests
{
    [Theory]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H", 9.8)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:C/C:H/I:H/A:H", 10.0)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:R/S:C/C:L/I:L/A:N", 6.1)]
    [InlineData("CVSS:3.1/AV:L/AC:L/PR:L/UI:N/S:U/C:H/I:H/A:H", 7.8)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:L/UI:N/S:U/C:L/I:L/A:N", 5.4)]
    [InlineData("CVSS:3.1/AV:P/AC:H/PR:H/UI:R/S:U/C:L/I:N/A:N", 1.6)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:N/I:N/A:N", 0.0)]
    public void Score_de_reference_exact(string vecteur, double attendu) => CalculCvss.Score(vecteur).Should().Be((decimal)attendu);

    [Theory]
    [InlineData("")]
    [InlineData("CVSS:3.0/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H")]
    [InlineData("CVSS:3.1/AV:X/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H")]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H")]
    [InlineData("CVSS:3.1/AV:N/AV:N/PR:N/UI:N/S:U/C:H/I:H/A:H")]
    public void Vecteur_invalide_est_refuse(string vecteur) => FluentActions.Invoking(() => CalculCvss.Score(vecteur)).Should().Throw<RequeteInvalideException>();

    [Theory]
    [InlineData(0.0, CriticiteVulnerabilite.Aucune)]
    [InlineData(3.9, CriticiteVulnerabilite.Faible)]
    [InlineData(4.0, CriticiteVulnerabilite.Moyenne)]
    [InlineData(7.0, CriticiteVulnerabilite.Elevee)]
    [InlineData(9.0, CriticiteVulnerabilite.Critique)]
    public void Criticite_selon_le_score(double score, CriticiteVulnerabilite attendue) => CalculCvss.Criticite((decimal)score).Should().Be(attendue);

    [Fact]
    public void Sla_selon_la_criticite()
    {
        var jour = new DateOnly(2026, 1, 1);
        DelaiCorrection.Echeance(CriticiteVulnerabilite.Critique, jour).Should().Be(new DateOnly(2026, 1, 8));
        DelaiCorrection.Echeance(CriticiteVulnerabilite.Elevee, jour).Should().Be(new DateOnly(2026, 1, 31));
        DelaiCorrection.Echeance(CriticiteVulnerabilite.Aucune, jour).Should().BeNull();
    }

    [Fact]
    public void Rapport_gitlab_est_normalise_et_l_empreinte_stable()
    {
        const string Json = """
            {"scanner":{"name":"Semgrep"},"vulnerabilities":[
              {"id":"a","name":"SQL injection","severity":"High","identifiers":[{"type":"cwe","value":"89"},{"type":"cve","value":"CVE-2024-12345"}],
               "location":{"file":"src/Dao.cs","start_line":42},"cvss_vectors":[{"vector":"CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H"}]},
              {"id":"b","name":"Lib","severity":"Low","location":{"dependency":{"package":{"name":"lodash"},"version":"4.0.0"},"file":"package-lock.json"}}]}
            """;
        var a = RapportGitlabSecurite.Lire(Json, SourceVulnerabilite.Sast);
        a.Should().HaveCount(2);
        a[0].Should().Match<ConstatSecurite>(c => c.Criticite == CriticiteVulnerabilite.Elevee && c.Cwe == "CWE-89" && c.Cve == "CVE-2024-12345" && c.Emplacement == "src/Dao.cs:42" && c.Outil == "Semgrep" && c.CvssVecteur != null);
        a[1].Emplacement.Should().Be("lodash@4.0.0 (package-lock.json)");
        RapportGitlabSecurite.Lire(Json, SourceVulnerabilite.Sast).Select(c => c.Empreinte).Should().Equal(a.Select(c => c.Empreinte));
        RapportGitlabSecurite.Lire(Json, SourceVulnerabilite.Dast)[0].Empreinte.Should().NotBe(a[0].Empreinte);
        FluentActions.Invoking(() => RapportGitlabSecurite.Lire("{pas du json", SourceVulnerabilite.Sast)).Should().Throw<RequeteInvalideException>();
        FluentActions.Invoking(() => RapportGitlabSecurite.Lire("{}", SourceVulnerabilite.Sast)).Should().Throw<RequeteInvalideException>();
    }
}
