using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Commun;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class PieceJointeMapper
{
    public static partial PieceJointeDto VersDto(PieceJointe pieceJointe, string televerseParLibelle);

    public static TypeCibleCommentaire VersEntite(TypeDeCibleCommentaire type) => CommentaireMapper.VersEntite(type);
}
