using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Services
{
    public interface IConfigurationRegistry
    {
        HardwareProfile CurrentHardwareProfile { get; }
        Company? CurrentCompany { get; }
        string CurrentTheme { get; }

        Task InitializeAsync();
        Task UpdateHardwareProfileAsync(HardwareProfile profile);
        Task UpdateCompanyAsync(Company company);
        Task UpdateThemeAsync(string themeName);

        event EventHandler? ConfigurationChanged;
    }
}
