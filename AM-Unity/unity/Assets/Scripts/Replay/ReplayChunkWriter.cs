using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace AshLan
{
    // One writer per recording. Only the producer touches pending and parts.
    // The background job gets its own immutable array. At most one complete
    // chunk is outstanding even on a slow disk. The library looks for meta.json.
    internal sealed class ReplayChunkWriter : IDisposable
    {
        readonly string folder;
        readonly List<string> parts = new List<string>(50);
        Task pending;
        IOException failure;
        int next;
        bool closed;

        internal ReplayChunkWriter(string folder) { this.folder = folder; }

        static void Write(string path, string[] data)
        {
            string temp = path + ".tmp";
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file, new UTF8Encoding(false), 32768))
                foreach (string part in data) writer.Write(part);
            File.Move(temp, path);
        }

        void Join()
        {
            if (pending == null) return;
            try { pending.GetAwaiter().GetResult(); }
            catch (Exception e)
            {
                // A storage failure should not terminate a live network match.
                failure = new IOException("Replay chunk write failed", e);
            }
            finally { pending = null; }
        }

        internal void Append(string part)
        {
            if (closed) throw new ObjectDisposedException(nameof(ReplayChunkWriter));
            if (failure != null) return;
            if (string.IsNullOrEmpty(part) || parts.Count >= 50 ||
                parts.Count == 0 && !part.StartsWith("{\"index\":" + next + ",\"frames\":[", StringComparison.Ordinal))
                throw new InvalidDataException("Replay chunk missing or out of order");
            bool last = part.EndsWith("]}", StringComparison.Ordinal);
            if (!last && part[part.Length - 1] != ',') throw new InvalidDataException("Truncated replay part");
            parts.Add(part);
            if (!last) return;
            Join();
            if (failure != null) return;
            var data = parts.ToArray();
            parts.Clear();
            string path = Path.Combine(folder, "chunk-" + next++ + ".json");
            pending = Task.Run(() => Write(path, data));
        }

        internal void Complete(string meta)
        {
            if (closed) throw new ObjectDisposedException(nameof(ReplayChunkWriter));
            Join();
            if (failure != null) throw failure;
            if (parts.Count != 0 || next == 0 || string.IsNullOrEmpty(meta))
                throw new InvalidDataException("Incomplete replay");
            Write(Path.Combine(folder, "meta.json"), new[] { meta });
            closed = true;
        }

        public void Dispose()
        {
            Join();
            parts.Clear();
            closed = true;
        }
    }
}
