namespace Gprojet.Backend.Common;

/// <summary>Stockage disque des pièces jointes. Le nom de stockage est généré : le nom d'origine n'entre jamais dans un chemin.</summary>
public interface IStockageFichiers
{
    /// <summary>Copie le flux sans le charger en mémoire, calcule le SHA-256 en route ; au-delà de <paramref name="tailleMax"/> le fichier partiel est supprimé et <see cref="FichierTropGrosException"/> levée.</summary>
    Task<FichierStocke> EcrireAsync(Stream source, long tailleMax, CancellationToken ct = default);

    Stream Ouvrir(string chemin);

    void Supprimer(string chemin);
}
