using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts.Hardware;
using OmniWeigh.Sdk;

namespace OmniWeigh.Driver.Mock
{
    public class MockModule : IModule
    {
        public string ModuleKey => "OmniWeigh.Driver.Mock";
        public string DisplayName => "Virtual Mock Driver";
        public string Version => "1.0.0";
        public string Description => "Pilote logiciel de test qui simule la pesée (mode bouchon) sans matériel réel.";

        public void Initialize(IServiceCollection services)
        {
            // Enregistre l'implémentation du driver dans l'injection de dépendances
            services.AddSingleton<IBalanceDriver, MockBalanceDriver>();
        }

        public void OnEnable()
        {
        }

        public void OnDisable()
        {
        }
    }
}
