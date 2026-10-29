using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Le recalcul du planning repousse la fin prévue du projet de <see cref="GlissementJ"/> jours ouvrés : alerte au chef de projet (P9).</summary>
public sealed record FinProjetGlissee(Guid ProjetId, Guid? ChefProjetId, DateOnly AncienneFin, DateOnly NouvelleFin, int GlissementJ, Guid ActeurId) : IEvenementDomaine;
