using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>
/// Demandes de changement : Soumise, EnAnalyse (impact chiffré en jours-homme), puis Acceptee ou Rejetee. Création et analyse : droit d'écriture (403 / 422).
/// Décision : chef dont le périmètre contient le projet, jamais le demandeur (403) ; déjà décidée : 409 ; non analysée : 422.
/// L'acceptation crée, dans la transaction du cas d'usage (sous verrou du projet), la version suivante de l'exigence ciblée.
/// </summary>
public interface IDemandeChangementService
{
    /// <summary>Statut Soumise ; l'exigence ciblée (facultative) doit être du même projet (422).</summary>
    Task AjouterAsync(Projet projet, DemandeChangement saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Enregistre l'analyse d'impact (modifiable tant que la demande n'est pas décidée, 409 sinon) : statut EnAnalyse.</summary>
    Task AnalyserAsync(Projet projet, DemandeChangement demande, string analyse, decimal impactJh, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Accepte la demande ; retourne la nouvelle version de l'exigence (null si la demande ne vise aucune exigence).</summary>
    Task<Exigence?> AccepterAsync(Projet projet, DemandeChangement demande, string? motif, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Rejette la demande ; motif obligatoire (400).</summary>
    void Rejeter(DemandeChangement demande, string? motif, Perimetre perimetre, DateTimeOffset maintenant);
}
