using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun.Evenements;

/// <summary>Un membre du projet est mentionné (@matricule) dans un commentaire ; destinataire de la notification : MentionneId.</summary>
public sealed record AgentMentionne(Guid CommentaireId, TypeCibleCommentaire TypeCible, Guid CibleId, Guid ProjetId, Guid MentionneId, Guid AuteurId) : IEvenementDomaine;
