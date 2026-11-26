namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Nœud de l'arborescence d'un wiki : la liste est plate, l'arbre se reconstruit par <c>ParentId</c> (tri : ordre puis titre).</summary>
public sealed record PageWikiResumeDto(Guid Id, Guid? ParentId, string Titre, int Ordre, int NumeroVersion);
