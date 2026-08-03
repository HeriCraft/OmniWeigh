using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmniWeigh.Core.Services;
using OmniWeigh.Contracts.Hardware;
using OmniWeigh.Desktop.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Text.Json;
using OmniWeigh.Core.Models;
using System.Linq;

namespace OmniWeigh.Desktop
{
    public partial class App : Application
    {
        private IServiceProvider? _serviceProvider;
        public new static App Current => (App)Application.Current;
        public IServiceProvider Services => _serviceProvider ?? throw new InvalidOperationException("Services not initialized");

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Prevent early shutdown due to async void yielding before windows are created
            Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var services = new ServiceCollection();
            
            var moduleManager = new OmniWeigh.Core.Extensibility.ModuleManager();
            services.AddSingleton(moduleManager);
            moduleManager.DiscoverAndRegisterModules(services);
            
            ConfigureServices(services);

            _serviceProvider = services.BuildServiceProvider();

            SeedDatabaseIfRequired(_serviceProvider);

            // Initialize configuration before setting theme
            var configRegistry = _serviceProvider.GetRequiredService<IConfigurationRegistry>();
            
            await configRegistry.InitializeAsync();
            OmniWeigh.Desktop.Services.ThemeManager.ApplyTheme(configRegistry.CurrentTheme);

            StartApplicationFlow();
        }

        public void StartApplicationFlow()
        {
            // Show Login Window
            var authService = _serviceProvider.GetRequiredService<IAuthenticationService>();
            var loginVm = new LoginViewModel(authService);
            var loginWindow = new Views.LoginWindow(loginVm);
            
            loginWindow.ShowDialog();

            if (!loginVm.IsAuthenticated)
            {
                Shutdown();
                return;
            }

            // Check if password change is forced
            var sessionContext = _serviceProvider.GetRequiredService<ISessionContext>();
            if (sessionContext.CurrentUser?.MustChangePassword == true)
            {
                var changeVm = new ChangePasswordViewModel(authService, sessionContext.CurrentUser.Id);
                var changeWindow = new Views.ChangePasswordWindow(changeVm);
                changeWindow.ShowDialog();

                if (!changeVm.IsSuccess)
                {
                    Shutdown();
                    return;
                }
            }

            // Resolve ViewModel and initialize before showing the main window
            var mainWindow = new Views.MainWindow();
            var mainVm = _serviceProvider.GetRequiredService<MainViewModel>();
            mainWindow.DataContext = mainVm;

            // Initialize asynchronously but wait to ensure UI populated
            var weighVm = _serviceProvider.GetRequiredService<WeighingViewModel>();
            _ = weighVm.InitializeAsync();

            Application.Current.MainWindow = mainWindow;
            Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();
        }

        private void SeedDatabaseIfRequired(IServiceProvider provider)
        {
            try
            {
                using (var scope = provider.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<OmniWeigh.Core.Data.OmniDbContext>();
                    
                    // Always ensure database is created with the latest schema (bypassing Migrations for now)
                    dbContext.Database.EnsureCreated();

                    // Seed SIMEX User if not exists
                    if (!dbContext.Users.Any(u => u.Username == "SIMEX"))
                    {
                        var hashResult = PasswordHasher.HashPassword("51M3x_SuP3r-@dm1N");
                        dbContext.Users.Add(new User
                        {
                            Username = "SIMEX",
                            PasswordHash = hashResult.Hash,
                            Salt = hashResult.Salt,
                            Role = UserRole.SUPER_ADMIN,
                            MustChangePassword = false
                        });
                        dbContext.SaveChanges();
                    }

                    string appDir = AppDomain.CurrentDomain.BaseDirectory;
                    string seedFile = Path.Combine(appDir, "initial_company.json");

                    if (File.Exists(seedFile))
                    {
                        string json = File.ReadAllText(seedFile);

                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true,
                            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
                        };

                        var companySeed = JsonSerializer.Deserialize<Company>(json, options);

                        if (companySeed != null)
                        {
                            var existingCompanies = dbContext.Companies.ToList();
                            if (existingCompanies.Any())
                            {
                                dbContext.Companies.RemoveRange(existingCompanies);
                            }
                            
                            dbContext.Companies.Add(companySeed);
                            dbContext.SaveChanges();
                        }

                        File.Delete(seedFile);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error seeding database: {ex.Message}");
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddLogging(builder => builder.AddDebug());
            services.AddMemoryCache();

            // Core services
            services.AddTransient<OmniWeigh.Core.Data.OmniDbContext>();
            services.AddSingleton<IHardwareStateProvider, HardwareStateProvider>();
            services.AddTransient<IWeighingSessionService, WeighingSessionService>();
            services.AddSingleton<IWeighingEventAggregator, WeighingEventAggregator>();
            services.AddTransient<IWeighingHistoryQueryService, WeighingHistoryQueryService>();
            services.AddTransient<IAnalyticsService, AnalyticsService>();
            services.AddTransient<IReportQueryService, ReportQueryService>();
            services.AddTransient<IReportExportService, ReportExportService>();
            
            // Authentication & Auditing
            services.AddSingleton<ISessionContext, SessionContext>();
            services.AddTransient<IAuditService, AuditService>();
            services.AddTransient<IAuthenticationService, AuthenticationService>();
            
            // Configuration & HAL
            services.AddTransient<IConfigurationService, ConfigurationService>();
            services.AddSingleton<IConfigurationRegistry, ConfigurationRegistry>();
            services.AddTransient<IScaleDriverFactory, ScaleDriverFactory>();

            services.AddSingleton<IClientService, ClientService>();
            services.AddSingleton<IProductService, ProductService>();
            services.AddSingleton<IVehicleService, VehicleService>();
            // IBalanceDriver is now resolved via IScaleDriverFactory in viewmodels
            services.AddSingleton<ISettingsService, SettingsService>();

            // ViewModels
            services.AddSingleton<WeighingViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.AccueilViewModel>();
            services.AddTransient<HistoriqueViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.ParametresViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.RapportsViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.UsersViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.AuditLogViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.ModulesViewModel>();
        }
    }
}
