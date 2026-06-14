using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace NavigationSimulatorUI.Helpers
{
    public class UdpCommunicator
    {
        private UdpClient _client;
        private int _listenPort;
        private bool _isListening;

        public event Action<string> OnMessageReceived;

        public UdpCommunicator(int listenPort)
        {
            _listenPort = listenPort;
        }

        // כעת פונקציית השליחה מקבלת גם את פורט היעד
        public void Send(string message, int targetPort)
        {
            try
            {
                if (_client == null) return;

                byte[] data = Encoding.ASCII.GetBytes(message + "\r\n");
                _client.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, targetPort));
            }
            catch { }
        }

        public void StartListening()
        {
            if (_isListening) return;

            try
            {
                _client = new UdpClient();
                _client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _client.Client.Bind(new IPEndPoint(IPAddress.Any, _listenPort));

                _isListening = true;

                Task.Run(async () =>
                {
                    while (_isListening)
                    {
                        try
                        {
                            var result = await _client.ReceiveAsync();
                            string msg = Encoding.UTF8.GetString(result.Buffer);
                            OnMessageReceived?.Invoke(msg);
                        }
                        catch (ObjectDisposedException) { break; }
                        catch { }
                    }
                });
            }
            catch
            {
                _isListening = false;
            }
        }

        public void StopListening()
        {
            _isListening = false;
            try
            {
                _client?.Close();
                _client = null;
            }
            catch { }
        }
    }
}