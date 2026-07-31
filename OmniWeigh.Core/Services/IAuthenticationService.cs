using System.Threading.Tasks;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Services
{
    public interface IAuthenticationService
    {
        Task<(bool success, string message, User? user)> LoginAsync(string username, string password);
        void Logout();
        Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword);
        Task<bool> ResetPasswordAsync(int userId, string newPassword);
    }
}
