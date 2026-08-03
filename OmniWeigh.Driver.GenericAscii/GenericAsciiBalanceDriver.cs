using System;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using OmniWeigh.Contracts.Hardware;

namespace OmniWeigh.Driver.GenericAscii
{
    public sealed class GenericAsciiBalanceDriver : IBalanceDriver, IAsyncDisposable
    {
        private SerialPort? _serialPort;
        private CancellationTokenSource? _cts;
        private Task? _readLoopTask;
        private readonly IHardwareStateProvider _hardwareState;

        // Matches formats like: ST,GS,+00125.00kg or US,NT,-  12.0 lb
        // Group 1: ST|US|OL
        // Group 2: GS|NT
        // Group 3: Value (numeric)
        // Group 4: Unit (kg|lb|g|t)
        private static readonly Regex _frameRegex = new(
            @"^(ST|US|OL)\s*,\s*(GS|NT)\s*,\s*([+-]?\s*\d*\.?\d+)\s*(kg|lb|g|t)", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        // Fallback robust regex to extract weight from any string that contains a number followed by a unit
        private static readonly Regex _fallbackRegex = new(
            @"([+-]?\s*\d+\.?\d*)\s*(kg|lb|g|t)", 
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public string DriverId => "GenericAscii";
        public string BrandName => "Generic / Ohaus";
        public string ModelName => "Standard ASCII Stream";
        public bool IsConnected => _serialPort?.IsOpen ?? false;

        public event EventHandler<double>? WeightReceived;
        public event EventHandler<WeightReading>? WeightReadingReceived;
        public event EventHandler<string>? ConnectionError;

        public GenericAsciiBalanceDriver(IHardwareStateProvider hardwareState)
        {
            _hardwareState = hardwareState;
        }

        public Task ConnectedAsync(string portName, int baudRate)
        {
            return ConnectedAsync(new HardwareProfile 
            { 
                ComPort = portName, 
                BaudRate = baudRate,
                DataBits = 8,
                Parity = "None",
                StopBits = "One"
            }, CancellationToken.None);
        }

        public Task ConnectedAsync(HardwareProfile profile)
        {
            return ConnectedAsync(profile, CancellationToken.None);
        }

        public async Task ConnectedAsync(HardwareProfile profile, CancellationToken cancellationToken = default)
        {
            if (_serialPort != null && _serialPort.IsOpen) return;

            _cts = new CancellationTokenSource();
            
            _readLoopTask = Task.Run(() => ConnectionLoopAsync(profile, _cts.Token), CancellationToken.None);
            
            await Task.CompletedTask;
        }

        private async Task ConnectionLoopAsync(HardwareProfile profile, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    OpenPort(profile);
                    _hardwareState.UpdateScaleState(DeviceStatus.Online, profile.ComPort);
                    
                    await ReadLoopAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (!ct.IsCancellationRequested)
                    {
                        _hardwareState.UpdateScaleState(DeviceStatus.Offline, profile.ComPort);
                        ConnectionError?.Invoke(this, $"Connexion perdue ({profile.ComPort}). Reconnexion en cours... Détails: {ex.Message}");
                    }
                    ClosePort();
                }

                if (!ct.IsCancellationRequested)
                {
                    // Wait before attempting to reconnect
                    await Task.Delay(2000, ct).ConfigureAwait(false);
                }
            }

            _hardwareState.UpdateScaleState(DeviceStatus.Offline, profile.ComPort);
            ClosePort();
        }

        private void OpenPort(HardwareProfile profile)
        {
            if (_serialPort != null && _serialPort.IsOpen) return;

            Parity parity = Enum.TryParse<Parity>(profile.Parity, true, out var p) ? p : Parity.None;
            StopBits stopBits = Enum.TryParse<StopBits>(profile.StopBits, true, out var s) ? s : StopBits.One;

            _serialPort = new SerialPort(profile.ComPort, profile.BaudRate, parity, profile.DataBits, stopBits)
            {
                ReadTimeout = 1000,
                WriteTimeout = 1000,
                NewLine = "\r\n",
                Encoding = Encoding.ASCII
            };

            _serialPort.Open();
        }

        private void ClosePort()
        {
            try
            {
                if (_serialPort != null)
                {
                    if (_serialPort.IsOpen)
                    {
                        _serialPort.BaseStream.Close();
                        _serialPort.Close();
                    }
                    _serialPort.Dispose();
                    _serialPort = null;
                }
            }
            catch
            {
                // Ignore errors during close
            }
        }

        private async Task ReadLoopAsync(CancellationToken ct)
        {
            if (_serialPort == null || !_serialPort.IsOpen) return;

            using var stream = _serialPort.BaseStream;
            byte[] buffer = new byte[1024];
            StringBuilder frameBuilder = new StringBuilder();

            while (!ct.IsCancellationRequested && _serialPort.IsOpen)
            {
                // ReadAsync will throw IOException if the port is physically disconnected (e.g., USB unplugged)
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
                
                if (bytesRead > 0)
                {
                    string data = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    frameBuilder.Append(data);

                    string content = frameBuilder.ToString();
                    int rIdx = content.IndexOf('\r');
                    int nIdx = content.IndexOf('\n');
                    
                    while (rIdx >= 0 || nIdx >= 0)
                    {
                        int splitIdx = -1;
                        int skip = 1;
                        if (rIdx >= 0 && nIdx == rIdx + 1)
                        {
                            splitIdx = rIdx;
                            skip = 2;
                        }
                        else if (rIdx >= 0 && (nIdx == -1 || rIdx < nIdx))
                        {
                            splitIdx = rIdx;
                        }
                        else
                        {
                            splitIdx = nIdx;
                        }

                        string frame = content.Substring(0, splitIdx).Trim();
                        frameBuilder.Remove(0, splitIdx + skip);
                        content = frameBuilder.ToString();

                        if (!string.IsNullOrWhiteSpace(frame))
                        {
                            ParseFrame(frame);
                        }

                        rIdx = content.IndexOf('\r');
                        nIdx = content.IndexOf('\n');
                    }
                }
                else
                {
                    // If ReadAsync returns 0, the stream has been closed or reached EOF.
                    // Throw to break the loop and trigger the reconnection logic.
                    throw new IOException("Stream was closed by the underlying port (0 bytes read).");
                }
            }
        }

        private void ParseFrame(string frame)
        {
            var match = _frameRegex.Match(frame);
            if (match.Success)
            {
                string stabilityFlag = match.Groups[1].Value.ToUpperInvariant();
                string valueStr = match.Groups[3].Value.Replace(" ", "").Replace(",", ".");
                string unit = match.Groups[4].Value.ToLowerInvariant();

                if (double.TryParse(valueStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
                {
                    bool isStable = stabilityFlag == "ST";
                    var rounded = Math.Round(value, 2);

                    WeightReceived?.Invoke(this, rounded);
                    WeightReadingReceived?.Invoke(this, new WeightReading(rounded, unit, isStable, frame));
                }
            }
            else
            {
                // Try fallback regex for formats like "ASNG/W+  1.00  kg"
                var fallbackMatch = _fallbackRegex.Match(frame);
                if (fallbackMatch.Success)
                {
                    string valueStr = fallbackMatch.Groups[1].Value.Replace(" ", "").Replace(",", ".");
                    string unit = fallbackMatch.Groups[2].Value.ToLowerInvariant();
                    
                    if (double.TryParse(valueStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
                    {
                        // Guess stability: assume unstable if it contains "US" or "UN" or "?"
                        string frameUpper = frame.ToUpperInvariant();
                        bool isStable = !frameUpper.Contains("US") && !frameUpper.Contains("UN") && !frameUpper.Contains("?");
                        
                        var rounded = Math.Round(value, 2);
                        WeightReceived?.Invoke(this, rounded);
                        WeightReadingReceived?.Invoke(this, new WeightReading(rounded, unit, isStable, frame));
                        return; // Successfully parsed
                    }
                }

                // Fallback for simple numeric frames just in case
                if (double.TryParse(frame.Replace(",", "."), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double simpleVal))
                {
                    var rounded = Math.Round(simpleVal, 2);
                    WeightReceived?.Invoke(this, rounded);
                    WeightReadingReceived?.Invoke(this, new WeightReading(rounded, "kg", true, frame));
                }
                else
                {
                    // For debugging: expose the unrecognized frame
                    ConnectionError?.Invoke(this, $"Trame ignorée: {frame}");
                }
            }
        }

        public Task DisconnectAsync()
        {
            return DisconnectAsync(CancellationToken.None);
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken)
        {
            try
            {
                _cts?.Cancel();
                if (_readLoopTask != null)
                {
                    await _readLoopTask.ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                ClosePort();
                _cts?.Dispose();
                _cts = null;
                _readLoopTask = null;
            }
        }

        public void Dispose()
        {
            // Sync fallback
            _cts?.Cancel();
            ClosePort();
            _cts?.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            await DisconnectAsync().ConfigureAwait(false);
        }
    }
}
