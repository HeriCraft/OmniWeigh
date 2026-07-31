using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OmniWeigh.Core.Services;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly IAuthenticationService _authService;
        
        [ObservableProperty]
        private string _username = string.Empty;
        
        [ObservableProperty]
        private string _password = string.Empty;
        
        [ObservableProperty]
        private string _errorMessage = string.Empty;
        
        [ObservableProperty]
        private bool _isBusy;

        public Action? RequestClose { get; set; }
        public bool IsAuthenticated { get; private set; }

        public LoginViewModel(IAuthenticationService authService)
        {
            _authService = authService;
        }

        [RelayCommand]
        public async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Veuillez entrer un nom d'utilisateur et un mot de passe.";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            var result = await _authService.LoginAsync(Username, Password);
            
            IsBusy = false;

            if (result.success)
            {
                IsAuthenticated = true;
                RequestClose?.Invoke();
            }
            else
            {
                ErrorMessage = result.message;
            }
        }

        [RelayCommand]
        public void Cancel()
        {
            IsAuthenticated = false;
            RequestClose?.Invoke();
        }
    }
}
