using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace GlassClock
{
    public class NtpResult
    {
        public bool Success;
        public long OffsetTicks;
        public long DelayTicks;
        public string Message;
    }

    public static class NtpClient
    {
        private static readonly DateTime NtpEpoch = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static NtpResult Query(string server, int timeoutMs)
        {
            NtpResult result = new NtpResult();
            UdpClient client = null;
            try
            {
                if (string.IsNullOrEmpty(server)) throw new ArgumentException("NTP 服务器地址为空");
                if (timeoutMs < 500) timeoutMs = 500;
                if (timeoutMs > 10000) timeoutMs = 10000;

                client = new UdpClient();
                client.Client.SendTimeout = timeoutMs;
                client.Client.ReceiveTimeout = timeoutMs;

                byte[] packet = new byte[48];
                packet[0] = 0x1B; // LI=0, VN=3, Mode=3(client)
                DateTime t1 = DateTime.UtcNow;
                WriteTimestamp(packet, 40, t1);

                IPEndPoint endpoint = ResolveEndpoint(server, 123);
                client.Send(packet, packet.Length, endpoint);

                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] response = client.Receive(ref remote);
                DateTime t4 = DateTime.UtcNow;

                if (response == null || response.Length < 48)
                    throw new InvalidDataException("NTP 响应格式不正确");

                int mode = response[0] & 0x07;
                if (mode != 4 && mode != 5)
                    throw new InvalidDataException("NTP 响应模式无效");

                DateTime t2 = ReadTimestamp(response, 32);
                DateTime t3 = ReadTimestamp(response, 40);

                long ticks1 = t1.Ticks;
                long ticks2 = t2.Ticks;
                long ticks3 = t3.Ticks;
                long ticks4 = t4.Ticks;

                long offset = ((ticks2 - ticks1) + (ticks3 - ticks4)) / 2;
                long delay = (ticks4 - ticks1) - (ticks3 - ticks2);
                if (delay < 0) delay = 0;

                // 明显异常的时间偏移不予采用
                if (Math.Abs(offset) > TimeSpan.TicksPerDay * 365)
                    throw new InvalidDataException("NTP 返回时间偏差异常");

                result.Success = true;
                result.OffsetTicks = offset;
                result.DelayTicks = delay;
                result.Message = "同步成功";
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
                return result;
            }
            finally
            {
                if (client != null) client.Close();
            }
        }

        private static IPEndPoint ResolveEndpoint(string host, int port)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip)) return new IPEndPoint(ip, port);
            IPAddress[] addresses = Dns.GetHostAddresses(host);
            if (addresses == null || addresses.Length == 0) throw new SocketException((int)SocketError.HostNotFound);
            for (int i = 0; i < addresses.Length; i++)
            {
                if (addresses[i].AddressFamily == AddressFamily.InterNetwork)
                    return new IPEndPoint(addresses[i], port);
            }
            return new IPEndPoint(addresses[0], port);
        }

        private static void WriteTimestamp(byte[] packet, int offset, DateTime utc)
        {
            TimeSpan span = utc.ToUniversalTime() - NtpEpoch;
            ulong seconds = (ulong)Math.Floor(span.TotalSeconds);
            double fraction = span.TotalSeconds - Math.Floor(span.TotalSeconds);
            uint frac = (uint)Math.Round(fraction * 4294967296.0);
            WriteUInt32(packet, offset, (uint)seconds);
            WriteUInt32(packet, offset + 4, frac);
        }

        private static DateTime ReadTimestamp(byte[] packet, int offset)
        {
            uint seconds = ReadUInt32(packet, offset);
            uint fraction = ReadUInt32(packet, offset + 4);
            double ms = (fraction * 1000.0) / 4294967296.0;
            return NtpEpoch.AddSeconds(seconds).AddMilliseconds(ms);
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }

        private static uint ReadUInt32(byte[] buffer, int offset)
        {
            return ((uint)buffer[offset] << 24) |
                   ((uint)buffer[offset + 1] << 16) |
                   ((uint)buffer[offset + 2] << 8) |
                   (uint)buffer[offset + 3];
        }
    }
}
