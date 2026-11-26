namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Création d'une campagne : une exécution « non exécutée » est ouverte pour chaque cas actif du plan.</summary>
public sealed record SaisieCampagneTestDto(
    Guid PlanTestId,
    string Titre,
    string Version,
    TypeDeCampagne TypeCampagne = TypeDeCampagne.Vabf,
    Guid? EnvironnementId = null);
