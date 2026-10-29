using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>Lien du réseau CPM ; <see cref="Delai"/> en jours ouvrés (négatif = avance).</summary>
internal sealed record LienCpm(Guid Predecesseur, Guid Successeur, TypeLienDependance Type = TypeLienDependance.FinDebut, int Delai = 0);
