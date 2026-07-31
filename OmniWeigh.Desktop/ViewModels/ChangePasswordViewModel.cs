using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OmniWeigh.Core.Services;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class ChangePasswordViewModel : ObservableObject
    {
        private readonly IAuthenticationService _authService;
        private readonly int _userId;
        
        [ObservableProperty]
        private string _oldPassword = string.Empty;
        
        [ObservableProperty]
        private string _newPassword = string.Empty;

        [ObservableProperty]
        private string _confirmPassword = string.Empty;
        
        [ObservableProperty]
        private string _errorMessage = string.Empty;
        
        [ObservableProperty]
        private bool _isBusy;

        public Action? RequestClose { get; set; }
        public bool IsSuccess { get; private set; }

        public ChangePasswordViewModel(IAuthenticationService authService, int userId)
        {
            _authService = authService;
            _userId = userId;
        }

        [RelayCommand]
        public async Task ChangePasswordAsync()
        {
            if (string.IsNullOrWhiteSpace(OldPassword) || string.IsNullOrWhiteSpace(NewPassword) || string.IsNullOrWhiteSpace(ConfirmPassword))
            {
                ErrorMessage = "Veuillez remplir tous les champs.";
                return;
            }

            if (NewPassword != ConfirmPassword)
            {
                ErrorMessage = "Les mots de passe ne correspondent pas.";
                return;
            }

            if (NewPassword.Length < 6)
            {
                ErrorMessage = "Le nouveau mot de passe doit comporter au moins 6 caractères.";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            var success = await _authService.ChangePasswordAsync(_userId, OldPassword, NewPassword);
            
            IsBusy = false;

            if (success)
            {
                IsSuccess = true;
                RequestClose?.Invoke();
            }
            else
            {
                ErrorMessage = "L'ancien mot de passe est incorrect ou une erreur est survenue.";
            }
        }

        [RelayCommand]
        public void Cancel()
        {
            IsSuccess = false;
            RequestClose?.Invoke();
        }
    }
}
