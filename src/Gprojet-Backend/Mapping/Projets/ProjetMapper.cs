using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Projets;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ProjetMapper
{
    [MapProperty(nameof(Projet.VersionLigne), nameof(ProjetDto.Version))]
    [MapperIgnoreTarget(nameof(ProjetDto.PeutEcrireSuivi))] // calculés par l'orchestrateur à la lecture d'un projet
    [MapperIgnoreTarget(nameof(ProjetDto.PeutGererEquipe))]
    public static partial ProjetDto VersDto(Projet projet);

    public static partial ProjetResumeDto VersResume(Projet projet);

    public static partial PhaseProjetDto VersDto(Phase phase);

    /// <summary>Exige les navigations EntiteSource et EntiteCible chargées (libellés aplatis).</summary>
    [MapperIgnoreTarget(nameof(AffectationDto.AffecteParLibelle))] // renseigné par l'orchestrateur
    [MapperIgnoreTarget(nameof(AffectationDto.ReponduParLibelle))]
    public static partial AffectationDto VersDto(AffectationProjet affectation);

    [MapProperty(nameof(MembreProjet.VersionLigne), nameof(MembreProjetDto.Version))]
    [MapperIgnoreTarget(nameof(MembreProjetDto.AgentLibelle))] // renseigné par la liste
    [MapperIgnoreTarget(nameof(MembreProjetDto.Avertissement))] // renseigné par l'orchestrateur après un ajout / une modification
    public static partial MembreProjetDto VersDto(MembreProjet membre);

    [MapProperty(nameof(Jalon.VersionLigne), nameof(JalonDto.Version))]
    public static partial JalonDto VersDto(Jalon jalon);

    [MapProperty(nameof(ElementRaid.VersionLigne), nameof(ElementRaidDto.Version))]
    [MapperIgnoreTarget(nameof(ElementRaidDto.ResponsableLibelle))] // renseigné par la liste
    public static partial ElementRaidDto VersDto(ElementRaid element);

    [MapperIgnoreTarget(nameof(HistoriqueProjetDto.AgentLibelle))] // renseigné par l'orchestrateur
    [MapProperty(nameof(Historique.CibleId), nameof(HistoriqueProjetDto.ProjetId))]
    public static partial HistoriqueProjetDto VersDto(Historique ligne);

    public static partial EntiteCreationDto VersCreation(EntiteOrganisationnelle entite);

    public static partial NiveauOrganigramme VersContrat(NiveauEntite niveau);

    public static partial TypeElementRaid VersEntite(TypeDeRaid type);

    public static partial StatutElementRaid VersEntite(StatutDeRaid statut);

    [MapperIgnoreTargetValue(NiveauOrganigramme.Direction)] // une cible n'est jamais une direction
    private static partial NiveauOrganigramme VersDto(NiveauCible niveau);

    public static partial RoleProjet VersEntite(RoleDeProjet role);

    public static partial Priorite VersEntite(PrioriteProjet priorite);

    public static partial Classification VersEntite(ClassificationProjet classification);

    public static partial StatutProjet VersEntite(StatutDeProjet statut);

    public static partial Meteo VersEntite(MeteoProjet meteo);
}
