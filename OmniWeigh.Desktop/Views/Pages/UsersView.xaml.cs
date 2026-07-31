using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Desktop.ViewModels;

namespace OmniWeigh.Desktop.Views.Pages
{
    public partial class UsersView : UserControl
    {
        public UsersView()
        {
            InitializeComponent();
            
            // Resolve ViewModel via DI
            var vm = App.Current.Services.GetRequiredService<UsersViewModel>();
            this.DataContext = vm;
        }

        private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (this.DataContext is UsersViewModel vm)
            {
                vm.PasswordInput = PwdBox.Password;
            }
        }

        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
            PwdBox.Password = string.Empty;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Clear password box if saved successfully
            if (this.DataContext is UsersViewModel vm && string.IsNullOrEmpty(vm.ErrorMessage))
            {
                PwdBox.Password = string.Empty;
            }
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (this.DataContext is UsersViewModel vm && !string.IsNullOrEmpty(vm.PasswordInput))
            {
                Clipboard.SetText(vm.PasswordInput);
            }
        }
    }
}
