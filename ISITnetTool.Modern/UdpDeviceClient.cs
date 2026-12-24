using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace ISITnetTool.Modern
{
    public sealed class UdpDeviceClient : IDisposable
    {
        UdpClient _rx;
        UdpClient _tx;
        Thread _thread;
        volatile bool _running;
        public event Action<byte[], IPEndPoint> PacketReceived;
        public event Action<string> Error;

        public void Start()
        {
            if (_running) return;
            _tx = new UdpClient();
            _tx.EnableBroadcast = true;
            _rx = new UdpClient(Protocol.ListenPort);
            _running = true;
            _thread = new Thread(ReceiveLoop) { IsBackground = true, Name = "UDP-8014" };
            _thread.Start();
        }

        void ReceiveLoop()
        {
            while (_running)
            {
                try
                {
                    IPEndPoint remote = null;
                    byte[] data = _rx.Receive(ref remote);
                    var h = PacketReceived;
                    if (h != null) h(data, remote);
                }
                catch (Exception ex)
                {
                    if (_running)
                    {
                        var h = Error;
                        if (h != null) h(ex.Message);
                    }
                    break;
                }
            }
        }

        public void Broadcast(byte[] frame)
        {
            _tx.Send(frame, frame.Length, new IPEndPoint(IPAddress.Broadcast, Protocol.DevicePort));
        }

        public void SendTo(byte[] frame, string ip)
        {
            _tx.Send(frame, frame.Length, new IPEndPoint(IPAddress.Parse(ip), Protocol.DevicePort));
        }

        public void Dispose()
        {
            _running = false;
            try { if (_rx != null) _rx.Close(); } catch { }
            try { if (_tx != null) _tx.Close(); } catch { }
        }
    }
}
