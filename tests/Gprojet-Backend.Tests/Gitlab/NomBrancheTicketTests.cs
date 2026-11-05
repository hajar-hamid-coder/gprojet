using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;

namespace Gprojet.Backend.Tests.Gitlab;

public sealed class NomBrancheTicketTests
{
    [Theory]
    [InlineData("PRJ-2026-0001-T12", "Corriger l'accès à l'intranet", "feature/prj-2026-0001-t12-corriger-l-acces-a-l-intranet")]
    [InlineData("P-T1", "  Œuvre   ÉNORME !!  ", "feature/p-t1-oeuvre-enorme")]
    [InlineData("P-T1", "!!! ???", "feature/p-t1-ticket")]
    [InlineData("P-T1", "إصلاح", "feature/p-t1-ticket")]
    public void Nom_conforme_ASCII_minuscule_avec_tirets(string numero, string titre, string attendu) =>
        NomBrancheTicket.Generer(numero, titre).Should().Be(attendu);

    [Fact]
    public void Slug_borne_a_40_caracteres_sans_tiret_final()
    {
        var slug = NomBrancheTicket.Slug("mot " + new string('a', 36) + " autre mot");

        slug.Length.Should().BeLessOrEqualTo(40);
        slug.Should().NotEndWith("-").And.MatchRegex("^[a-z0-9-]+$");
    }

    [Fact]
    public void Le_prefixe_se_termine_par_un_tiret_pour_ne_pas_confondre_T1_et_T10() =>
        NomBrancheTicket.Prefixe("P-T1").Should().Be("feature/p-t1-").And.NotBe(NomBrancheTicket.Prefixe("P-T10"));
}
