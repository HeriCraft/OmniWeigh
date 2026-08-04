using System;

namespace OmniWeigh.Core.Models
{
    public class InstalledModule
    {
        public int Id { get; set; }
        public string ModuleKey { get; set; } = string.Empty;
        public string AssemblyName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string AssemblyPath { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public string InstalledBy { get; set; } = string.Empty;
        public DateTime InstalledAt { get; set; } = DateTime.UtcNow;
    }
}
