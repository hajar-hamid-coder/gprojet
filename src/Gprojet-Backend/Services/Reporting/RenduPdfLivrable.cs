using System.Globalization;
using Gprojet.Backend.Common.Reporting;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Pdf.IO;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>
/// Rendu PDF (MigraDoc) au même format que le Word : page de garde, en-tête de l'entité, pied de page numéroté, titres de chapitres et tableaux.
/// Les diagrammes sont ajoutés en annexe à partir de leur export PDF existant.
/// </summary>
internal static class RenduPdfLivrable
{
    private static readonly Color Bleu = new(0, 76, 140);
    private const double LargeurUtileCm = 17;

    public static byte[] Produire(LivrableDocumentaire l)
    {
        PolicesPdf.Initialiser();
        var doc = new Document { Info = { Title = l.Titre, Subject = l.EnTete.Projet, Author = l.EnTete.Entite } };
        doc.Styles[StyleNames.Normal]!.Font.Name = "Arial";
        doc.Styles[StyleNames.Normal]!.Font.Size = 9;
        var date = l.EnTete.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        var garde = doc.AddSection();
        garde.PageSetup.PageFormat = PageFormat.A4;
        garde.PageSetup.DifferentFirstPageHeaderFooter = true;
        Bandeau(garde.AddTable(), l.EnTete.Entite);
        var titre = garde.AddParagraph(l.Titre);
        titre.Format.SpaceBefore = "6cm";
        titre.Format.SpaceAfter = "1cm";
        titre.Format.Alignment = ParagraphAlignment.Center;
        titre.Format.Font.Size = 24;
        titre.Format.Font.Bold = true;
        titre.Format.Font.Color = Bleu;
        foreach (var ligne in new[] { l.EnTete.Projet, $"Édition du {date}", "Document généré depuis les données saisies dans GestionProjet." })
        {
            garde.AddParagraph(ligne).Format.Alignment = ParagraphAlignment.Center;
        }

        var corps = doc.AddSection();
        corps.PageSetup.PageFormat = PageFormat.A4;
        var entete = corps.Headers.Primary.AddParagraph($"{l.EnTete.Entite} - {l.EnTete.Projet}");
        entete.Format.Alignment = ParagraphAlignment.Right;
        entete.Format.Font.Size = 8;
        var pied = corps.Footers.Primary.AddParagraph();
        pied.Format.Alignment = ParagraphAlignment.Center;
        pied.Format.Font.Size = 8;
        pied.AddText($"{l.Titre} - {date} - page ");
        pied.AddPageField();

        var figures = new List<FigureLivrable>();
        for (var i = 0; i < l.Chapitres.Count; i++)
        {
            var chapitre = l.Chapitres[i];
            Titre(corps, chapitre.Titre, 14, i > 0);
            foreach (var p in chapitre.Paragraphes)
            {
                corps.AddParagraph(p).Format.SpaceAfter = "0.2cm";
            }

            foreach (var tableau in chapitre.Tableaux)
            {
                Titre(corps, tableau.Titre, 11, false);
                Tableau(corps, tableau);
            }

            foreach (var figure in chapitre.Figures)
            {
                figures.Add(figure);
                corps.AddParagraph($"Figure {figures.Count} : {figure.Titre} (annexe)").Format.Font.Italic = true;
            }
        }

        var rendu = new PdfDocumentRenderer { Document = doc };
        rendu.RenderDocument();
        foreach (var figure in figures)
        {
            using var annexe = PdfReader.Open(new MemoryStream(figure.Pdf), PdfDocumentOpenMode.Import);
            foreach (var page in annexe.Pages)
            {
                rendu.PdfDocument.AddPage(page);
            }
        }

        using var flux = new MemoryStream();
        rendu.PdfDocument.Save(flux);
        return flux.ToArray();
    }

    private static void Bandeau(MigraDoc.DocumentObjectModel.Tables.Table t, string entite)
    {
        t.AddColumn("2.5cm");
        t.AddColumn("14.5cm");
        var ligne = t.AddRow();
        ligne.Cells[0].Shading.Color = Bleu;
        var sigle = ligne.Cells[0].AddParagraph(ExportRapportService.Sigle(entite));
        sigle.Format.Alignment = ParagraphAlignment.Center;
        sigle.Format.Font.Color = Colors.White;
        sigle.Format.Font.Bold = true;
        sigle.Format.Font.Size = 16;
        var libelle = ligne.Cells[1].AddParagraph(entite);
        libelle.Format.LeftIndent = "0.4cm";
        libelle.Format.Font.Bold = true;
        libelle.Format.Font.Size = 13;
    }

    private static void Titre(Section s, string texte, int taille, bool nouvellePage)
    {
        var p = s.AddParagraph(texte);
        p.Format.Font.Size = taille;
        p.Format.Font.Bold = true;
        p.Format.Font.Color = Bleu;
        p.Format.SpaceBefore = "0.4cm";
        p.Format.SpaceAfter = "0.2cm";
        p.Format.KeepWithNext = true;
        p.Format.PageBreakBefore = nouvellePage;
        p.Format.OutlineLevel = taille > 12 ? OutlineLevel.Level1 : OutlineLevel.Level2;
    }

    private static void Tableau(Section s, SectionExport section)
    {
        var t = s.AddTable();
        t.Borders.Width = 0.25;
        t.Borders.Color = Colors.Gray;
        t.Format.Font.Size = 7.5;
        foreach (var _ in section.Colonnes)
        {
            t.AddColumn(Unit.FromCentimeter(LargeurUtileCm / Math.Max(1, section.Colonnes.Count)));
        }

        var entete = t.AddRow();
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
            var ligne = t.AddRow();
            for (var c = 0; c < section.Colonnes.Count && c < valeurs.Count; c++)
            {
                ligne.Cells[c].AddParagraph(valeurs[c]);
            }
        }

        s.AddParagraph().Format.SpaceAfter = "0.2cm";
    }
}
