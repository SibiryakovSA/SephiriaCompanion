using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace SephiriaCompanion
{
    // Alternative implementation compiled only into the DroidDeck AddOn.
    public sealed class LocalServer : IDisposable
    {
        readonly Func<string, byte[]> resource;
        readonly int port;
        readonly string token;
        readonly object gate = new object();
        readonly Dictionary<string, byte[]> latest = new Dictionary<string, byte[]>();
        readonly HashSet<string> dirty = new HashSet<string>();
        readonly HashSet<string> pendingImages = new HashSet<string>();
        readonly HashSet<string> images = new HashSet<string>();
        readonly Queue<string> commands = new Queue<string>();
        readonly ManualResetEvent closed = new ManualResetEvent(false);
        readonly Thread worker;
        volatile TcpClient active;
        volatile bool subscribed;
        int disposed;
        public bool HasSubscribers => subscribed;
        public string Session { get; } = Guid.NewGuid().ToString("N");

        public LocalServer(Func<string, byte[]> resource)
        {
            this.resource = resource;
            token = Environment.GetEnvironmentVariable("DROIDDECK_COMPANION_TOKEN");
            if (string.IsNullOrWhiteSpace(token) || token.Contains("\n") || token.Contains("\r") ||
                !int.TryParse(Environment.GetEnvironmentVariable("DROIDDECK_COMPANION_PORT"), out port) ||
                port < 1024 || port > 65535) throw new InvalidOperationException("Missing DroidDeck link settings");
            worker = new Thread(Run) { IsBackground = true, Name = "SephiriaCompanion.TCP" };
            worker.Start();
        }

        public int Publish(string channel, string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            lock (gate) { latest[channel] = bytes; dirty.Add(channel); }
            return bytes.Length;
        }

        public bool TryTake(out string json)
        {
            lock (gate) {
                json = commands.Count == 0 ? null : commands.Dequeue();
                return json != null;
            }
        }

        public void AssetReady(string path)
        {
            lock (gate) if (pendingImages.Remove(path)) images.Add(path);
        }

        void Run()
        {
            do {
                try {
                    using (var client = new TcpClient()) {
                        active = client;
                        client.NoDelay = true;
                        client.SendTimeout = 1500;
                        client.Connect(IPAddress.Loopback, port);
                        Pump(client);
                    }
                }
                catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException) { }
                finally {
                    active = null;
                    lock (gate) { subscribed = false; commands.Clear(); images.Clear(); pendingImages.Clear(); }
                }
            } while (!closed.WaitOne(1200));
        }

        void Pump(TcpClient client)
        {
            var socket = client.Client;
            var stream = client.GetStream();
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
            writer.WriteLine(token);
            var buffer = new byte[4096];
            var line = new MemoryStream();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            long heartbeat = 0;
            bool ready = false;
            while (!closed.WaitOne(10)) {
                if (socket.Poll(0, SelectMode.SelectRead)) {
                    int n = stream.Read(buffer, 0, buffer.Length);
                    if (n == 0) return;
                    for (int i=0; i<n; i++) {
                        if (buffer[i] != 10) {
                            if (line.Length >= 2048) return;
                            line.WriteByte(buffer[i]);
                            continue;
                        }
                        string message = Encoding.UTF8.GetString(line.ToArray()).TrimEnd('\r');
                        line.SetLength(0);
                        lock (gate) {
                            if (message == "subscribe") {
                                ready = true;
                                subscribed = false;
                                commands.Clear();
                                dirty.UnionWith(latest.Keys);
                                heartbeat = 0;
                            } else if (ready && Regex.IsMatch(message, @"^/(icon|map)--?[0-9]+\.png$")) {
                                if (images.Count + pendingImages.Count < 512) images.Add(message);
                            } else if (ready && message.StartsWith("{", StringComparison.Ordinal)) {
                                if (commands.Count >= 16) return;
                                commands.Enqueue(message);
                                subscribed = true;
                            }
                        }
                    }
                }
                if (!ready) continue;
                if (clock.ElapsedMilliseconds >= heartbeat) {
                    writer.WriteLine("hello " + Session);
                    heartbeat = clock.ElapsedMilliseconds + 1000;
                }
                var batch = new Dictionary<string, byte[]>();
                lock (gate) {
                    foreach (string key in dirty) batch[key] = latest[key];
                    dirty.Clear();
                    int budget = 65536;
                    foreach (string path in images) {
                        var bytes = resource(path.Substring(1));
                        if (bytes == null) { pendingImages.Add(path); continue; }
                        batch[path] = bytes;
                        if ((budget -= bytes.Length) <= 0) break;
                    }
                    if (images.Count > 0) images.ExceptWith(pendingImages);
                    foreach (var key in batch.Keys) images.Remove(key);
                }
                foreach (var pair in batch) {
                    // Independent chunks keep each line well below the bridge limit.
                    const int chunk = 24576;
                    var bytes = pair.Value;
                    for (int offset=0; offset<bytes.Length; offset+=chunk) {
                        int count = Math.Min(chunk, bytes.Length-offset);
                        writer.WriteLine(pair.Key + " " + offset + " " + bytes.Length + " " +
                            Convert.ToBase64String(bytes, offset, count));
                    }
                }
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            closed.Set();
            active?.Close();
            if (worker.Join(2000)) closed.Dispose();
        }
    }
}
