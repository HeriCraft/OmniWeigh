using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

public class PluginLoadContext : AssemblyLoadContext
{
    private AssemblyDependencyResolver _resolver;

    public PluginLoadContext(string pluginPath) : base(isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly Load(AssemblyName assemblyName)
    {
        string assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (assemblyPath != null)
        {
            return LoadFromAssemblyPath(assemblyPath);
        }
        return null;
    }
}

class Program
{
    static void Main()
    {
        string moduleDir = @"c:\Users\WINDOWS 11\source\repos\OmniWeigh\OmniWeigh.Desktop\bin\Debug\net10.0-windows7.0\Modules";
        var file = Path.Combine(moduleDir, "OmniWeigh.TestPlugin.dll");
        
        try 
        {
            Console.WriteLine($"Loading from: {file}");
            
            var contractsPath = @"c:\Users\WINDOWS 11\source\repos\OmniWeigh\OmniWeigh.Desktop\bin\Debug\net10.0-windows7.0\OmniWeigh.Contracts.dll";
            var contractsAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(contractsPath);
            var iModuleType = contractsAssembly.GetType("OmniWeigh.Contracts.IModule");
            Console.WriteLine($"Found IModule Type: {iModuleType?.FullName}");

            var loadContext = new PluginLoadContext(file);
            var assembly = loadContext.LoadFromAssemblyPath(file);
            Console.WriteLine($"Loaded Plugin: {assembly.FullName}");
            
            Type[] types;
            try
            {
                types = assembly.GetTypes();
                Console.WriteLine($"Got {types.Length} types without exception.");
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t != null).ToArray();
                Console.WriteLine($"ReflectionTypeLoadException! Loader exceptions: {ex.LoaderExceptions.Length}");
                foreach(var le in ex.LoaderExceptions) {
                    Console.WriteLine($"  - {le.Message}");
                }
            }

            var moduleTypes = types
                        .Where(t => iModuleType != null && iModuleType.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                        .ToList();
                        
            Console.WriteLine($"Found {moduleTypes.Count} types implementing IModule.");
            foreach (var t in moduleTypes) 
            {
                Console.WriteLine($" - {t.FullName}");
            }
        }
        catch (Exception ex) 
        {
            Console.WriteLine($"EXCEPTION: {ex.GetType().Name} - {ex.Message}");
        }
    }
}
