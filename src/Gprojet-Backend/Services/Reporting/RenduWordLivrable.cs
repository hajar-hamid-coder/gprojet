using System.Globalization;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Office2019.Drawing.SVG;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Gprojet.Backend.Common.Reporting;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>
/// Rendu Word (OpenXML, fourni par ClosedXML) au format officiel générique (H-007) : A4 portrait, page de garde avec bandeau de l'entité, sommaire mis à jour
/// à l'ouverture, en-tête (entité) et pied de page (titre, date, numéro) sur chaque page, styles « Titre 1 / Titre 2 », tableaux à en-tête répété.
/// </summary>
internal static class RenduWordLivrable
{
    private const string Bleu = "004C8C";
    private const long EmuParPoint = 12700;
    private const double LargeurUtilePoints = 481; // A4 portrait moins 2 x 2 cm de marge

    // Image de repli 1x1 blanche exigée par Word à côté d'une image SVG (extension svgBlip, Office 2019+ et LibreOffice).
    private static readonly byte[] PngRepli = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4//8/AAX+Av4N70a4AAAAAElFTkSuQmCC");

    private const string StylesXml = """
        <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
          <w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Arial" w:hAnsi="Arial" w:cs="Arial" w:eastAsia="Arial"/><w:sz w:val="20"/><w:szCs w:val="20"/><w:lang w:val="fr-FR"/></w:rPr></w:rPrDefault>
            <w:pPrDefault><w:pPr><w:spacing w:after="120"/></w:pPr></w:pPrDefault></w:docDefaults>
          <w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/><w:qFormat/></w:style>
          <w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:basedOn w:val="Normal"/><w:qFormat/><w:pPr><w:spacing w:before="2400" w:after="480"/><w:jc w:val="center"/></w:pPr><w:rPr><w:b/><w:color w:val="004C8C"/><w:sz w:val="52"/><w:szCs w:val="52"/></w:rPr></w:style>
          <w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:pageBreakBefore/><w:pBdr><w:bottom w:val="single" w:sz="8" w:space="4" w:color="004C8C"/></w:pBdr><w:spacing w:before="240" w:after="240"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:color w:val="004C8C"/><w:sz w:val="32"/><w:szCs w:val="32"/></w:rPr></w:style>
          <w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before="240" w:after="120"/><w:outlineLvl w:val="1"/></w:pPr><w:rPr><w:b/><w:color w:val="004C8C"/><w:sz w:val="24"/><w:szCs w:val="24"/></w:rPr></w:style>
          <w:style w:type="paragraph" w:styleId="Caption"><w:name w:val="caption"/><w:basedOn w:val="Normal"/><w:qFormat/><w:pPr><w:jc w:val="center"/></w:pPr><w:rPr><w:i/><w:sz w:val="18"/><w:szCs w:val="18"/></w:rPr></w:style>
          <w:style w:type="paragraph" w:styleId="Code"><w:name w:val="Code"/><w:basedOn w:val="Normal"/><w:rPr><w:rFonts w:ascii="Consolas" w:hAnsi="Consolas" w:cs="Consolas"/><w:sz w:val="16"/><w:szCs w:val="16"/></w:rPr></w:style>
          <w:style w:type="paragraph" w:styleId="Tableau"><w:name w:val="Tableau"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:after="0"/></w:pPr><w:rPr><w:sz w:val="16"/><w:szCs w:val="16"/></w:rPr></w:style>
        </w:styles>
        """;

    public static byte[] Produire(LivrableDocumentaire l)
    {
        using var flux = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(flux, WordprocessingDocumentType.Document))
        {
            doc.PackageProperties.Title = l.Titre;
            doc.PackageProperties.Subject = l.EnTete.Projet;
            doc.PackageProperties.Creator = l.EnTete.Entite;
            var main = doc.AddMainDocumentPart();
            main.AddNewPart<StyleDefinitionsPart>().Styles = new Styles(StylesXml);
            main.AddNewPart<DocumentSettingsPart>().Settings = new Settings(new UpdateFieldsOnOpen { Val = true });
            var entete = main.AddNewPart<HeaderPart>();
            entete.Header = new Header(Paragraphe($"{l.EnTete.Entite} - {l.EnTete.Projet}", null, Justification(JustificationValues.Right)));
            var pied = main.AddNewPart<FooterPart>();
            pied.Footer = new Footer(new Paragraph(
                new ParagraphProperties(new Justification { Val = JustificationValues.Center }),
                Texte($"{l.Titre} - {Date(l.EnTete.Date)} - page "),
                new SimpleField(Texte("1")) { Instruction = "PAGE" }));

            var corps = new Body();
            PageDeGarde(corps, l);
            corps.Append(Paragraphe("Sommaire", "Heading2"));
            corps.Append(new Paragraph(new SimpleField(Texte("Sommaire mis à jour à l'ouverture du document.")) { Instruction = """TOC \o "1-2" \h \z \u""" }));

            uint numeroFigure = 0;
            foreach (var chapitre in l.Chapitres)
            {
                corps.Append(Paragraphe(chapitre.Titre, "Heading1"));
                corps.Append([.. chapitre.Paragraphes.Select(p => Paragraphe(p, null))]);
                foreach (var tableau in chapitre.Tableaux)
                {
                    corps.Append(Paragraphe(tableau.Titre, "Heading2"));
                    corps.Append(Tableau(tableau));
                    corps.Append(new Paragraph());
                }

                foreach (var figure in chapitre.Figures)
                {
                    numeroFigure++;
                    corps.Append(figure.Svg is null
                        ? Paragraphe(figure.Source ?? "", "Code")
                        : new Paragraph(new ParagraphProperties(new Justification { Val = JustificationValues.Center }), new Run(Image(main, figure, numeroFigure))));
                    corps.Append(Paragraphe($"Figure {numeroFigure} : {figure.Titre}", "Caption"));
                }
            }

            corps.Append(new SectionProperties(
                new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(entete) },
                new FooterReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(pied) },
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 1418, Right = 1134U, Bottom = 1418, Left = 1134U, Header = 567U, Footer = 567U, Gutter = 0U },
                new TitlePage()));
            main.Document = new Document(corps);
        }

        return flux.ToArray();
    }

    private static void PageDeGarde(Body corps, LivrableDocumentaire l)
    {
        var bandeau = new Table(
            new TableProperties(new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct }),
            new TableGrid(new GridColumn { Width = "1400" }, new GridColumn { Width = "8238" }),
            new TableRow(
                Cellule(ExportRapportService.Sigle(l.EnTete.Entite), Bleu, true, "36"),
                Cellule(l.EnTete.Entite, null, true, "28")));
        corps.Append(bandeau);
        corps.Append(Paragraphe(l.Titre, "Title"));
        corps.Append(Paragraphe(l.EnTete.Projet, null, Justification(JustificationValues.Center)));
        corps.Append(Paragraphe($"Édition du {Date(l.EnTete.Date)}", null, Justification(JustificationValues.Center)));
        corps.Append(Paragraphe("Document généré depuis les données saisies dans GestionProjet.", null, Justification(JustificationValues.Center)));
        corps.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
    }

    private static Table Tableau(SectionExport s)
    {
        var largeur = (9638 / Math.Max(1, s.Colonnes.Count)).ToString(CultureInfo.InvariantCulture);
        static BorderType Trait<T>() where T : BorderType, new() => new T { Val = BorderValues.Single, Size = 4U, Color = "808080" };
        var t = new Table(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableBorders(Trait<TopBorder>(), Trait<LeftBorder>(), Trait<BottomBorder>(), Trait<RightBorder>(), Trait<InsideHorizontalBorder>(), Trait<InsideVerticalBorder>())),
            new TableGrid([.. s.Colonnes.Select(_ => new GridColumn { Width = largeur })]));
        t.Append(new TableRow([new TableRowProperties(new TableHeader()), .. s.Colonnes.Select(c => Cellule(c, Bleu, true, null))]));
        t.Append([.. s.Lignes.Select(ligne => new TableRow([.. s.Colonnes.Select((_, i) => Cellule(i < ligne.Count ? ligne[i] : "", null, false, null))]))]);
        return t;
    }

    private static TableCell Cellule(string texte, string? fond, bool gras, string? taille)
    {
        var rPr = new RunProperties();
        if (gras)
        {
            rPr.Append(new Bold());
        }

        if (fond is not null)
        {
            rPr.Append(new Color { Val = "FFFFFF" });
        }

        if (taille is not null)
        {
            rPr.Append(new FontSize { Val = taille });
        }

        var p = Paragraphe(texte, "Tableau");
        foreach (var run in p.Elements<Run>())
        {
            run.PrependChild((RunProperties)rPr.CloneNode(true));
        }

        var tcPr = new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Auto });
        if (fond is not null)
        {
            tcPr.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fond });
        }

        return new TableCell(tcPr, p);
    }

    private static Drawing Image(MainDocumentPart main, FigureLivrable f, uint numero)
    {
        var png = main.AddImagePart(ImagePartType.Png);
        png.FeedData(new MemoryStream(PngRepli));
        var svg = main.AddImagePart(ImagePartType.Svg);
        svg.FeedData(new MemoryStream(Encoding.UTF8.GetBytes(f.Svg!)));
        var echelle = Math.Min(1, LargeurUtilePoints / Math.Max(1, f.Largeur));
        var (cx, cy) = ((long)(f.Largeur * echelle * EmuParPoint), (long)(f.Hauteur * echelle * EmuParPoint));
        return new Drawing(new DW.Inline(
            new DW.Extent { Cx = cx, Cy = cy },
            new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
            new DW.DocProperties { Id = numero, Name = $"Figure {numero}" },
            new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
            new A.Graphic(new A.GraphicData(
                new PIC.Picture(
                    new PIC.NonVisualPictureProperties(new PIC.NonVisualDrawingProperties { Id = 0U, Name = $"figure{numero}.svg" }, new PIC.NonVisualPictureDrawingProperties()),
                    new PIC.BlipFill(
                        new A.Blip(new A.BlipExtensionList(new A.BlipExtension(new SVGBlip { Embed = main.GetIdOfPart(svg) }) { Uri = "{96DAC541-7B7A-43D3-8B79-37D633B846F1}" })) { Embed = main.GetIdOfPart(png) },
                        new A.Stretch(new A.FillRectangle())),
                    new PIC.ShapeProperties(
                        new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }),
                        new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
            { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
        { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });
    }

    private static Justification Justification(JustificationValues v) => new() { Val = v };

    /// <summary>Paragraphe d'un texte saisi : retours à la ligne conservés, caractères interdits en XML retirés.</summary>
    private static Paragraph Paragraphe(string texte, string? style, Justification? alignement = null)
    {
        var pPr = new ParagraphProperties();
        if (style is not null)
        {
            pPr.Append(new ParagraphStyleId { Val = style });
        }

        if (alignement is not null)
        {
            pPr.Append(alignement);
        }

        var run = new Run();
        var lignes = Nettoyer(texte).Replace("\r", "", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lignes.Length; i++)
        {
            if (i > 0)
            {
                run.Append(new Break());
            }

            run.Append(new Text(lignes[i]) { Space = SpaceProcessingModeValues.Preserve });
        }

        return new Paragraph(pPr, run);
    }

    private static Run Texte(string texte) => new(new Text(Nettoyer(texte)) { Space = SpaceProcessingModeValues.Preserve });

    private static string Nettoyer(string texte)
    {
        var sb = new StringBuilder(texte.Length);
        for (var i = 0; i < texte.Length; i++)
        {
            if (XmlConvert.IsXmlChar(texte[i]))
            {
                sb.Append(texte[i]);
            }
            else if (i + 1 < texte.Length && XmlConvert.IsXmlSurrogatePair(texte[i + 1], texte[i]))
            {
                sb.Append(texte, i++, 2);
            }
        }

        return sb.ToString();
    }

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
