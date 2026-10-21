namespace Gprojet.Backend.Common;

/// <summary>
/// Périmètre de visibilité d'un agent à une date : sous-arbres <c>ltree</c> couverts (entité dirigée + entités reçues
/// par délégation active) et identité de l'agent (ses projets comme membre, ses saisies).
/// </summary>
/// <param name="Chemins">Chemins <c>ltree</c> des racines visibles ; vide pour un agent sans entité dirigée ni délégation.</param>
public sealed record Perimetre(Guid AgentId, RoleHierarchique Role, IReadOnlyList<string> Chemins, DateOnly Date)
{
    /// <summary>Vrai si <paramref name="chemin"/> est une racine du périmètre ou en descend.</summary>
    public bool Contient(string chemin) =>
        Chemins.Any(r => chemin == r || chemin.StartsWith(r + '.', StringComparison.Ordinal));
}
