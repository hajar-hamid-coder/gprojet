namespace Gprojet.Backend.Services.Generation;

/// <summary>Provenance d'un template résolu, du moins au plus prioritaire.</summary>
public enum OrigineTemplate
{
    /// <summary>Ressource embarquée dans l'assembly (template par défaut).</summary>
    Embarque,

    /// <summary><c>modelisation.template_generation</c> sans configuration (<c>config_id</c> NULL) : surcharge pour toute la plateforme.</summary>
    Global,

    /// <summary><c>modelisation.template_generation</c> de la configuration du projet : surcharge propre au projet.</summary>
    Projet,
}
