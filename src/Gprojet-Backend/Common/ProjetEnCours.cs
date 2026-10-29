namespace Gprojet.Backend.Common;

/// <summary>Projet EN_COURS et les deux personnes à alerter : son chef de projet et le chef de l'entité détentrice (porteuse, sinon créatrice).</summary>
public sealed record ProjetEnCours(Guid Id, string Code, Guid? ChefProjetId, Guid? ResponsableEntiteId);
