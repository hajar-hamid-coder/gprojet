namespace Gprojet.Backend.Contracts.Exigences;

public sealed record ConvertirEnExigenceDto(TypeDeExigence TypeExigence = TypeDeExigence.Fonctionnelle, PrioriteDeExigence Priorite = PrioriteDeExigence.Should);
