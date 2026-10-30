using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Repositories.Audit;

/// <summary>Lecture seule du journal d'audit (<c>commun.historique</c>) ; l'écriture reste celle de l'<see cref="AuditInterceptor"/>.</summary>
public interface IHistoriqueRepository
{
    /// <summary>Ligne du journal d'audit avec le libellé de son auteur (null si inconnu). Imbriquée : ce n'est pas une implémentation de repository.</summary>
    public sealed record Lu(Historique Ligne, string? AgentLibelle);

    /// <summary>Les <paramref name="limite"/> dernières lignes du projet (cible « projet »), de la plus récente à la plus ancienne. Le contrôle de périmètre incombe à l'appelant.</summary>
    Task<IReadOnlyList<Lu>> ListerProjetAsync(Guid projetId, int limite, CancellationToken ct = default);

    /// <summary>Lignes de l'élément (type_cible = nom de table), de la plus ancienne à la plus récente. Le contrôle de périmètre incombe à l'appelant.</summary>
    Task<IReadOnlyList<Lu>> ListerCibleAsync(string typeCible, Guid cibleId, CancellationToken ct = default);

    /// <summary>Recalcule la chaîne d'empreintes en flux et renvoie la première rupture éventuelle.</summary>
    Task<ResultatVerificationChaine> VerifierChaineAsync(CancellationToken ct = default);
}
