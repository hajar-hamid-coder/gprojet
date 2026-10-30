namespace Gprojet.Backend.Common;

/// <summary>Point d'extension antivirus (H-008) : implémentation neutre par défaut, ClamAV (conteneur) optionnelle.</summary>
public interface IAnalyseurFichier
{
    /// <summary>false si le fichier doit être refusé.</summary>
    Task<bool> EstSainAsync(Stream contenu, string nomFichier, CancellationToken ct = default);
}
