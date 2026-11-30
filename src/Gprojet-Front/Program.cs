using System.Globalization;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front;
using Gprojet.Front.Api;
using Gprojet.Front.Auth;
using Gprojet.Front.Services;
using Gprojet.Front.State;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Même origine que le backend (BFF) : adresses relatives, ni proxy ni CORS.
builder.Services.AddHttpClient<SanteApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<OrganisationApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<TypesProjetApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<ProjetsApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<PlanificationApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<TempsApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<ReportingApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<NotificationsApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<RechercheApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<VuesApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<ModelisationApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<DiagrammesApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<GenerationApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<DeploiementsApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<CadrageApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<ExigencesApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<RecetteApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<ConceptionApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<GitlabApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddHttpClient<BffApiClient>(c => c.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress));

builder.Services.AddAuthorizationCore(Politiques.Enregistrer);
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, BffAuthenticationStateProvider>();

builder.Services.AddLocalization();

builder.Services.AddScoped<UtilisateurCourantState>();
builder.Services.AddScoped<PerimetreState>();
builder.Services.AddScoped<NotificationUiService>();
builder.Services.AddScoped<ChargementService>();
builder.Services.AddScoped<GestionnaireErreursUi>();
builder.Services.AddScoped<OrganisationService>();
builder.Services.AddScoped<TypesProjetService>();
builder.Services.AddScoped<ProjetsService>();
builder.Services.AddScoped<PlanificationService>();
builder.Services.AddScoped<TempsService>();
builder.Services.AddScoped<PlanChargeService>();
builder.Services.AddScoped<ReportingService>();
builder.Services.AddScoped<ChronometreService>();
builder.Services.AddScoped<IFluxNotifications, FluxNotificationsSignalR>();
builder.Services.AddScoped<NotificationsService>();
builder.Services.AddScoped<RechercheService>();
builder.Services.AddScoped<FavorisNavigationService>();
builder.Services.AddScoped<PwaService>();
builder.Services.AddScoped<ParcoursAccueilService>();
builder.Services.AddScoped<MaJourneeService>();
builder.Services.AddScoped<VuesService>();
builder.Services.AddScoped<EditeurDiagrammeService>();
builder.Services.AddScoped<DiagrammeTexteService>();
builder.Services.AddScoped<VersionsModeleService>();
builder.Services.AddScoped<GenerationService>();
builder.Services.AddScoped<GitlabService>();
builder.Services.AddScoped<DeploiementService>();
builder.Services.AddScoped<IFluxCadrage, FluxCadrageSignalR>();
builder.Services.AddScoped<CadrageService>();
builder.Services.AddScoped<ExigencesService>();
builder.Services.AddScoped<RecetteService>();
builder.Services.AddScoped<ConceptionService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DelegationsState>();

var hote = builder.Build();

// Culture lue dans le cookie de langue AVANT le premier rendu (liste blanche, repli fr-MA).
var lue = ((IJSInProcessRuntime)hote.Services.GetRequiredService<IJSRuntime>()).Invoke<string>("gpLangue.lire");
var culture = CultureInfo.GetCultureInfo(Langues.Cultures.Contains(lue) ? lue : Langues.Defaut);
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;

await hote.RunAsync();
