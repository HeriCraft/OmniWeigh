using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Contracts;

namespace OmniWeigh.TestPlugin
{
    public class TestModule : IModule
    {
        public string ModuleId => "OmniWeigh.TestPlugin";
        public string Name => "Module de Test";
        public string Version => "1.0.0";
        public string Description => "Un module de test pour valider l'architecture de plugin (dynamiquement chargé).";

        public void RegisterServices(IServiceCollection services)
        {
            services.AddTransient<TestViewModel>();
            services.AddTransient<TestView>();
        }

        public IEnumerable<NavigationItem> GetNavigationItems()
        {
            return new List<NavigationItem>
            {
                new NavigationItem
                {
                    Title = "🧪   Test Plugin",
                    Order = 900,
                    TargetViewType = typeof(TestView),
                    RequiredRole = "ADMIN"
                }
            };
        }
    }

    public class TestViewModel
    {
        public string Message => "Bonjour depuis le Test Plugin chargé dynamiquement !";
    }
}
