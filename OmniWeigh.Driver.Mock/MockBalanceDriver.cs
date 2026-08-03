using System;
using System.Threading;
using System.Threading.Tasks;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Driver.Mock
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

        public string DriverId => "Mock";
        public string BrandName => "OmniWeigh Virtual";
        public string ModelName => "Mock Balance";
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

        public Task ConnectedAsync(HardwareProfile profile)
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
            try
            {
                using var timer = new PeriodicTimer(_period);
                while (await timer.WaitForNextTickAsync(ct))
                {
                    if (IsConnected)
                    {
                        // Simulate weight fluctuations
                        double fluctuation = (_random.NextDouble() - 0.5) * 0.1; // +/- 0.05
                        _currentWeight += fluctuation;
                        
                        // Tend towards target weight
                        if (_currentWeight < _targetWeight) _currentWeight += 0.5;
                        if (_currentWeight > _targetWeight) _currentWeight -= 0.5;
                        
                        if (_currentWeight < 0) _currentWeight = 0;

                        var rounded = Math.Round(_currentWeight, 2);
                        bool isStable = Math.Abs(_currentWeight - _targetWeight) < 0.1;
                        
                        WeightReceived?.Invoke(this, rounded);
                        WeightReadingReceived?.Invoke(this, new WeightReading(rounded, "kg", isStable, rounded.ToString()));
                    }
                }
            }
            catch (OperationCanceledException) { }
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
