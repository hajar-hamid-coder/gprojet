using System.Security.Cryptography;
using System.Text;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Infrastructure.Generation;

/// <summary>
/// Dossier cible sur disque. Filet anti-traversée indépendant du générateur : chemin relatif sans segment vide, <c>.</c> ou <c>..</c>, résolu sous
/// la racine, aucun composant existant (dossier ou fichier) qui soit un lien symbolique ou une jonction, ni <c>.git</c> ni <c>.generation</c>.
/// </summary>
public sealed class DossierCibleDisque : IDossierCible
{
    private const string DossierManifeste = ".generation";
    private const string FichierManifeste = "manifeste.json";
    private static readonly UTF8Encoding Utf8SansBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly HashSet<string> Exclus = new(StringComparer.OrdinalIgnoreCase) { ".git", DossierManifeste, "bin", "obj" };

    private readonly string racine;

    public DossierCibleDisque(string racine)
    {
        this.racine = Path.TrimEndingDirectorySeparator(Path.GetFullPath(racine));
        Directory.CreateDirectory(this.racine);
    }

    // shortcut: hache chaque fichier à chaque plan (hors bin/obj/.git) ; suffit pour un dépôt généré, à revoir (cache taille + date) s'il grossit.
    public IReadOnlyDictionary<string, string> Inventorier()
    {
        var fichiers = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var aVisiter = new Stack<DirectoryInfo>([new DirectoryInfo(racine)]);
        while (aVisiter.Count > 0)
        {
            var dossier = aVisiter.Pop();
            foreach (var e in dossier.EnumerateFileSystemInfos())
            {
                if (e.LinkTarget is not null || e.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue; // jamais suivi
                }

                if (e is DirectoryInfo d)
                {
                    if (!Exclus.Contains(d.Name))
                    {
                        aVisiter.Push(d);
                    }
                }
                else
                {
                    fichiers[Path.GetRelativePath(racine, e.FullName).Replace('\\', '/')] = Hacher(e.FullName);
                }
            }
        }

        return fichiers;
    }

    public string? Empreinte(string chemin)
    {
        var complet = Resoudre(chemin);
        return File.Exists(complet) ? Hacher(complet) : null;
    }

    public string? LireTexte(string chemin, int tailleMaxOctets)
    {
        var info = new FileInfo(Resoudre(chemin));
        return info.Exists && info.Length <= tailleMaxOctets ? File.ReadAllText(info.FullName, Utf8SansBom) : null;
    }

    public void Ecrire(string chemin, byte[] contenu) => EcrireAtomique(Resoudre(chemin), contenu);

    public void Supprimer(string chemin) => File.Delete(Resoudre(chemin));

    public string? LireManifeste()
    {
        var complet = CheminManifeste();
        return File.Exists(complet) ? File.ReadAllText(complet, Utf8SansBom) : null;
    }

    public void EcrireManifeste(string json) => EcrireAtomique(CheminManifeste(), Utf8SansBom.GetBytes(json));

    private string CheminManifeste() => Verifier(Path.Combine(racine, DossierManifeste, FichierManifeste));

    private string Resoudre(string chemin)
    {
        ArgumentNullException.ThrowIfNull(chemin);
        var segments = chemin.Split('/');
        if (chemin.Length == 0 || chemin.Contains('\\', StringComparison.Ordinal) || chemin.Contains(':', StringComparison.Ordinal) || Path.IsPathRooted(chemin)
            || segments.Any(s => s.Length == 0 || s is "." or ".." || s.Equals(".git", StringComparison.OrdinalIgnoreCase))
            || segments[0].Equals(DossierManifeste, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Chemin cible refusé : « {chemin} ».");
        }

        return Verifier(Path.GetFullPath(Path.Combine(racine, chemin)));
    }

    /// <summary>Le chemin reste sous la racine et aucun de ses composants existants n'est un lien (sinon l'écriture sortirait du dossier).</summary>
    private string Verifier(string complet)
    {
        if (!complet.StartsWith(racine + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Chemin cible hors du dossier de génération.");
        }

        for (var courant = complet; courant.Length > racine.Length; courant = Path.GetDirectoryName(courant)!)
        {
            FileSystemInfo info = Directory.Exists(courant) ? new DirectoryInfo(courant) : new FileInfo(courant);
            if (info.Exists && (info.LinkTarget is not null || info.Attributes.HasFlag(FileAttributes.ReparsePoint)))
            {
                throw new InvalidOperationException("Chemin cible refusé : lien symbolique ou jonction dans le dossier de génération.");
            }
        }

        return complet;
    }

    private static void EcrireAtomique(string complet, byte[] contenu)
    {
        var dossier = Path.GetDirectoryName(complet)!;
        Directory.CreateDirectory(dossier);
        var temporaire = Path.Combine(dossier, $".{Path.GetFileName(complet)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temporaire, contenu);
            File.Move(temporaire, complet, overwrite: true);
        }
        finally
        {
            File.Delete(temporaire);
        }
    }

    private static string Hacher(string complet)
    {
        using var flux = File.OpenRead(complet);
        return Convert.ToHexStringLower(SHA256.HashData(flux));
    }
}
