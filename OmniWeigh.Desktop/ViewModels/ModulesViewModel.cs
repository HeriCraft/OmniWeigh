using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Extensibility;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class ModuleItemViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _moduleId = string.Empty;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _version = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private bool _isEnabled;
        
        [ObservableProperty]
        private bool _isLoaded;
    }

    public class NavigationRebuildMessage { }

    public partial class ModulesViewModel : ObservableObject
    {
        private readonly ModuleManager _moduleManager;
        private readonly OmniWeigh.Core.Services.ISessionContext _sessionContext;
        
        [ObservableProperty]
        private ObservableCollection<ModuleItemViewModel> _modules = new ObservableCollection<ModuleItemViewModel>();

        public bool IsAdmin => _sessionContext.CurrentUser?.Role == OmniWeigh.Core.Models.UserRole.ADMIN || _sessionContext.CurrentUser?.Role == OmniWeigh.Core.Models.UserRole.SUPER_ADMIN;

        public ICommand ToggleModuleCommand { get; }
        public ICommand InstallModuleCommand { get; }

        public ModulesViewModel(ModuleManager moduleManager, OmniWeigh.Core.Services.ISessionContext sessionContext)
        {
            _moduleManager = moduleManager;
            _sessionContext = sessionContext;
            ToggleModuleCommand = new RelayCommand<ModuleItemViewModel>(OnToggleModule);
            InstallModuleCommand = new RelayCommand(_ => OnInstallModule());
            
            LoadModulesAsync();
        }

        private async void LoadModulesAsync()
        {
            Modules.Clear();
            
            using var dbContext = new OmniDbContext();
            var states = dbContext.ModuleStates.ToList();
            
            // Note: In a real system, you might also scan the directory again to find installed but unloaded modules.
            // For now, we list whatever states are in DB, plus any active ones.
            foreach (var state in states)
            {
                var loadedModule = _moduleManager.ActiveModules.FirstOrDefault(m => m.ModuleId == state.ModuleId);
                Modules.Add(new ModuleItemViewModel
                {
                    ModuleId = state.ModuleId,
                    Name = loadedModule?.Name ?? state.ModuleId,
                    Version = loadedModule?.Version ?? "N/A",
                    Description = loadedModule?.Description ?? "Module (état enregistré en base)",
                    IsEnabled = state.IsEnabled,
                    IsLoaded = loadedModule != null
                });
            }
        }

        private void OnToggleModule(ModuleItemViewModel? moduleItem)
        {
            if (moduleItem == null) return;
            
            using var dbContext = new OmniDbContext();
            var state = dbContext.ModuleStates.FirstOrDefault(m => m.ModuleId == moduleItem.ModuleId);
            
            if (state != null)
            {
                state.IsEnabled = moduleItem.IsEnabled;
                dbContext.SaveChanges();
                
                WeakReferenceMessenger.Default.Send(new NavigationRebuildMessage());
            }
        }

        private void OnInstallModule()
        {
            if (!IsAdmin) return;

            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Fichiers DLL (*.dll)|*.dll|Tous les fichiers (*.*)|*.*",
                Title = "Sélectionner un module OmniWeigh (.dll)"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    string sourcePath = openFileDialog.FileName;
                    string fileName = System.IO.Path.GetFileName(sourcePath);
                    string targetDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Modules");
                    
                    if (!System.IO.Directory.Exists(targetDirectory))
                    {
                        System.IO.Directory.CreateDirectory(targetDirectory);
                    }

                    string targetPath = System.IO.Path.Combine(targetDirectory, fileName);
                    
                    if (System.IO.File.Exists(targetPath))
                    {
                        System.Windows.MessageBox.Show("Ce module existe déjà. Veuillez le supprimer d'abord ou changer le nom de fichier.", "Module existant", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                        return;
                    }

                    System.IO.File.Copy(sourcePath, targetPath);
                    
                    System.Windows.MessageBox.Show("Le module a été installé avec succès. Veuillez redémarrer l'application pour charger le module.", "Succès", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                    
                    // Note: We could dynamically call DiscoverAndRegisterModules but DI container is already built. 
                    // A restart is much safer for full plugin dependency injection.
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Erreur lors de l'installation : {ex.Message}", "Erreur", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
        }
    }
}
