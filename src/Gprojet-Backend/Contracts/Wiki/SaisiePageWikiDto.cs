namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>
/// Création ou modification d'une page : <c>ParentId</c> nul = racine. Le contenu est du Markdown ; un lien vers un ticket s'écrit <c>[[ticket:NUMERO]]</c>.
/// À la création, un contenu vide est remplacé par celui du modèle <c>ModeleCode</c> (ignoré à la modification). <c>Commentaire</c> décrit la version créée.
/// </summary>
public sealed record SaisiePageWikiDto(Guid? ParentId, string Titre, string? Contenu, int Ordre, string? Commentaire, string? ModeleCode);
