using System.IO.Compression;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Archive ZIP d'une génération complète, en mémoire (aucun fichier temporaire) et déterministe : entrées triées par chemin, horodatage fixe,
/// attributs fixes, compression par défaut du framework. Les noms d'entrée sont ceux, déjà contrôlés, du moteur (<c>/</c>, relatifs, sans <c>..</c>) ;
/// ils sont revérifiés ici (zip-slip). Bornes : nombre de fichiers et taille totale non compressée.
/// </summary>
internal static class ArchiveZip
{
    public const int FichiersMax = 10_000;
    public const long OctetsMax = 100L * 1024 * 1024;

    private static readonly DateTimeOffset Horodatage = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private const int AttributsFichier = 0b110_100_100 << 16; // rw-r--r-- (octets hauts : mode Unix)

    public static byte[] Construire(IReadOnlyList<FichierGenere> fichiers)
    {
        if (fichiers.Count > FichiersMax)
        {
            throw new RegleMetierException($"Plus de {FichiersMax} fichiers : archive refusée.");
        }

        var contenus = fichiers.OrderBy(f => f.Chemin, StringComparer.Ordinal).Select(f => (f.Chemin, Octets: f.EnOctets())).ToList();
        if (contenus.Sum(c => (long)c.Octets.Length) > OctetsMax)
        {
            throw new RegleMetierException($"Plus de {OctetsMax / (1024 * 1024)} Mo de contenu : archive refusée.");
        }

        using var flux = new MemoryStream();
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (chemin, octets) in contenus)
            {
                if (ControleCheminSortie.Refus(chemin) is { } motif)
                {
                    throw new RegleMetierException($"Chemin « {chemin} » refusé dans l'archive : {motif}");
                }

                var entree = zip.CreateEntry(chemin, CompressionLevel.Optimal);
                entree.LastWriteTime = Horodatage;
                entree.ExternalAttributes = AttributsFichier;
                using var sortie = entree.Open();
                sortie.Write(octets);
            }
        }

        return flux.ToArray();
    }
}
