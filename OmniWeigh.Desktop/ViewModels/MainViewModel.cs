using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using OmniWeigh.Contracts;
using OmniWeigh.Core.Extensibility;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services;
using OmniWeigh.Sdk;
using OmniWeigh.Desktop.Views.Pages;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class MainViewModel : ObservableObject, IRecipient<NavigationRebuildMessage>
    {
        private readonly LoadedModulesProvider _modulesProvider;
        private readonly ISessionContext _sessionContext;
        private readonly IServiceProvider _serviceProvider;

        [ObservableProperty]
        private ObservableCollection<NavigationItem> _navigationItems = new ObservableCollection<NavigationItem>();

        [ObservableProperty]
        private NavigationItem? _selectedMenuItem;

        [ObservableProperty]
        private object? _currentView;

        public User? CurrentUser => _sessionContext.CurrentUser;
        
        // Expose WeighingViewModel properties needed in MainWindow like BalanceModel, ComPort, etc.
        public WeighingViewModel WeighingVM { get; }

        public MainViewModel(
            LoadedModulesProvider modulesProvider, 
            ISessionContext sessionContext, 
            IServiceProvider serviceProvider,
            WeighingViewModel weighingVM)
        {
            _modulesProvider = modulesProvider;
            _sessionContext = sessionContext;
            _serviceProvider = serviceProvider;
            WeighingVM = weighingVM;

            WeakReferenceMessenger.Default.RegisterAll(this);

            BuildNavigationMenu();

            // Set default view
            if (_sessionContext.IsSuperAdmin())
            {
                var usersItem = NavigationItems.FirstOrDefault(n => n.Title.Contains("Utilisateurs"));
                if (usersItem != null) OnSelectMenu(usersItem);
            }
            else
            {
                var accueilItem = NavigationItems.FirstOrDefault(n => n.Title.Contains("Accueil"));
                if (accueilItem != null) OnSelectMenu(accueilItem);
            }
        }

        public void BuildNavigationMenu()
        {
            var items = new ObservableCollection<NavigationItem>
            {
                new NavigationItem { Title = "🏠   Accueil", Order = 10, TargetViewType = typeof(AccueilView) },
                new NavigationItem { Title = "👥   Clients", Order = 20, TargetViewType = typeof(ClientsView) },
                new NavigationItem { Title = "🚚   Véhicules", Order = 30, TargetViewType = typeof(VehiculesView) },
                new NavigationItem { Title = "📦   Produits", Order = 40, TargetViewType = typeof(ProduitsView) },
                new NavigationItem { Title = "⚖️   Prise de poids", Order = 50, TargetViewType = typeof(PriseDePoidsView) },
                new NavigationItem { Title = "📋   Historique", Order = 60, TargetViewType = typeof(HistoriqueView) },
                new NavigationItem { Title = "📊   Rapports", Order = 70, TargetViewType = typeof(RapportsView) },
                new NavigationItem { Title = "⚙️   Paramètres", Order = 80, TargetViewType = typeof(ParametresView), RequiredRole = "ADMIN" },
                new NavigationItem { Title = "🔐   Utilisateurs", Order = 90, TargetViewType = typeof(UsersView), RequiredRole = "SUPER_ADMIN" },
                new NavigationItem { Title = "📖   Journal (Audit)", Order = 100, TargetViewType = typeof(AuditLogView), RequiredRole = "SUPER_ADMIN" }
            };

            // Add dynamic external modules
            foreach (var module in _modulesProvider.Modules)
            {
                if (module is IModuleNavigation nav)
                {
                    items.Add(new NavigationItem
                    {
                        Title = $"{nav.MenuIcon}   {nav.MenuTitle}",
                        Order = nav.MenuOrder,
                        TargetViewType = nav.ViewType,
                        RequiredFeatureCode = nav.RequiredPermissionCode
                    });
                }
            }

            // Filter by permissions and sort by Order
            var filteredItems = items
                .Where(HasPermission)
                .OrderBy(i => i.Order)
                .ToList();

            NavigationItems.Clear();
            foreach (var item in filteredItems)
            {
                NavigationItems.Add(item);
            }
        }

        private bool HasPermission(NavigationItem item)
        {
            if (string.IsNullOrEmpty(item.RequiredRole)) return true;

            var roleLevels = new System.Collections.Generic.Dictionary<string, int>
            {
                { "USER", 1 },
                { "ADMIN", 2 },
                { "SUPER_ADMIN", 3 }
            };

            var userRole = CurrentUser?.Role.ToString() ?? "USER";
            var requiredLevel = roleLevels.TryGetValue(item.RequiredRole, out int reqLvl) ? reqLvl : 1;
            var userLevel = roleLevels.TryGetValue(userRole, out int usrLvl) ? usrLvl : 1;

            if (userLevel < requiredLevel) return false;
            
            if (!string.IsNullOrEmpty(item.RequiredFeatureCode))
            {
                return _sessionContext.HasPermission(item.RequiredFeatureCode);
            }
            
            return true;
        }

        public void Receive(NavigationRebuildMessage message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                BuildNavigationMenu();
            });
        }

        [RelayCommand]
        public void OnSelectMenu(NavigationItem? item)
        {
            if (item == null) return;

            if (item.TargetViewType == typeof(OmniWeigh.Desktop.Views.Pages.PriseDePoidsView))
            {
                var dialog = new OmniWeigh.Desktop.Views.Dialogs.PreSessionWarningDialog();
                if (System.Windows.Application.Current.MainWindow != null && System.Windows.Application.Current.MainWindow.IsLoaded)
                {
                    dialog.Owner = System.Windows.Application.Current.MainWindow;
                }

                if (dialog.ShowDialog() == true && dialog.SessionStarted)
                {
                    SelectedMenuItem = item;
                    SetCurrentView(item);
                }
                else
                {
                    var accueilItem = NavigationItems.FirstOrDefault(n => n.Title.Contains("Accueil"));
                    if (accueilItem != null)
                    {
                        SelectedMenuItem = accueilItem;
                        SetCurrentView(accueilItem);
                    }
                }
                return;
            }

            SelectedMenuItem = item;
            SetCurrentView(item);
        }

        private void SetCurrentView(NavigationItem item)
        {
            // Try to resolve from DI, if not registered create an instance (plugins might register their views in DI, or might not)
            try
            {
                object view;
                try
                {
                    view = _serviceProvider.GetService(item.TargetViewType) ?? Activator.CreateInstance(item.TargetViewType);
                }
                catch (Exception instantiateEx)
                {
                    var errorHost = new OmniWeigh.Desktop.Views.Controls.SafePluginHost(null);
                    errorHost.ShowError(instantiateEx);
                    CurrentView = errorHost;
                    return;
                }

                if (view is System.Windows.FrameworkElement element && element.DataContext == null)
                {
                    element.DataContext = WeighingVM;
                }

                // Check if this view comes from an external assembly
                if (item.TargetViewType.Assembly != typeof(MainViewModel).Assembly)
                {
                    CurrentView = new OmniWeigh.Desktop.Views.Controls.SafePluginHost(view);
                }
                else
                {
                    CurrentView = view;
                }
            }
            catch (Exception ex)
            {
                var errorHost = new OmniWeigh.Desktop.Views.Controls.SafePluginHost(null);
                errorHost.ShowError(ex);
                CurrentView = errorHost;
                System.Diagnostics.Debug.WriteLine($"Error navigating to {item.TargetViewType}: {ex.Message}");
            }
        }

        [RelayCommand]
        private void OnLogout()
        {
            var authService = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<IAuthenticationService>(_serviceProvider);
            authService.Logout();

            System.Windows.Application.Current.ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
            System.Windows.Application.Current.MainWindow.Close();
            App.Current.StartApplicationFlow();
        }
    }
}
