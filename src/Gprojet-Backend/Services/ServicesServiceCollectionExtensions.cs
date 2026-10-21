using Gprojet.Backend.Common;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Services;

public static class ServicesServiceCollectionExtensions
{
    /// <summary>Services métier (portée requête).</summary>
    public static IServiceCollection AddGpServices(this IServiceCollection services)
    {
        services.AddScoped<PerimetreService>();
        services.AddScoped<IPerimetreService>(sp => sp.GetRequiredService<PerimetreService>());
        services.AddScoped<IPerimetreCourant>(sp => sp.GetRequiredService<PerimetreService>()); // même instance : calcul unique par requête
        services.AddScoped<IOrganigrammeService, OrganigrammeService>();
        services.AddScoped<IAgentService, AgentService>();
        return services;
    }
}
