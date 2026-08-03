using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

class Program
{
    static void Main()
    {
        string moduleDir = @"c:\Users\WINDOWS 11\source\repos\OmniWeigh\OmniWeigh.Desktop\bin\Debug\net10.0-windows7.0\Modules";
        var file = Path.Combine(moduleDir, "OmniWeigh.TestPlugin.dll");
        
        try 
        {
            Console.WriteLine($"Loading from: {file}");
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
            Console.WriteLine($"Loaded: {assembly.FullName}");
            
            var iModuleType = typeof(OmniWeigh.Contracts.IModule);
            var moduleTypes = assembly.GetTypes()
                        .Where(t => iModuleType.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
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
            Console.WriteLine(ex.StackTrace);
            if (ex.InnerException != null)
                Console.WriteLine($"INNER: {ex.InnerException.Message}");
        }
    }
}
