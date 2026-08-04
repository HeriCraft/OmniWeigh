using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmniWeigh.Core.Data;
using OmniWeigh.Core.Models;
using OmniWeigh.Sdk;

namespace OmniWeigh.Core.Extensibility
{
    public class ModuleBootstrapper
    {
        private static readonly Dictionary<string, PluginLoadContext> _loadContexts = new();
        private static readonly List<IModule> _loadedModules = new();
        private static readonly List<string> _failedModules = new();

        /// <summary>
        /// Scans the Modules directory, loads isolated contexts, and registers their services.
        /// Call this during ConfigureServices.
        /// </summary>
        public static void DiscoverAndRegisterModules(IServiceCollection services, string modulesDirectory, ILogger? startupLogger = null)
        {
            if (!Directory.Exists(modulesDirectory))
            {
                Directory.CreateDirectory(modulesDirectory);
                return;
            }

            var pluginDlls = Directory.GetFiles(modulesDirectory, "*.dll", SearchOption.AllDirectories);
            
            foreach (var dllPath in pluginDlls)
            {
                try
                {
                    // Avoid loading OmniWeigh.Sdk.dll or other core libraries if they are accidentally copied
                    var fileName = Path.GetFileName(dllPath);
                    if (fileName.Equals("OmniWeigh.Sdk.dll", StringComparison.OrdinalIgnoreCase) ||
                        fileName.Equals("OmniWeigh.Core.dll", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var loadContext = new PluginLoadContext(dllPath);
                    var assembly = loadContext.LoadFromAssemblyPath(dllPath);

                    var moduleTypes = assembly.GetTypes()
                        .Where(t => typeof(IModule).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                        .ToList();

                    foreach (var moduleType in moduleTypes)
                    {
                        if (Activator.CreateInstance(moduleType) is IModule moduleInstance)
                        {
                            bool isEnabled = true;
                            try
                            {
                                using var tempDb = new OmniDbContext();
                                var existing = tempDb.InstalledModules.FirstOrDefault(m => m.ModuleKey == moduleInstance.ModuleKey);
                                if (existing != null)
                                {
                                    isEnabled = existing.IsEnabled;
                                }
                            }
                            catch
                            {
                                // DB or table might not exist yet during first launch. Default to enabled.
                            }

                            if (!isEnabled)
                            {
                                startupLogger?.LogInformation($"Plugin module skipped (disabled in database): {moduleInstance.ModuleKey}");
                                continue;
                            }

                            startupLogger?.LogInformation($"Discovered plugin module: {moduleInstance.ModuleKey} v{moduleInstance.Version}");
                            
                            // Let the module register its own dependencies
                            moduleInstance.Initialize(services);
                            
                            _loadedModules.Add(moduleInstance);
                            _loadContexts[moduleInstance.ModuleKey] = loadContext;
                        }
                    }
                }
                catch (Exception ex)
                {
                    startupLogger?.LogError(ex, $"Failed to load plugin assembly: {dllPath}");
                    _failedModules.Add($"{Path.GetFileName(dllPath)}: {ex.Message}");
                }
            }
            
            // Register the bootstrapper itself so we can query loaded modules later
            services.AddSingleton(new LoadedModulesProvider(_loadedModules));
        }

        /// <summary>
        /// Syncs discovered modules to the InstalledModules database table and writes Audit Logs.
        /// Call this after the ServiceProvider is built.
        /// </summary>
        public static void SyncWithDatabase(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<OmniDbContext>();
            var logger = scope.ServiceProvider.GetService<ILogger<ModuleBootstrapper>>();

            foreach (var module in _loadedModules)
            {
                var existing = dbContext.InstalledModules.FirstOrDefault(m => m.ModuleKey == module.ModuleKey);
                if (existing == null)
                {
                    existing = new InstalledModule
                    {
                        ModuleKey = module.ModuleKey,
                        AssemblyName = module.DisplayName,
                        Version = module.Version,
                        AssemblyPath = "Dynamic", // Or extract from context if needed
                        IsEnabled = true,
                        InstalledBy = "System",
                        InstalledAt = DateTime.UtcNow
                    };
                    dbContext.InstalledModules.Add(existing);
                    
                    // Audit Log
                    dbContext.AuditLogs.Add(new AuditLog
                    {
                        ActionType = ActionType.Create,
                        Module = "Extensibility",
                        Description = $"Installed new plugin module: {module.ModuleKey} v{module.Version}",
                        Timestamp = DateTime.UtcNow,
                        UserId = 1,
                        Username = "SYSTEM"
                    });
                }
                else if (existing.Version != module.Version)
                {
                    // Update version
                    existing.Version = module.Version;
                    
                    dbContext.AuditLogs.Add(new AuditLog
                    {
                        ActionType = ActionType.Update,
                        Module = "Extensibility",
                        Description = $"Updated plugin module: {module.ModuleKey} to v{module.Version}",
                        Timestamp = DateTime.UtcNow,
                        UserId = 1,
                        Username = "SYSTEM"
                    });
                }
            }

            foreach (var failure in _failedModules)
            {
                dbContext.AuditLogs.Add(new AuditLog
                {
                    ActionType = ActionType.Update, // Using Update as warning/error
                    Module = "Extensibility",
                    Description = $"Failed to load plugin: {failure}",
                    Timestamp = DateTime.UtcNow,
                    UserId = 1,
                    Username = "SYSTEM"
                });
            }

            dbContext.SaveChanges();
        }
    }

    public class LoadedModulesProvider
    {
        public IReadOnlyList<IModule> Modules { get; }

        public LoadedModulesProvider(List<IModule> modules)
        {
            Modules = modules.AsReadOnly();
        }
    }
}
