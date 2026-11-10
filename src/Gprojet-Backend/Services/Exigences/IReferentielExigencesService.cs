using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Exigences;

/// <summary>Règles de gestion (RG-nnn continu par projet) et glossaire (terme unique par projet, insensible à la casse : 409). Droit : écriture (403 / 422).</summary>
public interface IReferentielExigencesService
{
    Task AjouterRegleAsync(Projet projet, RegleGestion saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierRegleAsync(Projet projet, RegleGestion existante, RegleGestion saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerRegleAsync(Projet projet, RegleGestion regle, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task AjouterTermeAsync(Projet projet, TermeGlossaire saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task ModifierTermeAsync(Projet projet, TermeGlossaire existant, TermeGlossaire saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default);

    Task SupprimerTermeAsync(Projet projet, TermeGlossaire terme, Guid acteurId, DateOnly jour, CancellationToken ct = default);
}
