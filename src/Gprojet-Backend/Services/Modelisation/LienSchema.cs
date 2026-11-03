namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Trait entre deux nœuds (indices dans <see cref="SchemaDiagramme.Noeuds"/>), avec libellés de milieu et d'extrémités ; <see cref="Heritage"/> = généralisation.</summary>
public sealed record LienSchema(int Source, int Cible, string? Libelle, string? LibelleSource, string? LibelleCible, bool Heritage);
