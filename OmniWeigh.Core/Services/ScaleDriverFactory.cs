using System;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Core.Services
{
    public class ScaleDriverFactory : IScaleDriverFactory
    {
        private readonly IConfigurationRegistry _registry;
        private readonly IEnumerable<IBalanceDriver> _availableDrivers;

        public ScaleDriverFactory(IConfigurationRegistry registry, IEnumerable<IBalanceDriver> availableDrivers)
        {
            _registry = registry;
            _availableDrivers = availableDrivers;
        }

        public IBalanceDriver CreateCurrentDriver()
        {
            var profile = _registry.CurrentHardwareProfile;
            
            // Find the driver matching the DriverType, or fallback to the first one/null
            var driver = _availableDrivers.FirstOrDefault(d => d.DriverId == profile.DriverType);
            
            if (driver == null)
            {
                // Fallback to mock if nothing is found (assuming Mock plugin is loaded and registered as Mock)
                driver = _availableDrivers.FirstOrDefault(d => d.DriverId == "Mock") 
                         ?? _availableDrivers.FirstOrDefault();
            }
            
            return driver ?? throw new InvalidOperationException("No balance drivers are loaded in the system.");
        }

        public async Task<IBalanceDriver> CreateAndConnectDriverAsync()
        {
            var driver = CreateCurrentDriver();
            var profile = _registry.CurrentHardwareProfile;
            
            await driver.ConnectedAsync(profile);
            
            return driver;
        }
    }
}
