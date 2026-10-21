using System.Linq.Expressions;
using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Repositories.Organisation;

/// <summary>Définition unique d'une délégation active (périmètre, droits, claim DELEGATAIRE).</summary>
internal static class DelegationsActives
{
    /// <summary>Reçue par l'agent, couvrant le jour (bornes incluses), sur une entité active dont le délégant est toujours responsable.</summary>
    public static Expression<Func<Delegation, bool>> Recues(Guid delegataireId, DateOnly jour) =>
        d => d.DelegataireId == delegataireId && d.DateDebut <= jour && d.DateFin >= jour
             && d.Entite.Actif && d.Entite.ResponsableId == d.DelegantId;
}
