namespace Gprojet.Backend.Common;

/// <summary>
/// Dossier cible d'une génération (dépôt de l'application générée). Chemins relatifs à séparateur <c>/</c> ; toute opération refuse
/// (<see cref="InvalidOperationException"/>) un chemin qui sortirait du dossier (traversée, lien symbolique ou jonction) ou viserait
/// <c>.git</c> ou <c>.generation</c> (réservé au manifeste).
/// </summary>
public interface IDossierCible
{
    /// <summary>Fichiers présents (chemin → SHA-256 hexadécimal minuscule), hors <c>.git</c>, <c>.generation</c>, <c>bin</c>, <c>obj</c> et liens.</summary>
    IReadOnlyDictionary<string, string> Inventorier();

    /// <summary>Empreinte SHA-256 du fichier, ou null s'il n'existe pas.</summary>
    string? Empreinte(string chemin);

    /// <summary>Contenu texte UTF-8, ou null s'il n'existe pas ou dépasse <paramref name="tailleMaxOctets"/>.</summary>
    string? LireTexte(string chemin, int tailleMaxOctets);

    /// <summary>Écriture atomique : fichier temporaire du même dossier puis remplacement.</summary>
    void Ecrire(string chemin, byte[] contenu);

    void Supprimer(string chemin);

    /// <summary>Manifeste de la dernière génération (<c>.generation/manifeste.json</c>), ou null s'il n'existe pas.</summary>
    string? LireManifeste();

    void EcrireManifeste(string json);
}
