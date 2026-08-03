using System;

namespace OmniWeigh.Core.Models
{
    public class ModuleState
    {
        [System.ComponentModel.DataAnnotations.Key]
        public string ModuleId { get; set; } = string.Empty;
        
        public bool IsEnabled { get; set; } = true;
    }
}
