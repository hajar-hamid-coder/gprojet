namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Page de wiki avec son Markdown courant ; <c>Liens</c> résout les <c>[[ticket:NUMERO]]</c> du contenu (titre absent si le ticket est inconnu ou hors périmètre).</summary>
public sealed record PageWikiDto(Guid Id, Guid ProjetId, Guid? ParentId, string Titre, string Contenu, int Ordre, int NumeroVersion)
{
    public IReadOnlyList<LienWikiDto> Liens { get; init; } = [];
}
