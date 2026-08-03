using System;

namespace OmniWeigh.Contracts.Hardware
{
    public interface IHardwareStateProvider
    {
        HardwareState CurrentState { get; }
        event EventHandler<HardwareStateChangedEventArgs>? StateChanged;

        void UpdateScaleState(DeviceStatus status, string port = "");
        void UpdatePrinterState(DeviceStatus status);
    }
}
