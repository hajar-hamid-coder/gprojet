using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>
/// Exigences : création manuelle, modification, statut, suppression, et conversion d'un post-it ou d'une idée (numéro EXG-nnn, statut Brouillon,
/// lien source conservé). À appeler dans la transaction du cas d'usage. Droit : écriture (403 / 422) ; post-it : animateur de la session ou chef (403).
/// Une exigence validée (ou obsolète), ou une ancienne version, ne se modifie plus (409) : elle évolue par demande de changement.
/// </summary>
public interface IExigenceService
{
    Task<Exigence> ConvertirPostItAsync(Projet projet, SessionAtelier session, PostIt postIt, TypeExigence type, PrioriteExigence priorite, Perimetre perimetre, DateOnly jour, CancellationToken ct = default);

    Task<Exigence> ConvertirIdeeAsync(Projet projet, Idee idee, TypeExigence type, PrioriteExigence priorite, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Crée une exigence en Brouillon, version 1, numérotée sous verrou (EXG-nnn continu par projet).</summary>
    Task<Exigence> AjouterAsync(Projet projet, Exigence saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Applique type, titre, description, priorité et source de <paramref name="saisie"/>.</summary>
    Task ModifierAsync(Projet projet, Exigence existante, Exigence saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    /// <summary>Transition valide (409 sinon) ; Validée et Rejetée sont réservées aux chefs (403).</summary>
    Task ChangerStatutAsync(Projet projet, Exigence exigence, StatutExigence statut, Perimetre perimetre, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Suppression logique d'une exigence encore Brouillon, version 1 (409 sinon).</summary>
    Task SupprimerAsync(Projet projet, Exigence exigence, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
