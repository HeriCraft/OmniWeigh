using System;
using System.Threading.Tasks;
using OmniWeigh.Core.Drivers;

namespace OmniWeigh.Core.Services
{
    public class ScaleDriverFactory : IScaleDriverFactory
    {
        private readonly IConfigurationRegistry _registry;
        private readonly IHardwareStateProvider _hardwareState;

        public ScaleDriverFactory(IConfigurationRegistry registry, IHardwareStateProvider hardwareState)
        {
            _registry = registry;
            _hardwareState = hardwareState;
        }

        public IBalanceDriver CreateCurrentDriver()
        {
            var profile = _registry.CurrentHardwareProfile;
            
            return profile.DriverType switch
            {
                "SerialPortDriver" => new GenericAsciiBalanceDriver(_hardwareState),
                "MockBalanceDriver" => new MockBalanceDriver(),
                "Mock" => new MockBalanceDriver(),
                _ => new MockBalanceDriver() // Fallback
            };
        }

        public async Task<IBalanceDriver> CreateAndConnectDriverAsync()
        {
            var driver = CreateCurrentDriver();
            var profile = _registry.CurrentHardwareProfile;
            
            await driver.ConnectedAsync(profile.ComPort, profile.BaudRate);
            
            return driver;
        }
    }
}
