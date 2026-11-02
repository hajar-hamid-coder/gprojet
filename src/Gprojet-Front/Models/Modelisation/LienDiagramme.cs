namespace Gprojet.Front.Models.Modelisation;

/// <summary>Trait transmis au canevas entre deux nœuds, avec libellés de milieu et d'extrémités ; <see cref="Heritage"/> = flèche de généralisation.</summary>
public sealed record LienDiagramme(string Id, string Source, string Cible, string? Libelle, string? LibelleSource, string? LibelleCible, bool Heritage);
