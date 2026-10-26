using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>Membre touché par une opération d'équipe, avec l'avertissement de surcharge éventuel (non bloquant).</summary>
public sealed record ResultatEquipe(MembreProjet Membre, string? Avertissement);
