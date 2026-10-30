using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class CommentaireMapper
{
    public static partial CommentaireDto VersDto(Commentaire commentaire, int profondeur, string auteurLibelle);

    public static partial TypeCibleCommentaire VersEntite(TypeDeCibleCommentaire type);
}
