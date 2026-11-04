using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>Surcharge enregistrée (suivie, à valider par l'appelant) ou erreurs du rendu d'essai (rien n'est enregistré) ; jamais les deux.</summary>
public sealed record ResultatTemplate(TemplateGeneration? Surcharge, IReadOnlyList<ErreurGeneration> Erreurs)
{
    public bool EstReussi => Surcharge is not null;
}
