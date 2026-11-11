namespace Gprojet.Backend.Contracts.Conception;

public sealed record NoeudEcranDto(Guid Id, int Numero, string Nom, TypeDeEcran TypeEcran, StatutDeEcran Statut, IReadOnlyList<LienParcoursDto> Liens)
{
    public string Code => $"ECR-{Numero:D3}";
}
