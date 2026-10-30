using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun.Evenements;

/// <summary>Le statut d'un ticket, d'une tâche ou d'un projet a changé (les phases passent par PhaseValidee / PhaseRejetee) ; destinataires : les abonnés.</summary>
public sealed record StatutElementModifie(TypeCibleCommentaire TypeCible, Guid CibleId, Guid ProjetId, Guid ActeurId) : IEvenementDomaine;
