using System.Globalization;
using System.Text;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Cadrage;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>
/// Note de cadrage Markdown (générateur simple et pur : le moteur Scriban de P11 produit du code depuis un modèle de données versionné,
/// disproportionné pour sept sections fixes). Sections fixes, dans l'ordre ; section vide : « Aucune donnée ».
/// Tout texte saisi est inséré en texte brut échappé (<see cref="Echapper"/>), sur une seule ligne : ni HTML, ni lien, ni titre injectés.
/// Les auteurs (post-its, idées) ne figurent jamais dans la note, donc jamais ceux d'une session anonyme.
/// </summary>
public static class NoteCadrage
{
    public const string AucuneDonnee = "Aucune donnée";

    private const string Echappes = "\\`*_{}[]()<>#+-.!|~&:@/";

    public static readonly IReadOnlyList<string> Sections =
    [
        "Contexte et objectifs",
        "Parties prenantes",
        "Périmètre",
        "Idées retenues et priorisées",
        "Exigences clés",
        "Risques et hypothèses",
        "Prochaines étapes",
    ];

    public static string Generer(Projet projet, IReadOnlyList<IdeeClassee> classement, IReadOnlyList<Exigence> exigences, IReadOnlyList<AtelierAvecPostIts> ateliers)
    {
        var b = new StringBuilder();
        b.Append("# Note de cadrage : ").Append(Echapper(projet.Intitule)).Append("\n\n");
        b.Append("Projet ").Append(Echapper(projet.Code)).Append('\n');

        Section(b, 0, [.. Ligne("Description", projet.Description), .. Ligne("Objectifs", projet.Objectifs)]);
        Section(b, 1, PostItsParColonne(ateliers, TypeAtelier.PartiesPrenantes, null));
        Section(b, 2, [.. Ligne("Périmètre du projet", projet.Perimetre), .. PostItsParColonne(ateliers, TypeAtelier.Moscow, null)]);
        Section(b, 3, [.. classement.Where(c => c.Idee.Statut is StatutIdee.Retenue or StatutIdee.Convertie).Select(LigneIdee)]);
        Section(b, 4, [.. exigences.Where(e => e.Priorite == PrioriteExigence.Must).OrderBy(e => e.Numero).Select(e => $"- EXG-{e.Numero:D3} : {Echapper(e.Titre)}")]);
        Section(b, 5,
        [
            .. PostItsParColonne(ateliers, TypeAtelier.Swot, ["FAIBLESSES", "MENACES"]),
            .. classement.Where(c => !string.IsNullOrWhiteSpace(c.Idee.ContraintesReglementaires))
                .Select(c => $"- IDE-{c.Idee.Numero:D3}, contraintes réglementaires : {Echapper(c.Idee.ContraintesReglementaires)}"),
        ]);
        Section(b, 6, ProchainesEtapes(classement, exigences, ateliers));
        return b.ToString();
    }

    /// <summary>Échappe le texte pour Markdown et le met sur une ligne : tout signe à effet (liens, images, HTML, titres, listes, tableaux, autoliens) est neutralisé.</summary>
    public static string Echapper(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return "";
        }

        var b = new StringBuilder(texte.Length + 8);
        var espace = false;
        foreach (var c in texte.Trim())
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                espace = true;
                continue;
            }

            if (espace)
            {
                b.Append(' ');
                espace = false;
            }

            if (Echappes.Contains(c, StringComparison.Ordinal))
            {
                b.Append('\\');
            }

            b.Append(c);
        }

        return b.ToString();
    }

    /// <summary>Nom de fichier sûr : lettres, chiffres ASCII, tiret et soulignement uniquement.</summary>
    public static string NomFichier(string code)
    {
        var propre = new string([.. code.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_')]).Trim('_');
        return $"note-de-cadrage-{(propre.Length == 0 ? "projet" : propre)}.md";
    }

    private static void Section(StringBuilder b, int indice, List<string> lignes)
    {
        b.Append("\n## ").Append(indice + 1).Append(". ").Append(Sections[indice]).Append("\n\n");
        if (lignes.Count == 0)
        {
            b.Append(AucuneDonnee).Append('\n');
            return;
        }

        foreach (var l in lignes)
        {
            b.Append(l).Append('\n');
        }
    }

    private static IEnumerable<string> Ligne(string titre, string? texte) =>
        string.IsNullOrWhiteSpace(texte) ? [] : [$"- {titre} : {Echapper(texte)}"];

    private static string LigneIdee(IdeeClassee c) =>
        $"- {(c.Rang is { } r ? $"{r}. " : "")}IDE-{c.Idee.Numero:D3} : {Echapper(c.Idee.Titre)} (score RICE : {(c.Score is { } s ? s.ToString("0.00", CultureInfo.InvariantCulture) : "non évalué")})";

    private static List<string> PostItsParColonne(IReadOnlyList<AtelierAvecPostIts> ateliers, TypeAtelier type, string[]? colonnes)
    {
        var modele = CatalogueModelesAtelier.Pour(Enum.Parse<TypeDAtelier>(type.ToString()))!;
        var lignes = new List<string>();
        foreach (var col in modele.Colonnes.Where(c => colonnes is null || colonnes.Contains(c.Code)))
        {
            var postIts = ateliers.Where(a => a.Session.TypeAtelier == type).SelectMany(a => a.PostIts)
                .Where(p => p.Groupe == col.Code).OrderBy(p => p.PositionY).ThenBy(p => p.Id);
            lignes.AddRange(postIts.Select(p => $"- {Echapper(col.Libelle)} : {Echapper(p.Libelle)}"));
        }

        return lignes;
    }

    private static List<string> ProchainesEtapes(IReadOnlyList<IdeeClassee> classement, IReadOnlyList<Exigence> exigences, IReadOnlyList<AtelierAvecPostIts> ateliers)
    {
        var lignes = new List<string>();
        Ajouter(lignes, classement.Count(c => c.Idee.Statut == StatutIdee.Proposee), "idée(s) proposée(s) à arbitrer");
        Ajouter(lignes, classement.Count(c => c.Idee.Statut == StatutIdee.Retenue), "idée(s) retenue(s) à convertir en exigence");
        Ajouter(lignes, exigences.Count(e => e.Statut == StatutExigence.Brouillon), "exigence(s) en brouillon à valider");
        Ajouter(lignes, ateliers.Count(a => a.Session.Statut != StatutSessionAtelier.Terminee), "atelier(s) à terminer");
        return lignes;
    }

    private static void Ajouter(List<string> lignes, int n, string libelle)
    {
        if (n > 0)
        {
            lignes.Add($"- {n} {libelle}");
        }
    }
}
