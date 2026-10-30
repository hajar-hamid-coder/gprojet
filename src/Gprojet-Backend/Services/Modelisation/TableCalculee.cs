namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Table du MLD calculé ; source : l'entité (table d'entité) ou l'association (table d'association), exactement une des deux.</summary>
public sealed record TableCalculee(
    string Schema,
    string Nom,
    Guid? EntiteSourceId,
    Guid? AssociationSourceId,
    IReadOnlyList<ColonneCalculee> Colonnes,
    IReadOnlyList<CleEtrangereCalculee> ClesEtrangeres,
    IReadOnlyList<ContrainteCalculee> Contraintes)
{
    public bool EstTableAssociation => AssociationSourceId is not null;
}
