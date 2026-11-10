using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>
/// Conversion d'un post-it ou d'une idée en exigence (numéro EXG-nnn, statut Brouillon, lien source conservé). À appeler dans la transaction
/// du cas d'usage. Une seule exigence par source : 409 sinon. Droit : écriture (403 / 422) ; post-it : animateur de la session ou chef (403).
/// </summary>
public interface IExigenceService
{
    Task<Exigence> ConvertirPostItAsync(Projet projet, SessionAtelier session, PostIt postIt, TypeExigence type, PrioriteExigence priorite, Perimetre perimetre, DateOnly jour, CancellationToken ct = default);

    Task<Exigence> ConvertirIdeeAsync(Projet projet, Idee idee, TypeExigence type, PrioriteExigence priorite, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
