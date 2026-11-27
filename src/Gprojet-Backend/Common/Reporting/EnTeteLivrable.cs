namespace Gprojet.Backend.Common.Reporting;

/// <summary>Cartouche d'un livrable documentaire : projet (code et intitulé), entité porteuse (en-tête et logo générique, H-007) et date d'édition.</summary>
public sealed record EnTeteLivrable(string Projet, string Entite, DateOnly Date);
