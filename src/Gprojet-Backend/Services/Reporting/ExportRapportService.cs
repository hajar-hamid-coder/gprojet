using System.Globalization;
using ClosedXML.Excel;
using Gprojet.Backend.Common.Reporting;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace Gprojet.Backend.Services.Reporting;

public sealed class ExportRapportService : IExportRapportService
{
    private const string Police = "Arial";
    private static readonly Color Bleu = new(0, 76, 140);

    public FichierExport Excel(RapportExport rapport)
    {
        using var classeur = new XLWorkbook();
        classeur.Properties.Title = rapport.Titre;
        var noms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in rapport.Sections)
        {
            var feuille = classeur.Worksheets.Add(NomFeuille(section.Titre, noms));
            for (var c = 0; c < section.Colonnes.Count; c++)
            {
                feuille.Cell(1, c + 1).Value = section.Colonnes[c];
            }

            feuille.Row(1).Style.Font.Bold = true;
            for (var l = 0; l < section.Lignes.Count; l++)
            {
                for (var c = 0; c < section.Lignes[l].Count; c++)
                {
                    feuille.Cell(l + 2, c + 1).Value = section.Lignes[l][c];
                }
            }

            feuille.Columns().AdjustToContents();
        }

        using var flux = new MemoryStream();
        classeur.SaveAs(flux);
        return new FichierExport(flux.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Nom(rapport, "xlsx"));
    }

    public FichierExport Pdf(RapportExport rapport)
    {
        PolicesPdf.Initialiser();
        var doc = new Document { Info = { Title = rapport.Titre } };
        doc.Styles[StyleNames.Normal]!.Font.Name = Police;
        doc.Styles[StyleNames.Normal]!.Font.Size = 9;
        var page = doc.AddSection();
        page.PageSetup.Orientation = Orientation.Landscape;
        page.PageSetup.PageFormat = PageFormat.A4;

        // En-tête officiel : logo générique (sigle de l'entité) + libellé de l'entité, répété sur chaque page.
        var entete = page.Headers.Primary.AddTable();
        entete.AddColumn("2cm");
        entete.AddColumn("23cm");
        var ligne = entete.AddRow();
        var logo = ligne.Cells[0];
        logo.Shading.Color = Bleu;
        logo.VerticalAlignment = VerticalAlignment.Center;
        var sigle = logo.AddParagraph(Sigle(rapport.Entite));
        sigle.Format.Alignment = ParagraphAlignment.Center;
        sigle.Format.Font.Color = Colors.White;
        sigle.Format.Font.Bold = true;
        sigle.Format.Font.Size = 14;
        var libelle = ligne.Cells[1].AddParagraph(rapport.Entite);
        libelle.Format.LeftIndent = "0.4cm";
        libelle.Format.Font.Bold = true;
        libelle.Format.Font.Size = 12;
        ligne.Cells[1].VerticalAlignment = VerticalAlignment.Center;

        var pied = page.Footers.Primary.AddParagraph();
        pied.Format.Alignment = ParagraphAlignment.Center;
        pied.Format.Font.Size = 8;
        pied.AddText($"{rapport.Titre} - {rapport.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} - ");
        pied.AddPageField();

        var titre = page.AddParagraph(rapport.Titre);
        titre.Format.Font.Size = 16;
        titre.Format.Font.Bold = true;
        titre.Format.Font.Color = Bleu;
        titre.Format.SpaceBefore = "0.5cm";
        page.AddParagraph(rapport.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)).Format.SpaceAfter = "0.3cm";

        foreach (var section in rapport.Sections)
        {
            var t = page.AddParagraph(section.Titre);
            t.Format.Font.Bold = true;
            t.Format.Font.Size = 11;
            t.Format.SpaceBefore = "0.5cm";
            t.Format.KeepWithNext = true;
            AjouterTableau(page, section);
        }

        var rendu = new PdfDocumentRenderer { Document = doc };
        rendu.RenderDocument();
        using var flux = new MemoryStream();
        rendu.PdfDocument.Save(flux);
        return new FichierExport(flux.ToArray(), "application/pdf", Nom(rapport, "pdf"));
    }

    private static void AjouterTableau(Section page, SectionExport section)
    {
        var tableau = page.AddTable();
        tableau.Borders.Width = 0.25;
        tableau.Borders.Color = Colors.Gray;
        var largeur = 25.0 / section.Colonnes.Count; // largeur utile A4 paysage
        foreach (var _ in section.Colonnes)
        {
            tableau.AddColumn(Unit.FromCentimeter(largeur));
        }

        var entete = tableau.AddRow();
        entete.HeadingFormat = true;
        entete.Shading.Color = Bleu;
        entete.Format.Font.Color = Colors.White;
        entete.Format.Font.Bold = true;
        for (var c = 0; c < section.Colonnes.Count; c++)
        {
            entete.Cells[c].AddParagraph(section.Colonnes[c]);
        }

        foreach (var valeurs in section.Lignes)
        {
            var ligne = tableau.AddRow();
            for (var c = 0; c < valeurs.Count; c++)
            {
                ligne.Cells[c].AddParagraph(valeurs[c]);
            }
        }
    }

    internal static string Sigle(string entite)
    {
        var lettres = entite.Split([' ', '-', '\''], StringSplitOptions.RemoveEmptyEntries).Where(m => m.Length > 2 && char.IsLetter(m[0])).Take(3).Select(m => char.ToUpperInvariant(m[0]));
        var sigle = string.Concat(lettres);
        return sigle.Length > 0 ? sigle : "HCP";
    }

    private static string NomFeuille(string titre, HashSet<string> pris)
    {
        var base_ = new string(titre.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
        base_ = base_.Length > 31 ? base_[..31] : base_;
        var nom = base_;
        for (var i = 2; !pris.Add(nom); i++)
        {
            nom = base_[..Math.Min(base_.Length, 28)] + " " + i;
        }

        return nom;
    }

    private static string Nom(RapportExport rapport, string extension) =>
        $"rapport-{rapport.Date:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6]}.{extension}";
}
