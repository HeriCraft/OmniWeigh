using System;
using Microsoft.Extensions.DependencyInjection;
using OmniWeigh.Sdk;

namespace OmniWeigh.TestPlugin
{
    public class TestModule : IModule, IModuleNavigation
    {
        public string ModuleKey => "OmniWeigh.TestPlugin";
        public string DisplayName => "Module de Test";
        public string Version => "1.0.0";
        public string Description => "Un module de test pour valider l'architecture de plugin (dynamiquement chargé).";

        public void Initialize(IServiceCollection services)
        {
            services.AddTransient<TestViewModel>();
            services.AddTransient<TestView>();
        }

        public void OnEnable()
        {
        }

        public void OnDisable()
        {
        }

        public string MenuTitle => "Test Plugin";
        public string MenuIcon => "\uE9F9"; // Document icon or something
        public int MenuOrder => 900;
        public Type ViewType => typeof(TestView);
        public Type? ViewModelType => typeof(TestViewModel);
        public string? RequiredPermissionCode => null;
    }

    public class TestViewModel
    {
        public string Message => "Bonjour depuis le Test Plugin chargé dynamiquement !";
    }
}
