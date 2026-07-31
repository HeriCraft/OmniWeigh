using System;

namespace OmniWeigh.Core.Models
{
    public class User
    {
        public int Id { get; set; }
        
        public string Username { get; set; } = string.Empty;
        
        public string PasswordHash { get; set; } = string.Empty;
        
        public string Salt { get; set; } = string.Empty;

        public UserRole Role { get; set; } = UserRole.USER;
        
        public bool IsSuspended { get; set; } = false;
        
        public bool MustChangePassword { get; set; } = false;
        
        public string? Email { get; set; }
        
        public string? Phone { get; set; }
        
        public ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
