using Gprojet.Backend.Common;

namespace Gprojet.Backend.Infrastructure.Stockage;

/// <summary>Aucun contrôle antivirus (défaut, développement). À remplacer par un client ClamAV en production (H-008).</summary>
public sealed class AnalyseurAucunControle : IAnalyseurFichier
{
    public Task<bool> EstSainAsync(Stream contenu, string nomFichier, CancellationToken ct = default) => Task.FromResult(true);
}
