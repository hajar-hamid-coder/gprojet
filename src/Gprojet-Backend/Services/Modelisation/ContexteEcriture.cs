using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Projet verrouillé (chargé avec son équipe), modèle visé (absent à la création d'un modèle), acteur et jour d'une écriture.</summary>
public sealed record ContexteEcriture(Projet Projet, ModeleDomaine? Modele, Guid ActeurId, DateOnly Jour)
{
    /// <summary>Modèle visé ; toute écriture hors création de modèle en a un.</summary>
    public ModeleDomaine ModeleRequis => Modele ?? throw new InvalidOperationException("Écriture sans modèle.");
}
