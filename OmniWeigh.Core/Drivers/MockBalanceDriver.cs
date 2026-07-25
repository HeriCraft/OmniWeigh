using System;
using System.Threading;
using System.Threading.Tasks;
using OmniWeigh.Core.Drivers;

namespace OmniWeigh.Core.Drivers
{
    // A deterministic, async-friendly mock driver using PeriodicTimer and CancellationToken
    public sealed class MockBalanceDriver : IBalanceDriver, IAsyncDisposable
    {
        private readonly Random _random = new Random();
        private readonly TimeSpan _period = TimeSpan.FromMilliseconds(200);
        private CancellationTokenSource? _cts;
        private Task? _loopTask;

        private double _targetWeight = 0.0;
        private double _currentWeight = 0.0;

        public string BrandName => "TCS";
        public string ModelName => "BS23511";
        public bool IsConnected { get; private set; }

        public event EventHandler<double>? WeightReceived;
        public event EventHandler<WeightReading>? WeightReadingReceived;
        public event EventHandler<string>? ConnectionError;

        public MockBalanceDriver()
        {
        }

        public Task ConnectedAsync(string portName, int baudRate)
        {
            if (IsConnected) return Task.CompletedTask;

            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task ConnectedAsync(OmniWeigh.Core.Models.HardwareProfile profile)
        {
            return ConnectedAsync(profile.ComPort, profile.BaudRate);
        }

        public async Task DisconnectAsync()
        {
            if (!IsConnected) return;
            IsConnected = false;
            await Task.CompletedTask;
        }

        public void SimulateNewWeight(double weight)
        {
            _targetWeight = weight;
            var rounded = Math.Round(_targetWeight, 2);
            WeightReceived?.Invoke(this, rounded);
            WeightReadingReceived?.Invoke(this, new WeightReading(rounded, "kg", Math.Abs(_currentWeight - _targetWeight) < 0.01, rounded.ToString()));
        }

        private async Task LoopAsync(CancellationToken ct)
        {
            // Simulation loop disconnected based on user request.
            await Task.CompletedTask;
        }

        public void Dispose()
        {
            // prefer async disposal but implement sync for compatibility
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public async ValueTask DisposeAsync()
        {
            await DisconnectAsync().ConfigureAwait(false);
        }
    }
}
