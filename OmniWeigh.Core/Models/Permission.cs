using System.Collections.Generic;

namespace OmniWeigh.Core.Models
{
    public class Permission
    {
        public int Id { get; set; }
        
        public string Code { get; set; } = string.Empty;
        
        public string Name { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;

        public ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
    }
}
