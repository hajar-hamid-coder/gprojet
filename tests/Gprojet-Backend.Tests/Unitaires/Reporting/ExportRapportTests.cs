using ClosedXML.Excel;
using FluentAssertions;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Mapping.Reporting;
using Gprojet.Backend.Services.Reporting;
using UglyToad.PdfPig;

namespace Gprojet.Backend.Tests.Unitaires.Reporting;

/// <summary>Exports Excel et PDF (P8-T07) : colonnes, lignes, titre lisible, données du DTO (déjà borné au périmètre) sans ajout.</summary>
[Trait("Category", "Unitaires")]
public sealed class ExportRapportTests
{
    private static readonly DateOnly J = new(2095, 6, 15);
    private readonly ExportRapportService _export = new();

    private static RapportExport Exemple() => RapportExportMapper.VersRapport(
        new TableauDeBordServiceDto(
            J,
            [new ProjetEnRetardDto(Guid.NewGuid(), "PRJ-1", "Portail é", MeteoProjet.Vert, 40m, J, 3, 1, false), new ProjetEnRetardDto(Guid.NewGuid(), "PRJ-2", "Archivage", MeteoProjet.Rouge, 10m, null, 0, 0, true)],
            [],
            [new ChargeAgentDto(Guid.NewGuid(), "Amina B.", 4, 6.5m, 5m)],
            [],
            [],
            []),
        "Tableau de bord du service");

    [Fact]
    public void Excel_contient_une_feuille_par_section_avec_colonnes_et_lignes()
    {
        var f = _export.Excel(Exemple());

        f.Nom.Should().EndWith(".xlsx");
        using var classeur = new XLWorkbook(new MemoryStream(f.Contenu));
        classeur.Worksheets.Should().HaveCount(6);
        var projets = classeur.Worksheet("Projets actifs");
        projets.Row(1).CellsUsed().Select(c => c.GetString()).Should().Equal("Projet", "Intitulé", "Météo", "Avancement (%)", "Fin prévue", "Retard (j)", "Tâches en retard");
        projets.LastRowUsed()!.RowNumber().Should().Be(3); // en-tête + 2 projets
        projets.Cell(2, 1).GetString().Should().Be("PRJ-1");
        classeur.Worksheet("Charge par agent").LastRowUsed()!.RowNumber().Should().Be(2);
        classeur.Worksheet("Tickets en retard").LastRowUsed()!.RowNumber().Should().Be(1); // section vide : en-tête seul
    }

    [Fact]
    public void Pdf_est_lisible_et_contient_titre_entite_et_donnees()
    {
        var f = _export.Pdf(Exemple());

        f.TypeMime.Should().Be("application/pdf");
        using var pdf = PdfDocument.Open(f.Contenu);
        // L'extraction ignore les espaces entre mots : on compare sans espaces.
        var texte = string.Concat(pdf.GetPages().Select(p => p.Text)).Replace(" ", "");
        texte.Should().Contain("Tableaudebordduservice").And.Contain("PRJ-1").And.Contain("AminaB.");
    }
}
