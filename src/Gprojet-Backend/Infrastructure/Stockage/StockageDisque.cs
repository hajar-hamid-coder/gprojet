using System.Globalization;
using System.Security.Cryptography;
using Gprojet.Backend.Common;
using Microsoft.Extensions.Options;

namespace Gprojet.Backend.Infrastructure.Stockage;

public sealed class StockageDisque(IOptions<PiecesJointesOptions> options) : IStockageFichiers
{
    private string Racine => Path.GetFullPath(options.Value.DossierEffectif);

    public async Task<FichierStocke> EcrireAsync(Stream source, long tailleMax, CancellationToken ct = default)
    {
        var relatif = Path.Combine(DateTime.UtcNow.Year.ToString("0000", CultureInfo.InvariantCulture), DateTime.UtcNow.Month.ToString("00", CultureInfo.InvariantCulture), Guid.CreateVersion7().ToString("N") + ".bin");
        var complet = Resoudre(relatif);
        Directory.CreateDirectory(Path.GetDirectoryName(complet)!);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long total = 0;
        var tampon = new byte[81920];
        try
        {
            await using var sortie = new FileStream(complet, FileMode.CreateNew, FileAccess.Write, FileShare.None, tampon.Length, useAsync: true);
            int lu;
            while ((lu = await source.ReadAsync(tampon, ct)) > 0)
            {
                total += lu;
                if (total > tailleMax)
                {
                    throw new FichierTropGrosException($"Le fichier dépasse la taille maximale autorisée ({tailleMax} octets).");
                }

                hash.AppendData(tampon, 0, lu);
                await sortie.WriteAsync(tampon.AsMemory(0, lu), ct);
            }
        }
        catch
        {
            File.Delete(complet);
            throw;
        }

        return new FichierStocke(relatif.Replace(Path.DirectorySeparatorChar, '/'), total, Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    public Stream Ouvrir(string chemin) => new FileStream(Resoudre(chemin), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

    public void Supprimer(string chemin) => File.Delete(Resoudre(chemin));

    /// <summary>Filet anti path traversal : le chemin résolu doit rester sous la racine.</summary>
    private string Resoudre(string relatif)
    {
        var complet = Path.GetFullPath(Path.Combine(Racine, relatif));
        return complet.StartsWith(Racine + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? complet
            : throw new InvalidOperationException("Chemin de stockage invalide.");
    }
}
