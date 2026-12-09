using System;
using System.IO.Ports;
using System.IO.Pipes;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Other;
using LogLevel = Other.LogManager.LogLevel;

namespace MouseMovementLibraries.ArduinoSupport
{

    internal sealed class ArduinoInput
    {
        private readonly NamedPipeClientStream? _pipeClient;
        private readonly SerialPort? _serialPort;
        private readonly bool _usePipe;

        public string PortName => _usePipe ? "NamedPipe" : (_serialPort?.PortName ?? "");
        public bool IsOpen => _usePipe ? (_pipeClient?.IsConnected == true) : (_serialPort?.IsOpen == true);

        public ArduinoInput(string targetName, bool usePipe)
        {
            _usePipe = usePipe;
            if (usePipe)
            {
                _pipeClient = new NamedPipeClientStream(".", targetName, PipeDirection.InOut, PipeOptions.Asynchronous);
                _pipeClient.Connect(3000);
            }
            else
            {
                string digits = Regex.Match(targetName ?? string.Empty, "\\d+").Value;
                if (string.IsNullOrEmpty(digits))
                    throw new ArgumentException("Invalid COM port input.", nameof(targetName));

                _serialPort = new SerialPort("COM" + digits, 115200);
                _serialPort.Open();
            }
        }

        public void SendMouseCommand(int x, int y, int click)
        {
            if (_usePipe)
            {
                if (_pipeClient == null || !_pipeClient.IsConnected)
                    throw new InvalidOperationException("Named Pipe connection is not open.");

                byte[] bytes = System.Text.Encoding.ASCII.GetBytes($"{x},{y},{click}\n");
                _pipeClient.Write(bytes, 0, bytes.Length);
                _pipeClient.Flush();
            }
            else
            {
                if (_serialPort == null || !_serialPort.IsOpen)
                    throw new InvalidOperationException("Serial port is not open.");

                _serialPort.Write($"{x},{y},{click}\n");
            }
        }

        public void Close()
        {
            if (_usePipe)
            {
                _pipeClient?.Close();
                _pipeClient?.Dispose();
            }
            else
            {
                if (_serialPort != null && _serialPort.IsOpen)
                    _serialPort.Close();
                _serialPort?.Dispose();
            }
        }
    }

    internal static class ArduinoManager
    {
        private static readonly object _gate = new();
        private static ArduinoInput? _input;

        private static SerialPort? _physicalSerialPort;
        private static NamedPipeServerStream? _pipeServer;
        private static CancellationTokenSource? _proxyCts;
        private static string? _spoofedPort;

        public static bool IsAvailable => _input?.IsOpen == true;

        public static bool Connect()
        {
            lock (_gate)
            {
                string targetPort = Zyrex.Class.AimSettings.ArduinoComPort;

                if (IsAvailable)
                {
                    if (targetPort == "Auto" || (_spoofedPort == targetPort))
                        return true;

                    Dispose();
                }

                string? actualPort = null;
                if (targetPort == "Auto")
                {
                    actualPort = ArduinoSpoofer.AutoDetectArduinoPort();
                    if (string.IsNullOrEmpty(actualPort))
                    {

                        string[] ports = SerialPort.GetPortNames();
                        if (ports.Length > 0)
                        {
                            actualPort = ports.OrderByDescending(p => {
                                var m = Regex.Match(p, @"\d+");
                                return m.Success ? int.Parse(m.Value) : 0;
                            }).FirstOrDefault();
                        }
                    }
                }
                else
                {
                    actualPort = targetPort;
                }

                if (string.IsNullOrEmpty(actualPort))
                {
                    LogManager.Log(LogLevel.Error, "Arduino not found. Connect it and try again.", true, 5000);
                    return false;
                }

                _spoofedPort = actualPort;

                try
                {
                    _input = new ArduinoInput(actualPort, false);
                    LogManager.Log(LogLevel.Info, $"Arduino conectado diretamente em {actualPort}.", true, 3000);
                    return true;
                }
                catch (Exception ex)
                {
                    _input = null;
                    LogManager.Log(LogLevel.Error, $"Falha ao conectar no Arduino em {actualPort}: {ex.Message}", true, 5000);
                    return false;
                }
            }
        }

        private static void PhysicalSerial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            var server = _pipeServer;
            var serial = _physicalSerialPort;
            if (server == null || !server.IsConnected || serial == null || !serial.IsOpen) return;

            try
            {
                int bytesToRead = serial.BytesToRead;
                if (bytesToRead > 0)
                {
                    byte[] buffer = new byte[bytesToRead];
                    serial.Read(buffer, 0, bytesToRead);
                    server.Write(buffer, 0, bytesToRead);
                    server.Flush();
                }
            }
            catch { }
        }

        private static async Task ProxyPipeToSerial(CancellationToken token)
        {
            var server = _pipeServer;
            if (server == null) return;

            try
            {
                await server.WaitForConnectionAsync(token);
                byte[] buffer = new byte[1024];

                while (!token.IsCancellationRequested && server.IsConnected)
                {
                    int readBytes = await server.ReadAsync(buffer, 0, buffer.Length, token);
                    var serial = _physicalSerialPort;
                    if (readBytes > 0 && serial != null && serial.IsOpen)
                    {
                        serial.Write(buffer, 0, readBytes);
                    }
                }
            }
            catch { }
        }

        public static void SendMove(int dx, int dy)
        {
            if (_input == null) return;
            try
            {
                _input.SendMouseCommand(dx, dy, 0);
            }
            catch { }
        }

        public static void SendClick(bool pressed)
        {
            if (_input == null) return;
            try
            {
                _input.SendMouseCommand(0, 0, pressed ? 1 : 0);
            }
            catch { }
        }

        private static void CleanProxy()
        {
            try { _proxyCts?.Cancel(); } catch { }
            try { _proxyCts?.Dispose(); } catch { }
            _proxyCts = null;

            try { _input?.Close(); } catch { }
            _input = null;

            try { _pipeServer?.Close(); } catch { }
            try { _pipeServer?.Dispose(); } catch { }
            _pipeServer = null;

            try { _physicalSerialPort?.Close(); } catch { }
            try { _physicalSerialPort?.Dispose(); } catch { }
            _physicalSerialPort = null;
        }

        public static void Dispose()
        {
            lock (_gate)
            {
                CleanProxy();
                _spoofedPort = null;
            }
        }
    }
}
