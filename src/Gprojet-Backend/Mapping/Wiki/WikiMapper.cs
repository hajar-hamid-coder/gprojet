using Gprojet.Backend.Contracts.Wiki;
using Gprojet.Backend.Entities.Wiki;
using Gprojet.Backend.Services.Wiki;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Wiki;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class WikiMapper
{
    public static PageWikiDto VersDto(PageWiki page, IReadOnlyList<LienWiki> liens) => Brut(page) with { Liens = [.. liens.Select(VersDto)] };

    public static partial PageWikiResumeDto VersResume(PageWiki page);

    public static partial VersionPageWikiDto VersDto(VersionPageWiki version);

    public static partial ModeleWikiDto VersDto(ModeleWiki modele);

    public static partial LigneDiffWikiDto VersDto(LigneDiff ligne);

    public static partial LienWikiDto VersDto(LienWiki lien);

    /// <summary>Entité porteuse de la saisie (ni identifiant ni projet) ; <see cref="IWikiService"/> y applique les règles.</summary>
    public static partial PageWiki VersEntite(SaisiePageWikiDto dto);

    private static partial PageWikiDto Brut(PageWiki page);
}
