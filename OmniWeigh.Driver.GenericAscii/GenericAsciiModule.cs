using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Driver.GenericAscii
{
    public class GenericAsciiModule : IModule
    {
        public string ModuleId => "OmniWeigh.Driver.GenericAscii";
        public string Name => "Generic ASCII Driver";
        public string Version => "1.0.0";
        public string Description => "Pilote matériel pour balances envoyant un flux de texte ASCII brut sur port série.";

        public void RegisterServices(IServiceCollection services)
        {
            // Enregistre l'implémentation du driver dans l'injection de dépendances
            services.AddSingleton<IBalanceDriver, GenericAsciiBalanceDriver>();
        }

        public IEnumerable<NavigationItem> GetNavigationItems()
        {
            // Ce module ne rajoute pas d'éléments de navigation (UI)
            return new List<NavigationItem>();
        }
    }
}
