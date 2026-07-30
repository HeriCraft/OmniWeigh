using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmniWeigh.Core.Services;
using OmniWeigh.Core.Drivers;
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

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);

            _serviceProvider = services.BuildServiceProvider();

            SeedDatabaseIfRequired(_serviceProvider);

            // Resolve ViewModel and initialize before showing the main window
            var mainWindow = new Views.MainWindow();
            var vm = _serviceProvider.GetRequiredService<WeighingViewModel>();
            mainWindow.DataContext = vm;

            // Initialize configuration before setting theme
            var configRegistry = _serviceProvider.GetRequiredService<IConfigurationRegistry>();
            _ = Task.Run(async () =>
            {
                await configRegistry.InitializeAsync();
                Application.Current.Dispatcher.Invoke(() => 
                {
                    OmniWeigh.Desktop.Services.ThemeManager.ApplyTheme(configRegistry.CurrentTheme);
                });
            });

            // Initialize asynchronously but wait to ensure UI populated
            _ = vm.InitializeAsync();

            mainWindow.Show();
        }

        private void SeedDatabaseIfRequired(IServiceProvider provider)
        {
            try
            {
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
                        using (var scope = provider.CreateScope())
                        {
                            var dbContext = scope.ServiceProvider.GetRequiredService<OmniWeigh.Core.Data.OmniDbContext>();
                            
                            dbContext.Database.Migrate();

                            if (!dbContext.Companies.Any())
                            {
                                dbContext.Companies.Add(companySeed);
                                dbContext.SaveChanges();
                            }
                        }
                    }

                    File.Delete(seedFile);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error seeding company: {ex.Message}");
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
            
            // Configuration & HAL
            services.AddTransient<IConfigurationService, ConfigurationService>();
            services.AddSingleton<IConfigurationRegistry, ConfigurationRegistry>();
            services.AddTransient<IScaleDriverFactory, ScaleDriverFactory>();

            services.AddSingleton<IClientService, ClientService>();
            services.AddSingleton<IProductService, ProductService>();
            services.AddSingleton<IVehicleService, VehicleService>();
            services.AddSingleton<IBalanceDriver, GenericAsciiBalanceDriver>();
            services.AddSingleton<ISettingsService, SettingsService>();

            // ViewModels
            services.AddSingleton<WeighingViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.AccueilViewModel>();
            services.AddTransient<HistoriqueViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.ParametresViewModel>();
            services.AddTransient<OmniWeigh.Desktop.ViewModels.RapportsViewModel>();
        }
    }
}
