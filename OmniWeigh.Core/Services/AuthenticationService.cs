using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace OmniWeigh.Core.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ISessionContext _sessionContext;
        private readonly IAuditService _auditService;

        public AuthenticationService(IServiceScopeFactory scopeFactory, ISessionContext sessionContext, IAuditService auditService)
        {
            _scopeFactory = scopeFactory;
            _sessionContext = sessionContext;
            _auditService = auditService;
        }

        public async Task<(bool success, string message, User? user)> LoginAsync(string username, string password)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OmniDbContext>();

            var user = await db.Users
                .Include(u => u.UserPermissions)
                .ThenInclude(up => up.Permission)
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
            
            if (user == null)
            {
                await _auditService.LogActionAsync(ActionType.Login, "Authentication", $"User not found: {username}", null);
                return (false, "Utilisateur non trouvé.", null);
            }

            if (user.IsSuspended)
            {
                await _auditService.LogActionAsync(ActionType.Login, "Authentication", $"Suspended account: {username}", null);
                return (false, "Ce compte est désactivé/suspendu.", null);
            }

            if (PasswordHasher.VerifyPassword(password, user.PasswordHash, user.Salt))
            {
                _sessionContext.SetUser(user);
                await _auditService.LogActionAsync(ActionType.Login, "Authentication", $"User logged in: {username}", user.Id);
                return (true, "Connexion réussie.", user);
            }

            await _auditService.LogActionAsync(ActionType.Login, "Authentication", $"Invalid password for: {username}", null);
            return (false, "Mot de passe incorrect.", null);
        }

        public void Logout()
        {
            var user = _sessionContext.CurrentUser;
            if (user != null)
            {
                _ = _auditService.LogActionAsync(ActionType.Logout, "Authentication", $"User logged out: {user.Username}", user.Id);
            }
            _sessionContext.Clear();
        }

        public async Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OmniDbContext>();
            
            var user = await db.Users.FindAsync(userId);
            if (user == null) return false;

            if (!PasswordHasher.VerifyPassword(oldPassword, user.PasswordHash, user.Salt))
            {
                return false;
            }

            var hashResult = PasswordHasher.HashPassword(newPassword);
            user.PasswordHash = hashResult.Hash;
            user.Salt = hashResult.Salt;
            user.MustChangePassword = false;
            await db.SaveChangesAsync();

            await _auditService.LogActionAsync(ActionType.Update, "Authentication", $"User changed their password: {user.Username}", user.Id);
            return true;
        }

        public async Task<bool> ResetPasswordAsync(int userId, string newPassword)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OmniDbContext>();
            
            var user = await db.Users.FindAsync(userId);
            if (user == null) return false;

            var hashResult = PasswordHasher.HashPassword(newPassword);
            user.PasswordHash = hashResult.Hash;
            user.Salt = hashResult.Salt;
            user.MustChangePassword = true; // Force change on next login
            await db.SaveChangesAsync();

            await _auditService.LogActionAsync(ActionType.ResetPassword, "Authentication", $"Admin reset password for user: {user.Username}", _sessionContext.CurrentUser?.Id);
            return true;
        }
    }
}
