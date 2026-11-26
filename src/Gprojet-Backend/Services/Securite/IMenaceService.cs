using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>
/// Menaces STRIDE d'un projet, numérotées MEN-001…, liées à un diagramme d'architecture du projet (diagramme d'un autre projet : 404).
/// Écriture : droit d'écriture du projet (403, 422 si clos).
/// </summary>
public interface IMenaceService
{
    /// <summary>Attribue le numéro suivant du projet et ajoute <paramref name="menace"/>.</summary>
    Task CreerAsync(Projet projet, Menace menace, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Remplace les champs saisis de <paramref name="existante"/> par ceux de <paramref name="saisie"/> (entité non suivie, simple porteuse).</summary>
    Task ModifierAsync(Projet projet, Menace existante, Menace saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
