using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Common;

/// <summary>Entité organisationnelle telle que le plan de charge la lit (identité, niveau et chemin <c>ltree</c>).</summary>
public sealed record EntitePlanCharge(Guid Id, string Libelle, NiveauEntite Niveau, string Chemin);
