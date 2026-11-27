using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class SprintMapper
{
    /// <summary>Après clôture, les points engagés sont ceux figés ; avant, la somme courante des points des tickets.</summary>
    public static SprintDto VersDto(Sprint sprint, decimal capaciteJh, decimal pointsCourants) =>
        new(sprint.Id, sprint.ProjetId, sprint.PhaseId, sprint.Numero, sprint.Nom, sprint.Objectif, sprint.DateDebut, sprint.DateFin,
            VersDto(sprint.Statut), capaciteJh, sprint.PointsEngages ?? pointsCourants, sprint.PointsTermines, sprint.VersionLigne);

    public static SprintDetailDto VersDetail(SprintDto sprint, IEnumerable<SprintMembre> membres, IEnumerable<SprintTicket> tickets) =>
        new(sprint, [.. membres.Select(VersDto)], [.. tickets.Select(VersDto)]);

    public static SprintTicketDto VersDto(SprintTicket t) =>
        new(t.TicketId, t.Ticket.Numero, t.Ticket.Titre, VersDto(t.Ticket.Statut.Categorie), t.Points, t.AjouteLe);

    public static partial SprintMembreDto VersDto(SprintMembre membre);

    public static partial PointRetrospectiveDto VersDto(PointRetrospective point);

    public static partial JourSprintDto VersDto(JourSprint jour);

    public static partial StatutDeSprint VersDto(StatutSprint statut);

    public static partial CategorieDeStatut VersDto(CategorieStatut categorie);

    /// <summary>Entité porteuse de la saisie (ni identifiant ni projet) ; <see cref="ISprintService"/> y applique les règles.</summary>
    [MapperIgnoreTarget(nameof(Sprint.Statut))]
    public static partial Sprint VersEntite(SaisieSprintDto dto);

    public static partial PointRetrospective VersEntite(SaisiePointRetrospectiveDto dto);

    public static partial TypePointRetrospective VersEntite(TypeDePointRetrospective type);
}
