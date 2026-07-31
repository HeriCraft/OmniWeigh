using System;

namespace OmniWeigh.Core.Models
{
    public class AuditLog
    {
        public int Id { get; set; }
        
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        public int? UserId { get; set; }
        
        public string Username { get; set; } = string.Empty;
        
        public ActionType ActionType { get; set; } = ActionType.Other;
        
        public string Module { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        
        public string DeviceName { get; set; } = string.Empty;
    }
}
