using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Commun;

/// <summary>Table commun.abonnement : un agent suit un élément (mêmes cibles que les commentaires).</summary>
public class Abonnement : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public TypeCibleCommentaire TypeCible { get; set; }

    public Guid CibleId { get; set; }

    public Agent Agent { get; set; } = null!;
}
