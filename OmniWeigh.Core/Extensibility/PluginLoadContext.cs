using System;
using System.Reflection;
using System.Runtime.Loader;

namespace OmniWeigh.Core.Extensibility
{
    /// <summary>
    /// Custom AssemblyLoadContext designed to isolate plugins. 
    /// It ensures that dependencies bundled with the plugin do not collide with the host application's dependencies,
    /// while still allowing shared contracts (like OmniWeigh.Sdk) to be loaded from the host context.
    /// </summary>
    public class PluginLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;

        public PluginLoadContext(string pluginPath) : base(isCollectible: true)
        {
            _resolver = new AssemblyDependencyResolver(pluginPath);
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // Note: Shared contracts like OmniWeigh.Sdk are expected to fail this resolution
            // and fallback to the default host context. This ensures that the types match.
            string? assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
            if (assemblyPath != null)
            {
                return LoadFromAssemblyPath(assemblyPath);
            }

            return null;
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            string? libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            if (libraryPath != null)
            {
                return LoadUnmanagedDllFromPath(libraryPath);
            }

            return IntPtr.Zero;
        }
    }
}
