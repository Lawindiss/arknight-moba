#if UNITY_EDITOR
using System;
using System.IO;

namespace AshLan
{
    // Exercise the normal worker and drain its last incomplete chunk at close.
    // The synchronous VM is the independent, original whole-JSON producer.
    public sealed class ReplayWriterSmoke : IDisposable
    {
        readonly string root = Path.Combine(Path.GetTempPath(), "ash-replay-" + Guid.NewGuid().ToString("N"));
        readonly EmbeddedMatch match;
        readonly ReplayChunkWriter writer;
        int pieces;

        public ReplayWriterSmoke(EmbeddedMatch vm)
        {
            Directory.CreateDirectory(root);
            match = vm;
            writer = new ReplayChunkWriter(root);
            match.ArchiveStep = budget =>
            {
                var part = match.DrainReplayPart(budget);
                if (part.Length == 0) return;
                pieces++;
                writer.Append(part);
            };
        }

        public void Verify(EmbeddedMatch original)
        {
            string meta = match.FinishReplay();
            match.ArchiveStep = null;
            if (pieces < 2 || File.Exists(Path.Combine(root, "meta.json")))
                throw new InvalidDataException("Replay was not written incrementally");
            string part;
            while ((part = match.DrainReplayPart(5)).Length != 0) writer.Append(part);
            writer.Complete(meta);
            if (meta != File.ReadAllText(Path.Combine(root, "meta.json")))
                throw new InvalidDataException("Replay metadata did not flush");
            original.FinishReplay();
            int count = 0;
            string full;
            while ((full = original.DrainReplay()).Length != 0)
            {
                string path = Path.Combine(root, "chunk-" + count++ + ".json");
                if (File.ReadAllText(path) != full || new FileInfo(path).Length != System.Text.Encoding.UTF8.GetByteCount(full))
                    throw new InvalidDataException("Full and partial replay bytes differ at chunk " + (count - 1));
            }
            if (count != 2 || Directory.GetFiles(root).Length != count + 1)
                throw new InvalidDataException("Unexpected replay chunk count");

            string failed = Path.Combine(root, "unwritable");
            Directory.CreateDirectory(failed);
            // A conflicting writer must not truncate the old file or publish
            // a library entry for a partially persisted game.
            string conflict = Path.Combine(failed, "chunk-0.json.tmp");
            File.WriteAllText(conflict, "reserved");
            using (var blocked = new ReplayChunkWriter(failed))
            {
                blocked.Append("{\"index\":0,\"frames\":[{}]}");
                bool refused = false;
                try { blocked.Complete(meta); }
                catch (IOException) { refused = true; }
                if (!refused || File.Exists(Path.Combine(failed, "meta.json")) || File.ReadAllText(conflict) != "reserved")
                    throw new InvalidDataException("Failed write published a recording");
            }
            UnityEngine.Debug.Log($"REPLAY_PARTS_PASS chunks={count} scheduled={pieces} bytes=identical conflict=preserved");
        }

        public void Dispose()
        {
            writer.Dispose();
            Directory.Delete(root, true);
        }
    }
}
#endif
