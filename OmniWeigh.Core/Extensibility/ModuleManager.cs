using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Extensibility
{
    public class PluginLoadContext : AssemblyLoadContext
    {
        private AssemblyDependencyResolver _resolver;

        public PluginLoadContext(string pluginPath) : base(isCollectible: true)
        {
            _resolver = new AssemblyDependencyResolver(pluginPath);
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            // By-pass resolver for shared contracts to ensure we use the host's loaded types
            if (assemblyName.Name == "OmniWeigh.Contracts" ||
                assemblyName.Name == "Microsoft.Extensions.DependencyInjection.Abstractions" ||
                assemblyName.Name == "Microsoft.Extensions.DependencyInjection")
            {
                return null; // Fallback to Default context
            }

            string assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
            if (assemblyPath != null)
            {
                return LoadFromAssemblyPath(assemblyPath);
            }

            return null;
        }
    }

    public class ModuleManager
    {
        private readonly List<IModule> _activeModules = new List<IModule>();
        private readonly string _modulesPath;

        public IReadOnlyList<IModule> ActiveModules => _activeModules;

        public ModuleManager()
        {
            _modulesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Modules");
            if (!Directory.Exists(_modulesPath))
            {
                Directory.CreateDirectory(_modulesPath);
            }
        }

        public void DiscoverAndRegisterModules(IServiceCollection services)
        {
            var dllFiles = Directory.GetFiles(_modulesPath, "*.dll");
            
            // Check enabled modules in DB
            List<string> disabledModuleIds = new List<string>();
            try
            {
                using var dbContext = new OmniDbContext();
                dbContext.Database.EnsureCreated();
                
                // Dynamically create ModuleStates table if it was missed by EnsureCreated due to existing DB
                Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRaw(
                    dbContext.Database, 
                    "CREATE TABLE IF NOT EXISTS ModuleStates (ModuleId TEXT PRIMARY KEY, IsEnabled INTEGER NOT NULL);"
                );

                disabledModuleIds = dbContext.ModuleStates
                    .Where(m => !m.IsEnabled)
                    .Select(m => m.ModuleId)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to fetch module states: {ex.Message}");
            }

            foreach (var file in dllFiles)
            {
                try
                {
                    // Isolated context for each plugin with proper dependency resolution
                    var loadContext = new PluginLoadContext(file);
                    var assembly = loadContext.LoadFromAssemblyPath(file);

                    Type[] types;
                    try
                    {
                        types = assembly.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types.Where(t => t != null).ToArray();
                    }

                    var moduleTypes = types
                        .Where(t => typeof(IModule).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                    foreach (var type in moduleTypes)
                    {
                        if (Activator.CreateInstance(type) is IModule moduleInstance)
                        {
                            if (!disabledModuleIds.Contains(moduleInstance.ModuleId))
                            {
                                moduleInstance.RegisterServices(services);
                                _activeModules.Add(moduleInstance);
                                System.Diagnostics.Debug.WriteLine($"Loaded and registered module: {moduleInstance.Name}");
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"Module {moduleInstance.Name} is disabled in database.");
                                System.IO.File.AppendAllText("module_debug.txt", $"Module {moduleInstance.Name} is disabled in database.\n");
                            }
                            
                            // Ensure it exists in the database
                            EnsureModuleStateExists(moduleInstance.ModuleId);
                        }
                        else 
                        {
                            System.IO.File.AppendAllText("module_debug.txt", $"Failed to create instance for {type.FullName}. IsAssignableFrom IModule: {typeof(IModule).IsAssignableFrom(type)}\n");
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load module from {file}: {ex.Message}");
                    System.IO.File.AppendAllText("module_debug.txt", $"Failed to load module from {file}: {ex.ToString()}\n");
                }
            }
        }

        private void EnsureModuleStateExists(string moduleId)
        {
            try
            {
                using var dbContext = new OmniDbContext();
                if (!dbContext.ModuleStates.Any(m => m.ModuleId == moduleId))
                {
                    dbContext.ModuleStates.Add(new ModuleState
                    {
                        ModuleId = moduleId,
                        IsEnabled = true
                    });
                    dbContext.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to register module state: {ex.Message}");
            }
        }
    }
}
