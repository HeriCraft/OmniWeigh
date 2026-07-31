using System.Linq;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Services
{
    public interface ISessionContext
    {
        User? CurrentUser { get; }
        bool IsAuthenticated { get; }
        
        void SetUser(User user);
        void Clear();
        
        bool IsAdmin();
        bool IsSuperAdmin();
        bool HasPermission(string featureCode);
    }

    public class SessionContext : ISessionContext
    {
        public User? CurrentUser { get; private set; }
        
        public bool IsAuthenticated => CurrentUser != null;

        public void SetUser(User user)
        {
            CurrentUser = user;
        }

        public void Clear()
        {
            CurrentUser = null;
        }

        public bool IsAdmin()
        {
            return CurrentUser?.Role == UserRole.ADMIN || CurrentUser?.Role == UserRole.SUPER_ADMIN;
        }

        public bool IsSuperAdmin()
        {
            return CurrentUser?.Role == UserRole.SUPER_ADMIN;
        }

        public bool HasPermission(string featureCode)
        {
            if (CurrentUser == null) return false;
            
            // SUPER_ADMIN and ADMIN have access to everything (or SUPER_ADMIN strictly everything)
            if (IsAdmin()) return true;

            if (CurrentUser.UserPermissions == null || !CurrentUser.UserPermissions.Any())
                return false;

            return CurrentUser.UserPermissions.Any(up => up.Permission != null && up.Permission.Code == featureCode);
        }
    }
}
