using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun.Evenements;

/// <summary>
/// Le statut d'un ticket, d'une tâche ou d'un projet a changé (les phases passent par PhaseValidee / PhaseRejetee) ; destinataires : les abonnés.
/// <see cref="Profondeur"/> : 0 pour un changement fait par un agent, n pour le n-ième changement d'une chaîne de règles d'automatisation.
/// </summary>
public sealed record StatutElementModifie(TypeCibleCommentaire TypeCible, Guid CibleId, Guid ProjetId, Guid ActeurId, int Profondeur = 0) : IEvenementDomaine;
