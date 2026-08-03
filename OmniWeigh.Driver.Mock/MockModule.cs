using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Driver.Mock
{
    public class MockModule : IModule
    {
        public string ModuleId => "OmniWeigh.Driver.Mock";
        public string Name => "Virtual Mock Driver";
        public string Version => "1.0.0";
        public string Description => "Pilote logiciel de test qui simule la pesée (mode bouchon) sans matériel réel.";

        public void RegisterServices(IServiceCollection services)
        {
            // Enregistre l'implémentation du driver dans l'injection de dépendances
            services.AddSingleton<IBalanceDriver, MockBalanceDriver>();
        }

        public IEnumerable<NavigationItem> GetNavigationItems()
        {
            return new List<NavigationItem>();
        }
    }
}
