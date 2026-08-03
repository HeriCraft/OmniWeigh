using System;
using OmniWeigh.Core.Models;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using OmniWeigh.Contracts.Hardware;
using System.Data;
using OmniWeigh.Core.Services;
using OmniWeigh.Core.Services.DTOs;

namespace OmniWeigh.Desktop.ViewModels
{
    public class WeighingViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly IBalanceDriver _balanceDriver;
        private readonly OmniWeigh.Core.Services.IClientService _clientService;
        private readonly OmniWeigh.Core.Services.IProductService _productService;
        private readonly OmniWeigh.Core.Services.IVehicleService _vehicleService;
        private readonly ILogger<WeighingViewModel> _logger;

        // States
        private double _currentWeight;
        private bool _isStable = true;
        private int _frameCount;
        private string _balanceModel = "Loading...";
        private string _comPort = "COM5";
        private string _operationMode = "Continu (TRN2)";
        private double _lastWeight = -1.0;

        // Document info
        private string _documentType = "Bon de livraison";
        private string _documentNumber = string.Empty;
        private DateTime _documentDate = DateTime.Today;
        private string _operatorName = "ANDRIAM.";
        private string _driverName = string.Empty;
        private string _reference = string.Empty;
        private string _vehiclePlate = string.Empty;
        private string _selectedMenu = "Accueil";

        // Real-time & Session info
        private string _currentTime = DateTime.Now.ToString("HH:mm:ss");
        private System.Windows.Threading.DispatcherTimer _timer;
        private Guid _currentSessionId = Guid.Empty;
        private bool _isSessionActive = false;
        private string _weighingReference = string.Empty;
        private string _selectedUnit = "PCS";
        private double _quantity = 1.0;
        private string _observation = string.Empty;

        public OmniWeigh.Core.Models.Company? CurrentCompany { get; private set; }

        public ObservableCollection<OmniWeigh.Core.Models.WeighingHistory> SessionEntries { get; } = new();

        private readonly OmniWeigh.Core.Services.IConfigurationRegistry _registry;
        private readonly IHardwareStateProvider _hardwareState;
        private readonly OmniWeigh.Core.Services.ISessionContext _sessionContext;

        public OmniWeigh.Core.Models.User? CurrentUser => _sessionContext.CurrentUser;
        private readonly OmniWeigh.Core.Services.IAuditService _auditService;

        // RBAC Visibility Properties
        public bool IsSuperAdmin => _sessionContext.IsSuperAdmin();
        public bool IsAdmin => _sessionContext.IsAdmin();
        
        public bool IsAccueilVisible => IsSuperAdmin ? false : true;
        public bool IsPriseDePoidsVisible => IsSuperAdmin ? false : true;
        public bool IsHistoriqueVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("History"));
        public bool IsClientsVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("Clients"));
        public bool IsVehiculesVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("Vehicles"));
        public bool IsProduitsVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("Products"));
        public bool IsRapportsVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("Reports"));
        public bool IsParametresVisible => IsSuperAdmin ? false : (IsAdmin || _sessionContext.HasPermission("Settings"));
        
        public bool IsUtilisateursVisible => IsSuperAdmin || IsAdmin;
        public bool IsJournalVisible => IsSuperAdmin || IsAdmin;

        public WeighingViewModel(
            IScaleDriverFactory driverFactory,
            OmniWeigh.Core.Services.IClientService clientService, 
            OmniWeigh.Core.Services.IProductService productService, 
            OmniWeigh.Core.Services.IVehicleService vehicleService, 
            OmniWeigh.Core.Services.IConfigurationRegistry registry,
            IHardwareStateProvider hardwareState,
            OmniWeigh.Core.Services.ISessionContext sessionContext,
            OmniWeigh.Core.Services.IAuditService auditService,
            ILogger<WeighingViewModel> logger)
        {
            _balanceDriver = driverFactory.CreateCurrentDriver();
            _clientService = clientService ?? throw new ArgumentNullException(nameof(clientService));
            _productService = productService ?? throw new ArgumentNullException(nameof(productService));
            _vehicleService = vehicleService ?? throw new ArgumentNullException(nameof(vehicleService));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _hardwareState = hardwareState ?? throw new ArgumentNullException(nameof(hardwareState));
            _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
            _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _operatorName = _sessionContext.CurrentUser?.Username ?? Environment.UserName;

            BalanceModel = $"{_balanceDriver.BrandName} {_balanceDriver.ModelName}";

            // Initialize Document Number
            GenerateDocumentNumber();

            // Commands
            RemiseAZeroCommand = new RelayCommand(_ =>
            {
                // In a real scenario, this would send a ZERO command to the serial port
                // e.g., _balanceDriver.SendCommand("Z");
            });

            EnregistrerCommand = new RelayCommand(_ => SaveCurrentWeighingAsync());
            TerminerSerieCommand = new RelayCommand(_ => PromptCompleteSeries());
            ImprimerCommand = new RelayCommand(_ => { /* Now obsolete but kept for compat */ });
            SelectMenuCommand = new RelayCommand(p => SelectedMenu = p?.ToString() ?? string.Empty);
            OpenNewClientCommand = new RelayCommand(_ => OpenNewClient());
            OpenNewProductCommand = new RelayCommand(_ => OpenNewProduct());
            OpenNewVehicleCommand = new RelayCommand(_ => OpenNewVehicle());
            ClearClientSearchCommand = new RelayCommand(_ => ClientSearchQuery = string.Empty);
            StartNewSessionCommand = new RelayCommand(_ => CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Send(new OmniWeigh.Desktop.Messages.NavigateToPriseDePoidsMessage()));
            ReconnectCommand = new CommunityToolkit.Mvvm.Input.AsyncRelayCommand(ReconnectScaleAsync);

            // Collections and views
            ClientsList = new ObservableCollection<ClientItem>();
            ClientsView = CollectionViewSource.GetDefaultView(ClientsList);
            ClientsView.Filter = ClientFilter;

            ProductsList = new ObservableCollection<ProductItem>();
            VehiclesList = new ObservableCollection<VehicleItem>();
            VehicleTypes = new ObservableCollection<string>(new[] { "Camion", "Crafter", "Sprinter" });

            // Vehicle types shared collection (allows adding new types at runtime)
            VehicleTypes = new ObservableCollection<string>(new[] { "Camion", "Crafter", "Sprinter" });

            // Setup Real-time clock
            _timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += (s, e) => CurrentTime = DateTime.Now.ToString("HH:mm:ss");
            _timer.Start();
        }

        public async Task InitializeAsync()
        {
            try
            {
                _balanceDriver.WeightReadingReceived += OnWeightReadingReceived;
                _balanceDriver.ConnectionError += OnConnectionError;
                
                await _registry.InitializeAsync();
                var hardwareProfile = _registry.CurrentHardwareProfile;

                ComPort = hardwareProfile.ComPort;
                
                _hardwareState.StateChanged += OnHardwareStateChanged;
                
                try 
                {
                    await _balanceDriver.ConnectedAsync(hardwareProfile);
                    UpdateHardwareStatus();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to connect to balance driver on {ComPort}. Continuing initialization.", ComPort);
                    UpdateHardwareStatus();
                }

                var clients = await _clientService.GetAllAsync().ConfigureAwait(false);
                var products = await _productService.GetAllAsync().ConfigureAwait(false);
                var vehicles = await _vehicleService.GetAllAsync().ConfigureAwait(false);

                // Initialize Company
                using (var db = new OmniWeigh.Core.Data.OmniDbContext())
                {
                    var company = db.Companies.FirstOrDefault();
                    if (company == null)
                    {
                        company = new OmniWeigh.Core.Models.Company
                        {
                            Name = "SIMEX-ci",
                            Slogan = "Pesage • Métrologie • Maintenance",
                            Address1 = "Lot 10",
                            Address2 = "Antananarivo - Madagascar",
                            Email = "simexci@gmail.com",
                            Phone = ""
                        };
                        db.Companies.Add(company);
                        db.SaveChanges();
                    }
                    CurrentCompany = company;
                }

                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    foreach (var c in clients)
                    {
                        ClientsList.Add(new ClientItem
                        {
                            Id = c.Id,
                            Reference = c.Reference,
                            Name = c.Name,
                            Phone = c.Phone,
                            Email = c.Email
                        });
                    }

                    foreach (var p in products)
                    {
                        ProductsList.Add(new ProductItem
                        {
                            Id = p.Id,
                            Reference = p.Reference,
                            Name = p.Name,
                            ImagePath = p.ImageFileName is not null ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OmniWeigh", "images", p.ImageFileName) : string.Empty,
                            Thumbnail = CreateLeanThumbnail(p.ImageFileName)
                        });
                    }

                    foreach (var v in vehicles)
                    {
                        VehiclesList.Add(new VehicleItem
                        {
                            Id = v.Id,
                            Registration = v.Registration,
                            Type = v.Type,
                            MaxLoad = v.MaxLoad ?? string.Empty,
                            ImagePath = v.ImageFileName is not null ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OmniWeigh", "images", v.ImageFileName) : string.Empty,
                            Thumbnail = CreateLeanThumbnail(v.ImageFileName)
                        });
                    }
                });

                _logger.LogInformation("WeighingViewModel initialized: {Clients} clients, {Products} products", ClientsList.Count, ProductsList.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Initialization failed");
            }
        }

        private bool ClientFilter(object obj)
        {
            if (obj is not ClientItem client) return false;
            if (string.IsNullOrWhiteSpace(ClientSearchQuery)) return true;
            var q = ClientSearchQuery.Trim();
            return (client.Name?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0
                || (client.Reference?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0
                || (client.Email?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0
                || (client.Phone?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;
        }

        // --- Bindable properties ---
        public double CurrentWeight { get => _currentWeight; private set { _currentWeight = value; OnPropertyChanged(); OnPropertyChanged(nameof(PoidsBrut)); OnPropertyChanged(nameof(PoidsNet)); } }
        public bool IsStable { get => _isStable; private set { _isStable = value; OnPropertyChanged(); OnPropertyChanged(nameof(StabilityStatus)); } }
        public string StabilityStatus => IsStable ? "Stable" : "En cours...";
        public double PoidsBrut => CurrentWeight;

        private bool _isTareEnabled;
        public bool IsTareEnabled 
        { 
            get => _isTareEnabled; 
            set 
            { 
                _isTareEnabled = value; 
                OnPropertyChanged(); 
                if (!value) Tare = 0.00; 
                OnPropertyChanged(nameof(PoidsNet)); 
            } 
        }

        private double _tare = 0.00;
        public double Tare 
        { 
            get => _tare; 
            set 
            { 
                _tare = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(PoidsNet)); 
            } 
        }
        
        public double PoidsNet => PoidsBrut - (IsTareEnabled ? Tare : 0.00);

        public string BalanceModel { get => _balanceModel; set { _balanceModel = value; OnPropertyChanged(); OnPropertyChanged(nameof(ScaleStatusMessage)); } }
        public string ComPort { get => _comPort; set { _comPort = value; OnPropertyChanged(); OnPropertyChanged(nameof(ScaleStatusMessage)); } }
        public string OperationMode { get => _operationMode; set { _operationMode = value; OnPropertyChanged(); } }
        public int FrameCount { get => _frameCount; private set { _frameCount = value; OnPropertyChanged(); } }

        public string ScaleStatusMessage { get; private set; } = "En attente de connexion...";
        public string ScaleStatusColor { get; private set; } = "#F1C40F"; // Amber

        public string CurrentTime { get => _currentTime; private set { _currentTime = value; OnPropertyChanged(); } }

        public string DocumentNumber { get => _documentNumber; set { _documentNumber = value; OnPropertyChanged(); } }
        public string OperatorName { get => _operatorName; set { _operatorName = value; OnPropertyChanged(); } }
        public string DriverName { get => _driverName; set { _driverName = value; OnPropertyChanged(); } }
        public string Reference { get => _reference; set { _reference = value; OnPropertyChanged(); } }
        
        public string DocumentType 
        { 
            get => _documentType; 
            set 
            { 
                if (_documentType != value)
                {
                    _documentType = value;
                    OnPropertyChanged(nameof(DocumentType));
                    GenerateDocumentNumber();
                }
            } 
        }

        public DateTime DocumentDate 
        { 
            get => _documentDate; 
            set 
            { 
                if (_documentDate != value)
                {
                    _documentDate = value;
                    OnPropertyChanged(nameof(DocumentDate));
                    GenerateDocumentNumber();
                }
            } 
        }

        public string WeighingReference { get => _weighingReference; set { _weighingReference = value; OnPropertyChanged(); } }
        public string SelectedUnit { get => _selectedUnit; set { _selectedUnit = value; OnPropertyChanged(); } }
        
        public double Quantity { get => _quantity; set { _quantity = value; OnPropertyChanged(); } }
        public string Observation { get => _observation; set { _observation = value; OnPropertyChanged(); } }
        
        public bool IsSessionActive { get => _isSessionActive; set { _isSessionActive = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasSessionEntries)); OnPropertyChanged(nameof(IsClientSelectionEnabled)); } }
        public bool HasSessionEntries => SessionEntries.Count > 0;
        public bool IsClientSelectionEnabled => !HasSessionEntries;

        public string VehiclePlate { get => _vehiclePlate; set { _vehiclePlate = value; OnPropertyChanged(); } }

        public ObservableCollection<string> VehicleTypes { get; }
        
        public ObservableCollection<string> DocumentTypes { get; } = new() { "Bon de livraison", "Bon de sortie", "Bon de réception", "Bon de retour", "Facture" };
        public ObservableCollection<string> Units { get; } = new() { "KG", "PCS" };

        public ObservableCollection<ClientItem> ClientsList { get; }
        public ObservableCollection<ProductItem> ProductsList { get; }
        public ObservableCollection<VehicleItem> VehiclesList { get; }

        public ICollectionView ClientsView { get; }

        public ICommand EnregistrerCommand { get; }
        public ICommand TerminerSerieCommand { get; }
        public ICommand ImprimerCommand { get; }
        public ICommand RemiseAZeroCommand { get; }
        public ICommand SelectMenuCommand { get; }
        public ICommand OpenNewClientCommand { get; }
        public ICommand OpenNewProductCommand { get; }
        public ICommand ClearClientSearchCommand { get; }
        public ICommand OpenNewVehicleCommand { get; }
        public ICommand StartNewSessionCommand { get; }
        public ICommand ReconnectCommand { get; }

        private string _clientSearchQuery = string.Empty;
        public string ClientSearchQuery { get => _clientSearchQuery; set { _clientSearchQuery = value; OnPropertyChanged(); ClientsView?.Refresh(); } }

        public string SelectedMenu { get => _selectedMenu; set { _selectedMenu = value; OnPropertyChanged(); } }

        // Selected items for persistence
        private ClientItem? _selectedClientItem;
        public ClientItem? SelectedClientItem { get => _selectedClientItem; set { _selectedClientItem = value; OnPropertyChanged(); } }
        
        private ProductItem? _selectedProductItem;
        public ProductItem? SelectedProductItem { get => _selectedProductItem; set { _selectedProductItem = value; OnPropertyChanged(); } }

        private VehicleItem? _selectedVehicleItem;
        public VehicleItem? SelectedVehicleItem { get => _selectedVehicleItem; set { _selectedVehicleItem = value; OnPropertyChanged(); VehiclePlate = value?.Registration ?? string.Empty; } }

        private System.Windows.Media.ImageSource? CreateLeanThumbnail(string? imageFileName)
        {
            if (string.IsNullOrWhiteSpace(imageFileName)) return null;
            var path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OmniWeigh", "images", imageFileName);
            if (!System.IO.File.Exists(path)) return null;

            try
            {
                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bmp.DecodePixelHeight = 30;
                bmp.UriSource = new Uri(path);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create lean thumbnail for {ImageFileName}", imageFileName);
                return null;
            }
        }

        private void GenerateDocumentNumber()
        {
            string prefix = DocumentType switch
            {
                "Bon de livraison" => "BL",
                "Bon de sortie" => "BS",
                "Bon de réception" => "BR",
                "Bon de retour" => "BT",
                "Facture" => "FA",
                _ => "DOC"
            };
            DocumentNumber = $"{prefix}-{DateTime.Now:yyyyMMddHHmm}";
        }

        private async void SaveCurrentWeighingAsync()
        {
            if (SelectedClientItem == null)
            {
                System.Windows.MessageBox.Show("Veuillez sélectionner un client avant d'enregistrer la pesée.", "Client manquant", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (SelectedProductItem == null)
            {
                System.Windows.MessageBox.Show("Veuillez sélectionner un produit avant d'enregistrer la pesée.", "Produit manquant", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (!_isSessionActive)
            {
                var dialog = new OmniWeigh.Desktop.Views.Dialogs.PreSessionDialog();
                dialog.Owner = System.Windows.Application.Current.MainWindow;
                if (dialog.ShowDialog() != true)
                {
                    return;
                }
                
                _currentSessionId = Guid.NewGuid();
                IsSessionActive = true;
            }

            WeighingReference = $"PP-{DateTime.Now:yyMMddHHmmss}";

            var entry = new OmniWeigh.Core.Models.WeighingHistory
            {
                SessionId = _currentSessionId,
                WeighingReference = this.WeighingReference,
                Unit = Enum.TryParse<OmniWeigh.Core.Models.UnitType>(this.SelectedUnit, out var u) ? u : OmniWeigh.Core.Models.UnitType.PCS,
                Quantity = (decimal)this.Quantity,
                Observation = this.Observation,
                GrossWeight = (decimal)this.PoidsBrut,
                TareWeight = (decimal)this.Tare,
                Timestamp = DateTime.Now,
                ProductId = SelectedProductItem?.Id ?? 1,
                Product = SelectedProductItem != null ? new OmniWeigh.Core.Models.Product { Id = SelectedProductItem.Id, Name = SelectedProductItem.Name } : null!
            };

            // Save to Database
            using (var db = new OmniWeigh.Core.Data.OmniDbContext())
            {
                var session = db.WeighingSessions.FirstOrDefault(s => s.Id == _currentSessionId);
                if (session == null)
                {
                    // Create document
                    var doc = new OmniWeigh.Core.Models.Document
                    {
                        DocumentNumber = this.DocumentNumber,
                        Type = Enum.TryParse<OmniWeigh.Core.Models.DocumentType>(this.DocumentType.Replace(" ", "").Replace("é", "e"), true, out var t) ? t : OmniWeigh.Core.Models.DocumentType.BonDeLivraison,
                        ClientId = SelectedClientItem.Id,
                        DriverName = this.DriverName,
                        CreatedAt = DateTime.Now,
                        CreatedBy = this.OperatorName
                    };
                    db.Documents.Add(doc);
                    db.SaveChanges();

                    session = new OmniWeigh.Core.Models.WeighingSession
                    {
                        Id = _currentSessionId,
                        DocumentId = doc.Id,
                        StartedAt = DateTime.Now,
                        IsClosed = false
                    };
                    db.WeighingSessions.Add(session);
                    db.SaveChanges();
                }

                var entryDb = new OmniWeigh.Core.Models.WeighingHistory
                {
                    SessionId = _currentSessionId,
                    WeighingReference = this.WeighingReference,
                    Unit = entry.Unit,
                    Quantity = (decimal)this.Quantity,
                    Observation = this.Observation,
                    GrossWeight = (decimal)this.PoidsBrut,
                    TareWeight = (decimal)this.Tare,
                    Timestamp = DateTime.Now,
                    ProductId = SelectedProductItem.Id
                };

                db.WeighingHistories.Add(entryDb);
                db.SaveChanges();

                // Create DTO for messaging
                var dto = new OmniWeigh.Core.Services.DTOs.HistoryRecordDto
                {
                    Id = entryDb.Id,
                    Timestamp = entryDb.Timestamp,
                    DeliveryNoteReference = this.DocumentNumber,
                    ClientName = SelectedClientItem?.Name ?? string.Empty,
                    ProductName = SelectedProductItem?.Name ?? string.Empty,
                    Quantity = entryDb.Quantity,
                    Unit = entryDb.Unit.ToString(),
                    NetWeight = entryDb.GrossWeight - entryDb.TareWeight
                };

                // Notify UI to update history
                CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Send(new OmniWeigh.Desktop.Messages.WeighingSavedMessage(dto));
                
                _ = _auditService.LogActionAsync(ActionType.Create, "Prise de Poids", $"Enregistrement de pesée ({entryDb.WeighingReference}) : {dto.NetWeight} {dto.Unit}", CurrentUser?.Id);
            }

            SessionEntries.Add(entry);
            OnPropertyChanged(nameof(HasSessionEntries));
            OnPropertyChanged(nameof(IsClientSelectionEnabled));
        }

        private void PromptCompleteSeries()
        {
            var dialog = new OmniWeigh.Desktop.Views.Dialogs.CompletionActionDialog();
            dialog.Owner = System.Windows.Application.Current.MainWindow;
            if (dialog.ShowDialog() == true)
            {
                using (var db = new OmniWeigh.Core.Data.OmniDbContext())
                {
                    this.CurrentCompany = db.Companies.FirstOrDefault() ?? this.CurrentCompany;
                }

                var doc = OmniWeigh.Desktop.Services.DocumentGenerator.GenerateDocument(
                    this.DocumentType,
                    this.DocumentNumber,
                    this.OperatorName,
                    this.DriverName,
                    DateTime.Now,
                    this.SelectedClientItem,
                    this.SelectedVehicleItem,
                    this.SessionEntries,
                    this.CurrentCompany,
                    dialog.IsThermalFormat);

                if (dialog.SelectedAction == OmniWeigh.Desktop.Views.Dialogs.CompletionActionDialog.ActionChoice.Print ||
                    dialog.SelectedAction == OmniWeigh.Desktop.Views.Dialogs.CompletionActionDialog.ActionChoice.SavePdf)
                {
                    var preview = new OmniWeigh.Desktop.Views.Dialogs.PrintPreviewWindow(doc, this.DocumentType);
                    preview.Owner = System.Windows.Application.Current.MainWindow;
                    preview.ShowDialog();
                }

                // Reset session
                SessionEntries.Clear();
                IsSessionActive = false;
                _currentSessionId = Guid.Empty;
                GenerateDocumentNumber();
                WeighingReference = string.Empty;
                OnPropertyChanged(nameof(HasSessionEntries));
                OnPropertyChanged(nameof(IsClientSelectionEnabled));
            }
        }
        private void OnWeightReadingReceived(object? sender, WeightReading e)
        {
            if (e == null) return;
            try
            {
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher != null)
                {
                    dispatcher.BeginInvoke(new Action(() => 
                    {
                        CurrentWeight = e.Value;
                        IsStable = e.IsStable;
                        if (_hardwareState.CurrentState.ScaleStatus == DeviceStatus.Online && ScaleStatusColor != "#2ECC71")
                        {
                            ScaleStatusMessage = "En Ligne - Réception des données";
                            ScaleStatusColor = "#2ECC71";
                            OnPropertyChanged(nameof(ScaleStatusMessage));
                            OnPropertyChanged(nameof(ScaleStatusColor));
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling weight reading");
            }
        }

        private void OnConnectionError(object? sender, string errorMessage)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            dispatcher?.BeginInvoke(new Action(() => 
            {
                ScaleStatusMessage = $"Erreur: {errorMessage}";
                ScaleStatusColor = "#E74C3C";
                OnPropertyChanged(nameof(ScaleStatusMessage));
                OnPropertyChanged(nameof(ScaleStatusColor));
            }));
        }

        private void OnHardwareStateChanged(object? sender, HardwareStateChangedEventArgs e)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            dispatcher?.BeginInvoke(new Action(() =>
            {
                UpdateHardwareStatus();
            }));
        }

        private void UpdateHardwareStatus()
        {
            if (_hardwareState.CurrentState.ScaleStatus == DeviceStatus.Online)
            {
                ScaleStatusMessage = $"Balance {BalanceModel} sur {ComPort} connectée";
                ScaleStatusColor = "#2ECC71";
            }
            else
            {
                ScaleStatusMessage = "Erreur de connexion (Câble débranché ?)";
                ScaleStatusColor = "#E74C3C";
            }
            OnPropertyChanged(nameof(ScaleStatusMessage));
            OnPropertyChanged(nameof(ScaleStatusColor));
        }

        private async Task ReconnectScaleAsync()
        {
            ScaleStatusMessage = "Reconnexion en cours...";
            ScaleStatusColor = "#F1C40F";
            OnPropertyChanged(nameof(ScaleStatusMessage));
            OnPropertyChanged(nameof(ScaleStatusColor));

            try
            {
                await _balanceDriver.DisconnectAsync();
                
                var hardwareProfile = _registry.CurrentHardwareProfile;

                await _balanceDriver.ConnectedAsync(hardwareProfile);
                ScaleStatusMessage = "Connecté !";
                ScaleStatusColor = "#2ECC71";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reconnection failed");
                ScaleStatusMessage = "Échec de reconnexion. Vérifiez le câble.";
                ScaleStatusColor = "#E74C3C";
            }
            finally
            {
                OnPropertyChanged(nameof(ScaleStatusMessage));
                OnPropertyChanged(nameof(ScaleStatusColor));
            }
        }

        private void OpenNewClient()
        {
            var vm = new NewClientViewModel();
            var win = new OmniWeigh.Desktop.Views.NewClientWindow
            {
                DataContext = vm,
                Owner = System.Windows.Application.Current.MainWindow
            };

            var result = win.ShowDialog();
            if (result == true && vm.IsSaved)
            {
                try
                {
                    var contact = new
                    {
                        phone = vm.Phone,
                        email = vm.Email,
                        address1 = vm.Address1,
                        address2 = vm.Address2,
                        city = vm.City,
                        postalCode = vm.PostalCode,
                        country = vm.Country
                    };

                    var dto = new ClientDto
                    {
                        Name = vm.Name,
                        ContactInfo = System.Text.Json.JsonSerializer.Serialize(contact),
                        Phone = vm.Phone,
                        Email = vm.Email
                    };

                    var saved = Task.Run(() => _clientService.AddAsync(dto)).GetAwaiter().GetResult();

                    var added = new ClientItem
                    {
                        Id = saved.Id,
                        Reference = !string.IsNullOrWhiteSpace(saved.Reference) ? saved.Reference : $"C-{saved.Id:D5}",
                        Name = saved.Name,
                        Phone = saved.Phone,
                        Email = saved.Email
                    };

                    ClientsList.Add(added);
                    _ = _auditService.LogActionAsync(ActionType.Create, "Clients", $"Nouveau client ajouté : {saved.Name}", CurrentUser?.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save client via service");
                }
            }
        }

        private void OpenNewProduct()
        {
            var vm = new NewProductViewModel();
            var win = new OmniWeigh.Desktop.Views.NewProductWindow
            {
                DataContext = vm,
                Owner = System.Windows.Application.Current.MainWindow
            };

            var result = win.ShowDialog();
            if (result == true && vm.IsSaved)
            {
                try
                {
                    var dto = new OmniWeigh.Core.Services.DTOs.ProductDto
                    {
                        Name = vm.Name
                    };

                    var saved = Task.Run(() => _productService.AddAsync(dto, vm.ImageSourcePath)).GetAwaiter().GetResult();

                    var added = new ProductItem
                    {
                        Id = saved.Id,
                        Reference = saved.Reference,
                        Name = saved.Name,
                        ImagePath = saved.ImageFileName is not null ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OmniWeigh", "images", saved.ImageFileName) : string.Empty,
                        Thumbnail = CreateLeanThumbnail(saved.ImageFileName)
                    };

                    ProductsList.Add(added);
                    _ = _auditService.LogActionAsync(ActionType.Create, "Produits", $"Nouveau produit ajouté : {saved.Name}", CurrentUser?.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save product via service");
                }
            }
        }

        // Open dialog to create a new vehicle, persist and add to list
        public void OpenNewVehicle()
        {
            var vm = new NewVehicleViewModel();
            // seed dialog with existing types so user can add new type
            foreach (var t in VehicleTypes)
                vm.VehicleTypes.Add(t);

            var win = new OmniWeigh.Desktop.Views.NewVehicleWindow
            {
                DataContext = vm,
                Owner = System.Windows.Application.Current.MainWindow
            };

            var result = win.ShowDialog();
            if (result == true && vm.IsSaved)
            {
                try
                {
                    // If new type provided and not existing, add to shared collection
                    if (!string.IsNullOrWhiteSpace(vm.SelectedType) && !VehicleTypes.Contains(vm.SelectedType))
                    {
                        VehicleTypes.Add(vm.SelectedType);
                    }

                    var dto = new OmniWeigh.Core.Services.DTOs.VehicleDto
                    {
                        Registration = vm.Registration,
                        Type = vm.SelectedType,
                        MaxLoad = string.IsNullOrWhiteSpace(vm.MaxLoad) ? null : vm.MaxLoad
                    };

                    var saved = Task.Run(() => _vehicleService.AddAsync(dto, vm.ImageSourcePath)).GetAwaiter().GetResult();

                    VehiclesList.Add(new VehicleItem
                    {
                        Id = saved.Id,
                        Registration = saved.Registration,
                        Type = saved.Type,
                        MaxLoad = saved.MaxLoad ?? string.Empty,
                        ImagePath = saved.ImageFileName is not null ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OmniWeigh", "images", saved.ImageFileName) : string.Empty,
                        Thumbnail = CreateLeanThumbnail(saved.ImageFileName)
                    });
                    
                    _ = _auditService.LogActionAsync(ActionType.Create, "Véhicules", $"Nouveau véhicule ajouté : {saved.Registration}", CurrentUser?.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save vehicle via service");
                }
            }
        }

        // Vehicle table creation and persistence handled by OmniWeigh.Core services

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public void Dispose()
        {
            try
            {
                _balanceDriver.WeightReadingReceived -= OnWeightReadingReceived;
                _balanceDriver.ConnectionError -= OnConnectionError;
                _hardwareState.StateChanged -= OnHardwareStateChanged;
            }
            catch { }
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) => _execute = execute;
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
        public event EventHandler? CanExecuteChanged;
    }

    public class ClientItem
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class ProductItem
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public System.Windows.Media.ImageSource? Thumbnail { get; set; }
        
        public string DisplayText => string.IsNullOrWhiteSpace(Reference) ? Name : $"[{Reference}] {Name}";
    }
    public class VehicleItem
    {
        public int Id { get; set; }
        public string Registration { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public string MaxLoad { get; set; } = string.Empty;
        public System.Windows.Media.ImageSource? Thumbnail { get; set; }
    }
}

