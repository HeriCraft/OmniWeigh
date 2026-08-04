using System;

namespace OmniWeigh.Contracts
{
    public class NavigationItem
    {
        public string Title { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public int Order { get; set; }
        
        /// <summary>
        /// The Type of the View (e.g., a WPF UserControl or Page) to display when this item is clicked.
        /// </summary>
        public Type TargetViewType { get; set; } = null!;
        
        /// <summary>
        /// The minimum role required to view this item (e.g., "USER", "ADMIN", "SUPER_ADMIN").
        /// </summary>
        public string RequiredRole { get; set; } = "USER";
        
        /// <summary>
        /// An optional feature code if RBAC feature-level permissions are needed.
        /// </summary>
        public string? RequiredFeatureCode { get; set; }
    }
}
