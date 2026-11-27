using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Planification;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class AutomatisationMapper
{
    public static RegleAutomatisationDto VersDto(RegleAutomatisation regle) =>
        new(regle.Id, regle.ProjetId, regle.Nom, regle.EstActive, VersDto(regle.Declencheur), regle.SiStatutId,
            regle.SiPriorite is { } p ? VersDto(p) : null, regle.SiTypeTicketId, regle.SiBloquant, regle.SiJoursInactif,
            [.. regle.Actions.Where(a => !a.EstSupprime).OrderBy(a => a.Ordre).Select(VersDto)]);

    [MapProperty(nameof(ActionAutomatisation.TypeAction), nameof(ActionAutomatisationDto.Type))]
    public static partial ActionAutomatisationDto VersDto(ActionAutomatisation action);

    public static partial ExecutionAutomatisationDto VersDto(ExecutionAutomatisation execution);

    public static partial DeclencheurDeRegle VersDto(DeclencheurAutomatisation declencheur);

    private static partial Contracts.Projets.PrioriteProjet VersDto(Entities.Projets.Priorite priorite);

    /// <summary>Règle porteuse de la saisie (ni identifiant ni projet), actions numérotées 1..n dans l'ordre reçu.</summary>
    public static RegleAutomatisation VersEntite(SaisieRegleAutomatisationDto dto)
    {
        var regle = new RegleAutomatisation
        {
            Nom = dto.Nom.Trim(),
            EstActive = dto.EstActive,
            Declencheur = VersEntite(dto.Declencheur),
            SiStatutId = dto.SiStatutId,
            SiPriorite = dto.SiPriorite is { } p ? VersEntite(p) : null,
            SiTypeTicketId = dto.SiTypeTicketId,
            SiBloquant = dto.SiBloquant,
            SiJoursInactif = (short?)dto.SiJoursInactif,
        };
        foreach (var (action, i) in dto.Actions.Select((a, i) => (a, i)))
        {
            regle.Actions.Add(new ActionAutomatisation
            {
                Ordre = (short)(i + 1),
                TypeAction = VersEntite(action.Type),
                AgentId = action.AgentId,
                StatutId = action.StatutId,
                Destinataire = action.Destinataire is { } d ? VersEntite(d) : null,
            });
        }

        return regle;
    }

    private static partial DeclencheurAutomatisation VersEntite(DeclencheurDeRegle declencheur);

    private static partial TypeActionAutomatisation VersEntite(ActionDeRegle type);

    private static partial DestinataireAutomatisation VersEntite(DestinataireDeRegle destinataire);

    private static partial Entities.Projets.Priorite VersEntite(Contracts.Projets.PrioriteProjet priorite);
}
