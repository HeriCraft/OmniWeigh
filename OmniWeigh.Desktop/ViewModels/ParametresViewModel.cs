using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using OmniWeigh.Contracts.Hardware;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services;
using OmniWeigh.Desktop.Views.Dialogs;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class ParametresViewModel : ObservableObject
    {
        private readonly IConfigurationRegistry _configRegistry;
        private readonly IAuditService _auditService;
        private readonly ISessionContext _sessionContext;

        [ObservableProperty]
        private string _companyName = string.Empty;

        [ObservableProperty]
        private string _companySlogan = string.Empty;

        [ObservableProperty]
        private string _companyAddress1 = string.Empty;

        [ObservableProperty]
        private string _companyAddress2 = string.Empty;

        [ObservableProperty]
        private string _companyPhone = string.Empty;

        [ObservableProperty]
        private string _companyEmail = string.Empty;

        [ObservableProperty]
        private string? _companyLogoPath = null;

        public string AppVersion => System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";

        // Application Settings
        public ObservableCollection<string> AvailableScaleDrivers { get; } = new ObservableCollection<string>
        {
            "MockBalanceDriver",
            "SerialPortDriver"
        };

        [ObservableProperty]
        private string _selectedScaleDriver = "MockBalanceDriver";

        public ObservableCollection<string> AvailableComPorts { get; } = new ObservableCollection<string>();

        [ObservableProperty]
        private string _selectedComPort = "COM1";

        public ObservableCollection<int> AvailableBaudRates { get; } = new ObservableCollection<int>
        {
            1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200
        };

        [ObservableProperty]
        private int _selectedBaudRate = 9600;

        public ObservableCollection<int> AvailableDataBits { get; } = new ObservableCollection<int> { 7, 8 };

        [ObservableProperty]
        private int _selectedDataBits = 8;

        public ObservableCollection<string> AvailableParities { get; } = new ObservableCollection<string>
        {
            "None", "Odd", "Even", "Mark", "Space"
        };

        [ObservableProperty]
        private string _selectedParity = "None";

        public ParametresViewModel(IConfigurationRegistry configRegistry, IAuditService auditService, ISessionContext sessionContext)
        {
            _configRegistry = configRegistry;
            _auditService = auditService;
            _sessionContext = sessionContext;
            RefreshComPorts();
        }

        private void RefreshComPorts()
        {
            AvailableComPorts.Clear();
            var ports = SerialPort.GetPortNames();
            foreach (var port in ports.Distinct().OrderBy(p => p))
            {
                AvailableComPorts.Add(port);
            }
        }

        public async Task InitializeAsync()
        {
            await _configRegistry.InitializeAsync();
            var company = _configRegistry.CurrentCompany;
            if (company != null)
            {
                CompanyName = company.Name;
                CompanySlogan = company.Slogan;
                CompanyAddress1 = company.Address1;
                CompanyAddress2 = company.Address2;
                CompanyPhone = company.Phone;
                CompanyEmail = company.Email;
                CompanyLogoPath = string.IsNullOrWhiteSpace(company.LogoPath) ? null : company.LogoPath;
            }

            var profile = _configRegistry.CurrentHardwareProfile;
            
            if (AvailableScaleDrivers.Contains(profile.DriverType)) SelectedScaleDriver = profile.DriverType;

            SelectedComPort = AvailableComPorts.Contains(profile.ComPort) ? profile.ComPort : (AvailableComPorts.FirstOrDefault() ?? "");

            if (AvailableBaudRates.Contains(profile.BaudRate))
                SelectedBaudRate = profile.BaudRate;

            if (AvailableDataBits.Contains(profile.DataBits))
                SelectedDataBits = profile.DataBits;

            if (AvailableParities.Contains(profile.Parity)) SelectedParity = profile.Parity;

            var theme = _configRegistry.CurrentTheme;
            if (theme == "Light" || theme == "Dark")
            {
                _selectedTheme = theme;
                OnPropertyChanged(nameof(SelectedTheme));
            }
        }

        private string _selectedTheme = "Light";
        public string SelectedTheme
        {
            get => _selectedTheme;
            set
            {
                if (SetProperty(ref _selectedTheme, value))
                {
                    OmniWeigh.Desktop.Services.ThemeManager.ApplyTheme(value);
                    _ = _configRegistry.UpdateThemeAsync(value);
                    _ = _auditService.LogActionAsync(ActionType.Update, "Paramètres", $"Changement du thème vers: {value}", _sessionContext.CurrentUser?.Id);
                }
            }
        }

        [RelayCommand]
        private void PickLogo()
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Fichiers image (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Tous les fichiers (*.*)|*.*",
                Title = "Sélectionner un logo pour l'entreprise"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                CompanyLogoPath = openFileDialog.FileName;
            }
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            try
            {
                var company = new Company
                {
                    Name = CompanyName,
                    Slogan = CompanySlogan,
                    Address1 = CompanyAddress1,
                    Address2 = CompanyAddress2,
                    Phone = CompanyPhone,
                    Email = CompanyEmail,
                    LogoPath = CompanyLogoPath ?? string.Empty
                };

                var hardwareProfile = new HardwareProfile
                {
                    DriverType = SelectedScaleDriver,
                    ComPort = SelectedComPort,
                    BaudRate = SelectedBaudRate,
                    DataBits = SelectedDataBits,
                    Parity = SelectedParity
                };

                await _configRegistry.UpdateCompanyAsync(company);
                await _configRegistry.UpdateHardwareProfileAsync(hardwareProfile);
                
                // Re-bind logo path in case it was modified
                var updatedCompany = _configRegistry.CurrentCompany;
                if (updatedCompany != null)
                {
                    CompanyLogoPath = string.IsNullOrWhiteSpace(updatedCompany.LogoPath) ? null : updatedCompany.LogoPath;
                }

                _ = _auditService.LogActionAsync(ActionType.Update, "Paramètres", "Mise à jour des paramètres de l'entreprise et du matériel.", _sessionContext.CurrentUser?.Id);

                var successDialog = new InformationDialog("Paramètres sauvegardés avec succès.", "Succès");
                successDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                var errorDialog = new InformationDialog($"Erreur lors de la sauvegarde : {ex.Message}", "Erreur");
                errorDialog.ShowDialog();
            }
        }
    }
}
