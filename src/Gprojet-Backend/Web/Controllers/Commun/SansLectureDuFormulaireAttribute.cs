using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Gprojet.Backend.Web.Controllers.Commun;

/// <summary>Empêche MVC de lire le corps multipart dans un fournisseur de valeurs (il le consommerait avant le flux).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SansLectureDuFormulaireAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var fabriques = context.ValueProviderFactories;
        fabriques.RemoveType<FormValueProviderFactory>();
        fabriques.RemoveType<FormFileValueProviderFactory>();
        fabriques.RemoveType<JQueryFormValueProviderFactory>();
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
