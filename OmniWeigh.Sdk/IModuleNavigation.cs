namespace OmniWeigh.Sdk
{
    /// <summary>
    /// Implemented by modules that need to expose UI components in the main navigation menu.
    /// </summary>
    public interface IModuleNavigation
    {
        /// <summary>
        /// The name of the module to appear in the sidebar/menu (e.g., "Reporting").
        /// </summary>
        string MenuTitle { get; }

        /// <summary>
        /// Segoe MDL2 Assets icon code (e.g., "\uE9F9") to use in the menu.
        /// </summary>
        string MenuIcon { get; }

        /// <summary>
        /// Order in which the menu item should appear. Lower numbers appear first.
        /// </summary>
        int MenuOrder { get; }

        /// <summary>
        /// The Type of the WPF UserControl/Page that should be displayed when this menu item is clicked.
        /// </summary>
        System.Type ViewType { get; }

        /// <summary>
        /// Optional: The Type of the ViewModel that acts as the DataContext for the ViewType.
        /// The Core will resolve this ViewModel from the DI container.
        /// </summary>
        System.Type? ViewModelType { get; }

        /// <summary>
        /// Optional: Required permission code to access this module's UI (e.g., "reporting.view").
        /// </summary>
        string? RequiredPermissionCode { get; }
    }
}
