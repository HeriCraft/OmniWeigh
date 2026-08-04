using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Core.Services
{
    public interface IScaleDriverFactory
    {
        IBalanceDriver CreateCurrentDriver();
        Task<IBalanceDriver> CreateAndConnectDriverAsync();
    }
}
