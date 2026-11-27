using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>
/// Lecture des fichiers sources (non fiables) vers <see cref="ElementSource"/> : Jira (CSV ou JSON), Redmine (CSV), Trello (JSON), CSV générique, Excel.
/// Garde-fous : JSON de profondeur bornée, aucun XML lu directement (l'OOXML de l'Excel interdit les DTD), formules Excel jamais évaluées
/// (ignorées, signalées), taille décompressée de l'Excel bornée, texte borné et neutralisé contre l'injection de formule à la réexportation.
/// </summary>
public static class LecteursImport
{
    private const long ExcelDecompresseMax = 50L * 1024 * 1024;

    private static readonly string[] AliasCle = ["issuekey", "key", "cle", "id", "issueid"];
    private static readonly string[] AliasTitre = ["summary", "titre", "title", "sujet", "subject", "name", "nom", "resume"];
    private static readonly string[] AliasDescription = ["description"];
    private static readonly string[] AliasStatut = ["status", "statut", "etat", "state"];
    private static readonly string[] AliasType = ["issuetype", "type", "tracker"];
    private static readonly string[] AliasPriorite = ["priority", "priorite"];
    private static readonly string[] AliasParent = ["parent", "parentid", "parenttask", "tacheparente", "parentkey", "epiclink"];
    private static readonly string[] AliasEstimation = ["originalestimate", "timeoriginalestimate", "estimation", "estimatedtime", "tempsestime", "estimate", "charge"];
    private static readonly string[] AliasEcheance = ["duedate", "due", "echeance", "datedecheance"];

    /// <summary>Estimations Jira en secondes (les autres colonnes sont en heures).</summary>
    private static readonly string[] EstimationsEnSecondes = ["originalestimate", "timeoriginalestimate"];

    private static readonly string[] FormatsDate =
        ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss", "dd/MM/yyyy", "d/M/yyyy", "dd/MMM/yy h:mm tt", "d/MMM/yy h:mm tt", "dd/MMM/yy", "d/MMM/yy", "MM/dd/yyyy"];

    private static readonly JsonDocumentOptions OptionsJson = new() { MaxDepth = LimitesLecture.ProfondeurJsonMax };

    public static ResultatLecture Lire(TypeFichierImport format, byte[] octets, IReadOnlyDictionary<string, string>? colonnes)
    {
        var avert = new List<string>();
        List<ElementSource> elements;
        try
        {
            elements = format switch
            {
                TypeFichierImport.Excel => DepuisTable(LireExcel(octets, avert), colonnes, avert),
                TypeFichierImport.Trello => LireTrello(Texte(octets), avert),
                _ when EstJson(octets) => LireJiraJson(Texte(octets)),
                _ => DepuisTable(LecteurCsv.Lire(Texte(octets)), colonnes, avert),
            };
        }
        catch (JsonException)
        {
            throw new RequeteInvalideException("Le fichier JSON est invalide ou trop profond.");
        }
        catch (Exception e) when (e is InvalidDataException or ArgumentException or IOException or NotSupportedException or InvalidOperationException)
        {
            throw new RequeteInvalideException("Le fichier est illisible ou n'est pas du format annoncé.");
        }

        if (elements.Count > LimitesLecture.ElementsMax)
        {
            throw new RequeteInvalideException($"Le fichier dépasse {LimitesLecture.ElementsMax} éléments.");
        }

        return new ResultatLecture(elements, avert);
    }

    // UTF-8 strict : des octets invalides lèvent une exception (convertie en 400) plutôt que d'être remplacés en silence.
    private static string Texte(byte[] octets) => new UTF8Encoding(false, true).GetString(octets).TrimStart((char)0xFEFF);

    private static bool EstJson(byte[] octets) => Texte(octets).TrimStart() is ['{', ..] or ['[', ..];

    // ---------- tables (CSV, Excel) ----------

    private static List<string[]> LireExcel(byte[] octets, List<string> avert)
    {
        using (var zip = new ZipArchive(new MemoryStream(octets), ZipArchiveMode.Read))
        {
            if (zip.Entries.Sum(e => e.Length) > ExcelDecompresseMax)
            {
                throw new RequeteInvalideException("Le classeur est trop volumineux une fois décompressé.");
            }
        }

        using var classeur = new XLWorkbook(new MemoryStream(octets));
        var feuille = classeur.Worksheets.FirstOrDefault() ?? throw new RequeteInvalideException("Le classeur est vide.");
        var plage = feuille.RangeUsed();
        var lignes = new List<string[]>();
        if (plage is null)
        {
            return lignes;
        }

        var (l0, c0) = (plage.FirstRow().RowNumber(), plage.FirstColumn().ColumnNumber());
        var (nl, nc) = (Math.Min(plage.RowCount(), LimitesLecture.ElementsMax + 1), Math.Min(plage.ColumnCount(), LimitesLecture.ColonnesMax));
        var formules = 0;
        for (var r = 0; r < nl; r++)
        {
            var ligne = new string[nc];
            for (var c = 0; c < nc; c++)
            {
                var cellule = feuille.Cell(l0 + r, c0 + c);
                if (cellule.HasFormula)
                {
                    formules++;
                    ligne[c] = string.Empty;
                    continue;
                }

                var v = cellule.Value;
                ligne[c] = v.IsDateTime ? v.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : v.ToString(CultureInfo.InvariantCulture);
            }

            lignes.Add(ligne);
        }

        if (formules > 0)
        {
            avert.Add($"{formules} cellule(s) contenant une formule ont été ignorées (les formules ne sont jamais exécutées).");
        }

        return lignes;
    }

    private static List<ElementSource> DepuisTable(List<string[]> lignes, IReadOnlyDictionary<string, string>? colonnes, List<string> avert)
    {
        if (lignes.Count == 0)
        {
            return [];
        }

        var entetes = new Dictionary<string, List<int>>();
        for (var i = 0; i < lignes[0].Length; i++)
        {
            var nom = lignes[0][i].Trim() == "#" ? "id" : CorrespondanceStatuts.Normaliser(lignes[0][i]); // « # » : identifiant Redmine
            if (nom.Length > 0)
            {
                (entetes.TryGetValue(nom, out var liste) ? liste : entetes[nom] = []).Add(i);
            }
        }

        // Colonnes d'un champ : celle choisie par l'utilisateur, sinon la première des appellations usuelles présente (plusieurs colonnes homonymes : la première non vide).
        List<int> Colonne(string champ, string[] alias)
        {
            var voulu = colonnes?.FirstOrDefault(kv => CorrespondanceStatuts.Normaliser(kv.Key) == champ).Value;
            if (voulu is not null)
            {
                return entetes.GetValueOrDefault(CorrespondanceStatuts.Normaliser(voulu)) ?? throw new RequeteInvalideException($"Colonne « {voulu} » introuvable dans le fichier.");
            }

            var trouve = alias.FirstOrDefault(entetes.ContainsKey);
            return trouve is null ? [] : entetes[trouve];
        }

        var (cle, titre, desc, statut, type) = (Colonne("cle", AliasCle), Colonne("titre", AliasTitre), Colonne("description", AliasDescription), Colonne("statut", AliasStatut), Colonne("type", AliasType));
        var (prio, parent, echeance, estimation) = (Colonne("priorite", AliasPriorite), Colonne("parent", AliasParent), Colonne("echeance", AliasEcheance), Colonne("estimation", AliasEstimation));
        if (titre.Count == 0)
        {
            throw new RequeteInvalideException("Colonne du titre introuvable : indiquez-la dans la correspondance des colonnes.");
        }

        var secondes = estimation.Count > 0 && EstimationsEnSecondes.Contains(CorrespondanceStatuts.Normaliser(lignes[0][estimation[0]]));
        var elements = new List<ElementSource>();
        var datesIllisibles = 0;
        for (var n = 1; n < lignes.Count; n++)
        {
            var l = lignes[n];
            string? V(List<int> idx) => idx.Select(i => i < l.Length ? l[i] : null).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
            var brute = V(echeance);
            var date = Date(brute);
            datesIllisibles += brute is not null && date is null ? 1 : 0;
            elements.Add(new ElementSource(n + 1, Nettoyer(V(cle), 100), Nettoyer(V(titre), LimitesLecture.TexteMax) ?? string.Empty, Nettoyer(V(desc), LimitesLecture.DescriptionMax),
                Nettoyer(V(type), 100), Nettoyer(V(statut), 100), Nettoyer(V(prio), 50), Nettoyer(V(parent), 100), Heures(V(estimation), secondes), date));
        }

        if (datesIllisibles > 0)
        {
            avert.Add($"{datesIllisibles} date(s) d'échéance illisible(s) ont été ignorées.");
        }

        return elements;
    }

    // ---------- JSON ----------

    private static List<ElementSource> LireJiraJson(string json)
    {
        using var doc = JsonDocument.Parse(json, OptionsJson);
        var racine = doc.RootElement;
        var issues = racine.ValueKind == JsonValueKind.Array ? racine
            : racine.ValueKind == JsonValueKind.Object && racine.TryGetProperty("issues", out var i) && i.ValueKind == JsonValueKind.Array ? i
            : throw new RequeteInvalideException("Export Jira JSON : tableau « issues » introuvable.");
        var elements = new List<ElementSource>();
        foreach (var issue in issues.EnumerateArray())
        {
            if (elements.Count > LimitesLecture.ElementsMax)
            {
                break;
            }

            var f = issue.TryGetProperty("fields", out var champs) ? champs : issue;
            decimal? estimation = f.TryGetProperty("timeoriginalestimate", out var te) && te.ValueKind == JsonValueKind.Number ? Heures(te.GetRawText(), true) : null;
            elements.Add(new ElementSource(elements.Count + 1, Nettoyer(Chaine(issue, "key"), 100), Nettoyer(Chaine(f, "summary"), LimitesLecture.TexteMax) ?? string.Empty,
                Nettoyer(f.TryGetProperty("description", out var d) ? TexteJson(d) : null, LimitesLecture.DescriptionMax),
                Nettoyer(Sous(f, "issuetype", "name"), 100), Nettoyer(Sous(f, "status", "name"), 100), Nettoyer(Sous(f, "priority", "name"), 50),
                Nettoyer(Sous(f, "parent", "key"), 100), estimation, Date(Chaine(f, "duedate"))));
        }

        return elements;
    }

    /// <summary>Cartes → tâches (statut = liste), éléments de checklist → tickets de la carte ; cartes archivées ignorées.</summary>
    private static List<ElementSource> LireTrello(string json, List<string> avert)
    {
        using var doc = JsonDocument.Parse(json, OptionsJson);
        var racine = doc.RootElement;
        if (racine.ValueKind != JsonValueKind.Object || !racine.TryGetProperty("cards", out var cartes) || cartes.ValueKind != JsonValueKind.Array)
        {
            throw new RequeteInvalideException("Export Trello : tableau « cards » introuvable.");
        }

        var listes = new Dictionary<string, string>();
        foreach (var x in racine.TryGetProperty("lists", out var l) && l.ValueKind == JsonValueKind.Array ? l.EnumerateArray() : [])
        {
            if (Chaine(x, "id") is { } id && Chaine(x, "name") is { } nom)
            {
                listes[id] = nom;
            }
        }

        var elements = new List<ElementSource>();
        var archivees = new HashSet<string>();
        foreach (var carte in cartes.EnumerateArray())
        {
            var id = Chaine(carte, "id");
            if (carte.TryGetProperty("closed", out var c) && c.ValueKind == JsonValueKind.True)
            {
                archivees.Add(id ?? string.Empty);
                continue;
            }

            elements.Add(new ElementSource(elements.Count + 1, Nettoyer(id, 100), Nettoyer(Chaine(carte, "name"), LimitesLecture.TexteMax) ?? string.Empty,
                Nettoyer(Chaine(carte, "desc"), LimitesLecture.DescriptionMax), null,
                Nettoyer(Chaine(carte, "idList") is { } il ? listes.GetValueOrDefault(il) : null, 100), null, null, null, Date(Chaine(carte, "due"))));
        }

        foreach (var liste in racine.TryGetProperty("checklists", out var cl) && cl.ValueKind == JsonValueKind.Array ? cl.EnumerateArray() : [])
        {
            if (archivees.Contains(Chaine(liste, "idCard") ?? string.Empty))
            {
                continue;
            }

            foreach (var item in liste.TryGetProperty("checkItems", out var items) && items.ValueKind == JsonValueKind.Array ? items.EnumerateArray() : [])
            {
                elements.Add(new ElementSource(elements.Count + 1, Nettoyer(Chaine(item, "id"), 100), Nettoyer(Chaine(item, "name"), LimitesLecture.TexteMax) ?? string.Empty,
                    null, "sous-tâche", Chaine(item, "state") == "complete" ? "Terminé" : "À faire", null, Nettoyer(Chaine(liste, "idCard"), 100), null, null));
            }
        }

        if (archivees.Count > 0)
        {
            avert.Add($"{archivees.Count} carte(s) archivée(s) ont été ignorées.");
        }

        return elements;
    }

    private static string? Chaine(JsonElement e, string nom) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nom, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string? Sous(JsonElement e, string objet, string nom) =>
        e.TryGetProperty(objet, out var o) && o.ValueKind == JsonValueKind.Object ? Chaine(o, nom) : null;

    /// <summary>Description Jira : texte simple ou document ADF (on en garde les textes).</summary>
    private static string? TexteJson(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.String)
        {
            return e.GetString();
        }

        var sb = new StringBuilder();
        void Parcourir(JsonElement x)
        {
            if (x.ValueKind == JsonValueKind.Array)
            {
                foreach (var y in x.EnumerateArray())
                {
                    Parcourir(y);
                }
            }
            else if (x.ValueKind == JsonValueKind.Object)
            {
                sb.Append(Chaine(x, "text")).Append(' ');
                if (x.TryGetProperty("content", out var c))
                {
                    Parcourir(c);
                }
            }
        }

        Parcourir(e);
        return sb.ToString();
    }

    // ---------- valeurs ----------

    /// <summary>Sans caractère de contrôle, borné, et préfixé d'une apostrophe s'il commence par = + - @ (injection de formule à la réexportation en tableur).</summary>
    public static string? Nettoyer(string? texte, int max)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        var propre = new string([.. texte.Where(c => !char.IsControl(c) || c is '\n' or '\r' or '\t')]).Trim();
        if (propre.Length > max)
        {
            propre = propre[..max];
        }

        return propre.Length == 0 ? null : propre[0] is '=' or '+' or '-' or '@' ? "'" + propre : propre;
    }

    private static decimal? Heures(string? brut, bool secondes)
    {
        if (!decimal.TryParse(brut?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) || v < 0)
        {
            return null;
        }

        var h = Math.Round(secondes ? v / 3600m : v, 2, MidpointRounding.AwayFromZero);
        return h <= 999999.99m ? h : null;
    }

    private static DateOnly? Date(string? brut)
    {
        if (string.IsNullOrWhiteSpace(brut))
        {
            return null;
        }

        var texte = brut.Trim();
        if (texte.Length >= 10 && DateOnly.TryParseExact(texte[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var iso))
        {
            return iso; // ISO 8601 (avec ou sans heure) : le jour écrit, sans conversion de fuseau
        }

        if (DateTime.TryParseExact(texte, FormatsDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            || DateTime.TryParse(texte, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
        {
            return DateOnly.FromDateTime(d);
        }

        return null;
    }
}
