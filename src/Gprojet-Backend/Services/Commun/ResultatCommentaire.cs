using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>Commentaire écrit et événements à publier une fois la transaction validée.</summary>
public sealed record ResultatCommentaire(Commentaire Commentaire, IReadOnlyList<IEvenementDomaine> Evenements);
