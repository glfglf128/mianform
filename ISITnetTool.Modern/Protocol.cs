using System;
using System.Text;

namespace ISITnetTool.Modern
{
    public sealed class DeviceInfo
    {
        public string Name, Hardware, NetworkState, Ip, NetMask, Gateway, Mac, Firmware, MqttServer;
        public DateTime LastSeen;
    }

    public static class Protocol
    {
        public const int ListenPort = 8014;
        public const int DevicePort = 8015;
        static readonly byte[] Head = { 0xAA, 0xBB, 0xCC, 0xDD };

        public static byte[] Build(byte command, byte[] mac, string data)
        {
            byte[] payload = Encoding.ASCII.GetBytes(data ?? "");
            byte[] frame = new byte[4 + 1 + 6 + 2 + payload.Length + 1];
            Array.Copy(Head, frame, 4);
            frame[4] = command;
            for (int i = 0; i < 6; i++) frame[5 + i] = mac != null && i < mac.Length ? mac[i] : (byte)0xFF;
            frame[11] = 0;
            frame[12] = (byte)payload.Length;
            Array.Copy(payload, 0, frame, 13, payload.Length);
            frame[frame.Length - 1] = Checksum(frame, frame.Length - 1);
            return frame;
        }

        public static byte Checksum(byte[] bytes, int len)
        {
            int sum = 0;
            for (int i = 0; i < len; i++) sum += bytes[i];
            return (byte)(sum % 256);
        }

        public static bool TryParseDevice(byte[] b, out DeviceInfo d)
        {
            d = null;
            if (b == null || b.Length < 14) return false;
            if (b[0] != 0xAA || b[1] != 0xBB || b[2] != 0xCC || b[3] != 0xDD || b[4] != 0x80) return false;
            int dataLen = b[11] * 256 + b[12];
            if (b.Length < 13 + dataLen + 1) return false;
            // DevInfo fixed-length fields, as used by legacy MainForm.cs
            int[] lens = { 20, 10, 10, 15, 15, 15, 18, 24, 17 };
            string[] v = new string[lens.Length];
            int off = 13;
            for (int i = 0; i < lens.Length; i++)
            {
                if (off + lens[i] > b.Length) return false;
                v[i] = ReadFixed(b, off, lens[i]);
                off += lens[i];
            }
            d = new DeviceInfo {
                Name = v[0], Hardware = v[1], NetworkState = v[2], Ip = v[3],
                NetMask = v[4], Gateway = v[5], Mac = v[6], Firmware = v[7],
                MqttServer = v[8], LastSeen = DateTime.Now
            };
            return true;
        }

        static string ReadFixed(byte[] b, int off, int len)
        {
            int n = 0;
            while (n < len && b[off + n] != 0) n++;
            try { return Encoding.GetEncoding(936).GetString(b, off, n).Trim(); }
            catch { return Encoding.ASCII.GetString(b, off, n).Trim(); }
        }

        public static byte[] ParseMac(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            string h = s.Replace(":", "").Replace("-", "").Trim();
            if (h.Length != 12) return null;
            byte[] mac = new byte[6];
            for (int i = 0; i < 6; i++)
            {
                byte x;
                if (!byte.TryParse(h.Substring(i * 2, 2),
                    System.Globalization.NumberStyles.HexNumber, null, out x)) return null;
                mac[i] = x;
            }
            return mac;
        }
    }
}
