using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Entities.Cadrage;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Cadrage;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class CadrageMapper
{
    [MapperIgnoreTarget(nameof(SessionAtelierDto.MinuteurFinLe))] // calculés par l'orchestrateur (horloge serveur, droits de l'appelant)
    [MapperIgnoreTarget(nameof(SessionAtelierDto.MaintenantServeur))]
    [MapperIgnoreTarget(nameof(SessionAtelierDto.PeutEcrire))]
    [MapperIgnoreTarget(nameof(SessionAtelierDto.PeutAnimer))]
    public static partial SessionAtelierDto VersDto(SessionAtelier session);

    // L'auteur n'est jamais mappé ici : l'orchestrateur ne le renseigne que hors mode anonyme.
    [MapperIgnoreTarget(nameof(PostItDto.Auteur))]
    [MapperIgnoreTarget(nameof(PostItDto.EstMien))]
    [MapperIgnoreTarget(nameof(PostItDto.NbVotes))]
    [MapperIgnoreTarget(nameof(PostItDto.AVote))]
    [MapperIgnoreTarget(nameof(PostItDto.ExigenceCode))]
    public static partial PostItDto VersDto(PostIt postIt);

    [MapperIgnoreTarget(nameof(IdeeDto.Auteur))]
    public static partial IdeeDto VersDto(Idee idee);

    public static partial TypeAtelier VersEntite(TypeDAtelier type);

    public static partial StatutIdee VersEntite(StatutDeIdee statut);
}
