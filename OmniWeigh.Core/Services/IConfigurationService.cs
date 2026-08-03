using OmniWeigh.Core.Models;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Core.Services
{
    public interface IConfigurationService
    {
        Task<HardwareProfile> GetHardwareProfileAsync();
        Task SaveHardwareProfileAsync(HardwareProfile profile);
        
        Task<Company?> GetCompanyAsync();
        Task SaveCompanyAsync(Company company);

        Task<string> GetThemePreferenceAsync();
        Task SaveThemePreferenceAsync(string themeName);
    }
}
