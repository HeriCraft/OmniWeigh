using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace OmniWeigh.Contracts
{
    public interface IModule
    {
        string ModuleId { get; }
        string Name { get; }
        string Version { get; }
        string Description { get; }

        void RegisterServices(IServiceCollection services);
        IEnumerable<NavigationItem> GetNavigationItems();
    }
}
