using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using OmniWeigh.Core.Services;

namespace OmniWeigh.Desktop.ViewModels
{
    public partial class UsersViewModel : ObservableObject
    {
        private readonly OmniDbContext _dbContext;
        private readonly IAuthenticationService _authService;
        private readonly IAuditService _auditService;
        private readonly ISessionContext _sessionContext;

        public ObservableCollection<User> Users { get; } = new ObservableCollection<User>();

        [ObservableProperty]
        private User? _selectedUser;

        [ObservableProperty]
        private string _usernameInput = string.Empty;

        [ObservableProperty]
        private string _emailInput = string.Empty;

        [ObservableProperty]
        private string _phoneInput = string.Empty;

        [ObservableProperty]
        private UserRole _roleInput = UserRole.USER;
        
        [ObservableProperty]
        private string _passwordInput = string.Empty;

        // Permissions flags
        [ObservableProperty]
        private bool _permClients;
        [ObservableProperty]
        private bool _permVehicles;
        [ObservableProperty]
        private bool _permProducts;
        [ObservableProperty]
        private bool _permHistory;
        [ObservableProperty]
        private bool _permReports;
        [ObservableProperty]
        private bool _permSettings;
        
        [ObservableProperty]
        private bool _isEditing;

        [ObservableProperty]
        private bool _isCreatingNewUser = true;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        partial void OnIsEditingChanged(bool value)
        {
            IsCreatingNewUser = !value;
        }

        public ICommand LoadUsersCommand { get; }
        public ICommand SaveUserCommand { get; }
        public ICommand DeleteUserCommand { get; }
        public ICommand AddNewUserCommand { get; }

        public UsersViewModel(OmniDbContext dbContext, IAuthenticationService authService, IAuditService auditService, ISessionContext sessionContext)
        {
            _dbContext = dbContext;
            _authService = authService;
            _auditService = auditService;
            _sessionContext = sessionContext;

            LoadUsersCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(LoadUsers);
            SaveUserCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(SaveUser);
            DeleteUserCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(DeleteUser, () => SelectedUser != null && SelectedUser.Username != "SIMEX");
            AddNewUserCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(PrepareNewUser);

            LoadUsers();
        }

        partial void OnSelectedUserChanged(User? value)
        {
            (DeleteUserCommand as CommunityToolkit.Mvvm.Input.IRelayCommand)?.NotifyCanExecuteChanged();
            if (value != null)
            {
                IsEditing = true;
                UsernameInput = value.Username;
                EmailInput = value.Email ?? string.Empty;
                PhoneInput = value.Phone ?? string.Empty;
                RoleInput = value.Role;
                PasswordInput = string.Empty; // Never load the hash
                
                // Parse permissions
                PermClients = false; PermVehicles = false; PermProducts = false;
                PermHistory = false; PermReports = false; PermSettings = false;
                
                if (value.UserPermissions != null)
                {
                    PermClients = value.UserPermissions.Any(up => up.Permission?.Code == "Clients");
                    PermVehicles = value.UserPermissions.Any(up => up.Permission?.Code == "Vehicles");
                    PermProducts = value.UserPermissions.Any(up => up.Permission?.Code == "Products");
                    PermHistory = value.UserPermissions.Any(up => up.Permission?.Code == "History");
                    PermReports = value.UserPermissions.Any(up => up.Permission?.Code == "Reports");
                    PermSettings = value.UserPermissions.Any(up => up.Permission?.Code == "Settings");
                }
            }
        }

        private void LoadUsers()
        {
            Users.Clear();
            var allUsers = _dbContext.Users
                .Include(u => u.UserPermissions)
                .ThenInclude(up => up.Permission)
                .ToList();
            foreach (var user in allUsers)
            {
                Users.Add(user);
            }
        }

        private void PrepareNewUser()
        {
            SelectedUser = null;
            IsEditing = false;
            UsernameInput = string.Empty;
            EmailInput = string.Empty;
            PhoneInput = string.Empty;
            PasswordInput = GenerateRandomPassword();
            RoleInput = UserRole.USER;
            ErrorMessage = string.Empty;
            
            PermClients = false;
            PermVehicles = false;
            PermProducts = false;
            PermHistory = false;
            PermReports = false;
            PermSettings = false;
        }

        private string GenerateRandomPassword()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789#@$*!";
            var random = new System.Random();
            return new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        private void SaveUser()
        {
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(UsernameInput))
            {
                ErrorMessage = "Le nom d'utilisateur est requis.";
                return;
            }

            if (!IsEditing && string.IsNullOrWhiteSpace(PasswordInput))
            {
                ErrorMessage = "Un mot de passe est requis pour un nouvel utilisateur.";
                return;
            }

            if (IsEditing && SelectedUser != null)
            {
                // Prevent editing SIMEX role
                if (SelectedUser.Username == "SIMEX" && RoleInput != UserRole.SUPER_ADMIN)
                {
                    ErrorMessage = "Le rôle du compte SIMEX ne peut pas être modifié.";
                    return;
                }

                SelectedUser.Role = RoleInput;
                SelectedUser.Email = EmailInput;
                SelectedUser.Phone = PhoneInput;
                
                // Permissions mapping done after saving the user below.

                if (!string.IsNullOrWhiteSpace(PasswordInput))
                {
                    var hashResult = PasswordHasher.HashPassword(PasswordInput);
                    SelectedUser.PasswordHash = hashResult.Hash;
                    SelectedUser.Salt = hashResult.Salt;
                    SelectedUser.MustChangePassword = true;
                }
                
                _dbContext.Users.Update(SelectedUser);
            }
            else
            {
                if (_dbContext.Users.Any(u => u.Username.ToLower() == UsernameInput.ToLower()))
                {
                    ErrorMessage = "Cet utilisateur existe déjà.";
                    return;
                }

                var hashResult = PasswordHasher.HashPassword(PasswordInput);
                var newUser = new User
                {
                    Username = UsernameInput,
                    Email = EmailInput,
                    Phone = PhoneInput,
                    Role = RoleInput,
                    PasswordHash = hashResult.Hash,
                    Salt = hashResult.Salt,
                    MustChangePassword = true
                };

                _dbContext.Users.Add(newUser);
                // Assign to SelectedUser so we can use its ID after SaveChanges
                SelectedUser = newUser;
            }

            _dbContext.SaveChanges();
            
            // Map permissions
            UpdatePermissions(SelectedUser.Id);
            
            // Audit Log
            if (IsEditing)
                _ = _auditService.LogActionAsync(ActionType.Update, "Utilisateurs", $"Utilisateur modifié : {UsernameInput}", _sessionContext.CurrentUser?.Id);
            else
                _ = _auditService.LogActionAsync(ActionType.Create, "Utilisateurs", $"Nouvel utilisateur créé : {UsernameInput}", _sessionContext.CurrentUser?.Id);

            LoadUsers();
            PrepareNewUser();
        }

        private void DeleteUser()
        {
            if (SelectedUser == null) return;
            if (SelectedUser.Username == "SIMEX")
            {
                ErrorMessage = "Le compte SIMEX ne peut pas être supprimé.";
                return;
            }

            var username = SelectedUser.Username;
            _dbContext.Users.Remove(SelectedUser);
            _dbContext.SaveChanges();
            
            _ = _auditService.LogActionAsync(ActionType.Delete, "Utilisateurs", $"Utilisateur supprimé : {username}", _sessionContext.CurrentUser?.Id);

            LoadUsers();
            PrepareNewUser();
        }

        private Permission GetOrCreatePermission(string code, string name)
        {
            var perm = _dbContext.Permissions.FirstOrDefault(p => p.Code == code);
            if (perm == null)
            {
                perm = new Permission { Code = code, Name = name, Description = name };
                _dbContext.Permissions.Add(perm);
                _dbContext.SaveChanges();
            }
            return perm;
        }

        private void UpdatePermissions(int userId)
        {
            var existing = _dbContext.UserPermissions.Where(up => up.UserId == userId).ToList();
            _dbContext.UserPermissions.RemoveRange(existing);
            _dbContext.SaveChanges();

            if (PermClients) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("Clients", "Clients").Id });
            if (PermVehicles) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("Vehicles", "Véhicules").Id });
            if (PermProducts) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("Products", "Produits").Id });
            if (PermHistory) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("History", "Historique").Id });
            if (PermReports) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("Reports", "Rapports").Id });
            if (PermSettings) _dbContext.UserPermissions.Add(new UserPermission { UserId = userId, PermissionId = GetOrCreatePermission("Settings", "Paramètres").Id });
            
            _dbContext.SaveChanges();
        }
    }
}
