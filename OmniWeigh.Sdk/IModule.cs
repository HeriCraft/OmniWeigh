using Microsoft.Extensions.DependencyInjection;

namespace OmniWeigh.Sdk
{
    /// <summary>
    /// Represents the entry point for an OmniWeigh plugin module.
    /// External modules must implement this interface to be discovered and loaded by the Core engine.
    /// </summary>
    public interface IModule
    {
        /// <summary>
        /// A unique identifier for the module (e.g., "Granix.AdvancedReporting").
        /// </summary>
        string ModuleKey { get; }

        /// <summary>
        /// Display name of the module.
        /// </summary>
        string DisplayName { get; }

        /// <summary>
        /// Module version.
        /// </summary>
        string Version { get; }

        /// <summary>
        /// Description of what the module does.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Called when the module is being initialized during application startup.
        /// Register your internal services and UI viewmodels into the main service collection here.
        /// </summary>
        void Initialize(IServiceCollection services);

        /// <summary>
        /// Called when the module is explicitly enabled by the administrator.
        /// </summary>
        void OnEnable();

        /// <summary>
        /// Called when the module is explicitly disabled by the administrator.
        /// </summary>
        void OnDisable();
    }
}
