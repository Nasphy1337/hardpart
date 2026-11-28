using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace osu_trainer
{
    sealed class TosuLive : IDisposable
    {
        const string SocketGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
        readonly object gate = new object();
        volatile bool stop;
        Thread thread;

        public bool Playing { get; private set; }
        public int Current { get; private set; }
        public int Fc { get; private set; }
        public bool Connected { get; private set; }
        public int TimeMs { get; private set; }
        public int MapMs { get; private set; }
        public string Mods { get; private set; } = "";

        public void Start()
        {
            if (thread != null)
                return;
            stop = false;
            thread = new Thread(Loop) { IsBackground = true, Name = "tosu" };
            thread.Start();
        }

        public void Dispose()
        {
            stop = true;
        }

        public void Apply(string json)
        {
            if (string.IsNullOrEmpty(json))
                return;
            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch (Exception)
            {
                return;
            }
            string name = (string)root["state"]?["name"] ?? "";
            bool playing = string.Equals(name, "play", StringComparison.OrdinalIgnoreCase);
            int current = 0;
            int fc = 0;
            int timeMs = (int)Value(root["beatmap"]?["time"]?["live"]);
            int mapMs = (int)Value(root["beatmap"]?["time"]?["mp3"]);
            if (mapMs <= 0)
                mapMs = (int)Value(root["beatmap"]?["time"]?["lastObject"]);
            string mods = (string)root["play"]?["mods"]?["name"] ?? "";
            if (playing)
            {
                current = Round(Value(root["play"]?["pp"]?["current"]));
                fc = Round(Value(root["play"]?["pp"]?["fc"]));
            }
            lock (gate)
            {
                Playing = playing;
                Current = current;
                Fc = fc;
                TimeMs = timeMs < 0 ? 0 : timeMs;
                MapMs = mapMs < 0 ? 0 : mapMs;
                Mods = mods.Trim();
                Connected = true;
            }
        }

        public void Read(out bool playing, out int current, out int fc, out bool connected, out int timeMs, out int mapMs, out string mods)
        {
            lock (gate)
            {
                playing = Playing;
                current = Current;
                fc = Fc;
                connected = Connected;
                timeMs = TimeMs;
                mapMs = MapMs;
                mods = Mods ?? "";
            }
        }

        static double Value(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return 0;
            try
            {
                return token.Value<double>();
            }
            catch (Exception)
            {
                return 0;
            }
        }

        static int Round(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                return 0;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        void Loop()
        {
            while (!stop)
            {
                try
                {
                    Session();
                }
                catch (Exception)
                {
                }
                lock (gate)
                {
                    Connected = false;
                    Playing = false;
                }
                for (int i = 0; i < 10 && !stop; i++)
                    Thread.Sleep(100);
            }
        }

        void Session()
        {
            using (var tcp = new TcpClient())
            {
                var result = tcp.BeginConnect("127.0.0.1", 24050, null, null);
                if (!result.AsyncWaitHandle.WaitOne(400))
                {
                    tcp.Close();
                    return;
                }
                tcp.EndConnect(result);
                tcp.NoDelay = true;
                using (var stream = tcp.GetStream())
                {
                    stream.ReadTimeout = 2000;
                    stream.WriteTimeout = 2000;
                    byte[] pending;
                    if (!Handshake(stream, out pending))
                        return;
                    stream.ReadTimeout = 15000;
                    lock (gate)
                        Connected = true;
                    var pipe = new Pipe(stream, pending);
                    var text = new MemoryStream();
                    while (!stop)
                    {
                        string message = pipe.NextText(text);
                        if (message == null)
                            return;
                        if (message.Length > 0)
                            Apply(message);
                    }
                }
            }
        }

        static bool Handshake(NetworkStream stream, out byte[] pending)
        {
            pending = new byte[0];
            byte[] keyBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(keyBytes);
            string key = Convert.ToBase64String(keyBytes);
            string request =
                "GET /websocket/v2 HTTP/1.1\r\n" +
                "Host: 127.0.0.1:24050\r\n" +
                "Upgrade: websocket\r\n" +
                "Connection: Upgrade\r\n" +
                "Sec-WebSocket-Key: " + key + "\r\n" +
                "Sec-WebSocket-Version: 13\r\n\r\n";
            byte[] bytes = Encoding.ASCII.GetBytes(request);
            stream.Write(bytes, 0, bytes.Length);
            var data = new MemoryStream();
            var chunk = new byte[2048];
            while (data.Length < 8192)
            {
                int read = stream.Read(chunk, 0, chunk.Length);
                if (read <= 0)
                    return false;
                data.Write(chunk, 0, read);
                byte[] all = data.ToArray();
                int split = IndexOf(all, new byte[] { 13, 10, 13, 10 });
                if (split < 0)
                    continue;
                string response = Encoding.ASCII.GetString(all, 0, split);
                int rest = all.Length - (split + 4);
                pending = new byte[rest];
                Buffer.BlockCopy(all, split + 4, pending, 0, rest);
                string accept = Convert.ToBase64String(SHA1.Create().ComputeHash(Encoding.ASCII.GetBytes(key + SocketGuid)));
                return response.IndexOf("101", StringComparison.Ordinal) >= 0
                    && response.IndexOf(accept, StringComparison.Ordinal) >= 0;
            }
            return false;
        }

        static int IndexOf(byte[] data, byte[] needle)
        {
            for (int i = 0; i <= data.Length - needle.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (data[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match)
                    return i;
            }
            return -1;
        }

        sealed class Pipe
        {
            readonly NetworkStream stream;
            readonly MemoryStream buffer = new MemoryStream();

            public Pipe(NetworkStream stream, byte[] pending)
            {
                this.stream = stream;
                if (pending != null && pending.Length > 0)
                    buffer.Write(pending, 0, pending.Length);
            }

            public string NextText(MemoryStream text)
            {
                text.SetLength(0);
                while (true)
                {
                    byte[] header = Take(2);
                    if (header == null)
                        return null;
                    bool fin = (header[0] & 0x80) != 0;
                    int opcode = header[0] & 0x0F;
                    bool masked = (header[1] & 0x80) != 0;
                    long length = header[1] & 0x7F;
                    if (length == 126)
                    {
                        byte[] extra = Take(2);
                        if (extra == null)
                            return null;
                        length = (extra[0] << 8) | extra[1];
                    }
                    else if (length == 127)
                    {
                        byte[] extra = Take(8);
                        if (extra == null)
                            return null;
                        length = 0;
                        for (int i = 0; i < 8; i++)
                            length = (length << 8) | extra[i];
                    }
                    if (length < 0 || length > 2 * 1024 * 1024)
                        return null;
                    byte[] mask = null;
                    if (masked)
                    {
                        mask = Take(4);
                        if (mask == null)
                            return null;
                    }
                    byte[] payload = Take((int)length);
                    if (payload == null)
                        return null;
                    if (mask != null)
                    {
                        for (int i = 0; i < payload.Length; i++)
                            payload[i] = (byte)(payload[i] ^ mask[i & 3]);
                    }
                    if (opcode == 8)
                        return null;
                    if (opcode == 9)
                    {
                        Send(0x8A, payload);
                        continue;
                    }
                    if (opcode == 10)
                        continue;
                    if (opcode == 1)
                        text.SetLength(0);
                    if (opcode == 0 || opcode == 1)
                    {
                        text.Write(payload, 0, payload.Length);
                        if (fin)
                            return Encoding.UTF8.GetString(text.ToArray());
                    }
                }
            }

            byte[] Take(int count)
            {
                while (buffer.Length < count)
                {
                    var chunk = new byte[4096];
                    int read;
                    try
                    {
                        read = stream.Read(chunk, 0, chunk.Length);
                    }
                    catch (IOException)
                    {
                        return null;
                    }
                    if (read <= 0)
                        return null;
                    buffer.Write(chunk, 0, read);
                }
                byte[] all = buffer.ToArray();
                var taken = new byte[count];
                Buffer.BlockCopy(all, 0, taken, 0, count);
                buffer.SetLength(0);
                if (all.Length > count)
                    buffer.Write(all, count, all.Length - count);
                return taken;
            }

            void Send(byte opcode, byte[] payload)
            {
                int count = payload == null ? 0 : payload.Length;
                var mask = new byte[4];
                using (var rng = RandomNumberGenerator.Create())
                    rng.GetBytes(mask);
                var packet = new MemoryStream();
                packet.WriteByte(opcode);
                if (count < 126)
                    packet.WriteByte((byte)(0x80 | count));
                else
                {
                    packet.WriteByte(0x80 | 126);
                    packet.WriteByte((byte)(count >> 8));
                    packet.WriteByte((byte)count);
                }
                packet.Write(mask, 0, 4);
                for (int i = 0; i < count; i++)
                    packet.WriteByte((byte)(payload[i] ^ mask[i & 3]));
                byte[] bytes = packet.ToArray();
                stream.Write(bytes, 0, bytes.Length);
            }
        }
    }
}
