using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using OmniWeigh.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts;

namespace OmniWeigh.Desktop.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, CommunityToolkit.Mvvm.Messaging.IRecipient<OmniWeigh.Desktop.Messages.NavigateToPriseDePoidsMessage>
    {
        public MainWindow()
        {
            InitializeComponent();
            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        public void Receive(OmniWeigh.Desktop.Messages.NavigateToPriseDePoidsMessage message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var vm = this.DataContext as OmniWeigh.Desktop.ViewModels.MainViewModel;
                if (vm != null)
                {
                    var priseDePoidsItem = vm.NavigationItems.FirstOrDefault(n => n.Title.Contains("Prise de poids"));
                    if (priseDePoidsItem != null)
                    {
                        StartWeighingSessionWorkflow(vm, priseDePoidsItem);
                    }
                }
            });
        }

        private void StartWeighingSessionWorkflow(OmniWeigh.Desktop.ViewModels.MainViewModel vm, NavigationItem priseDePoidsItem)
        {
            var dialog = new Views.Dialogs.PreSessionWarningDialog();
            dialog.Owner = this;

            if (dialog.ShowDialog() == true && dialog.SessionStarted)
            {
                vm.CurrentView = new PriseDePoidsView();
                vm.SelectedMenuItem = priseDePoidsItem;
            }
            else
            {
                var accueilItem = vm.NavigationItems.FirstOrDefault(n => n.Title.Contains("Accueil"));
                if (accueilItem != null)
                {
                    vm.CurrentView = new AccueilView();
                    vm.SelectedMenuItem = accueilItem;
                }
            }
        }
    }

    // Petite classe temporaire pour afficher les fausses lignes dans la maquette
    public class MockRow
    {
        public string Id { get; set; } = string.Empty;
        public string DateTime { get; set; } = string.Empty;
        public string Client { get; set; } = string.Empty;
        public string Product { get; set; } = string.Empty;
        public string Gross { get; set; } = string.Empty;
        public string Tare { get; set; } = string.Empty;
        public string Net { get; set; } = string.Empty;
    }
}
