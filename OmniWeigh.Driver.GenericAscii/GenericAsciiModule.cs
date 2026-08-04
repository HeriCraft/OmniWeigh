using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts.Hardware;
using OmniWeigh.Sdk;

namespace OmniWeigh.Driver.GenericAscii
{
    public class GenericAsciiModule : IModule
    {
        public string ModuleKey => "OmniWeigh.Driver.GenericAscii";
        public string DisplayName => "Generic ASCII Driver";
        public string Version => "1.0.0";
        public string Description => "Pilote matériel pour balances envoyant un flux de texte ASCII brut sur port série.";

        public void Initialize(IServiceCollection services)
        {
            // Enregistre l'implémentation du driver dans l'injection de dépendances
            services.AddSingleton<IBalanceDriver, GenericAsciiBalanceDriver>();
        }

        public void OnEnable()
        {
        }

        public void OnDisable()
        {
        }
    }
}
