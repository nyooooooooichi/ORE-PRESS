using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using OrePress.Domain;

namespace OrePress
{
    // Alternate slots: never overwrite the last known-good snapshot during a new write.
    // Integrity digest detects accidental partial writes, not deliberate tampering.
    public sealed class FactorySave
    {
        [Serializable] sealed class Envelope { public long sequence; public string payload; public string digest; }
        readonly string directory;
        long sequence;
        int activeSlot = -1;
        public FactorySave(string folder) { directory = folder; }
        string PathFor(int slot) => Path.Combine(directory, "factory-" + slot + ".json");
        static string Digest(long seq, string payload)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(seq.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + payload)));
        }
        public FactoryState Load()
        {
            FactoryState best = null;
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    if (!File.Exists(PathFor(i))) continue;
                    var e = JsonUtility.FromJson<Envelope>(File.ReadAllText(PathFor(i)));
                    if (e == null || e.sequence < 1 || e.sequence <= sequence || string.IsNullOrEmpty(e.payload) || e.digest != Digest(e.sequence, e.payload)) continue;
                    var state = JsonUtility.FromJson<FactoryState>(e.payload);
                    if (state == null || !state.IsValid()) continue;
                    best = state; sequence = e.sequence; activeSlot = i;
                }
                catch (Exception ex) { Debug.LogWarning("ORE PRESS save read: " + ex.Message); }
            }
            return best ?? new FactoryState();
        }
        public bool Save(FactoryState state)
        {
            if (state == null || !state.IsValid()) return false;
            try
            {
                Directory.CreateDirectory(directory);
                int nextSlot = activeSlot == 0 ? 1 : 0;
                long nextSequence = sequence + 1;
                string payload = JsonUtility.ToJson(state);
                var envelope = new Envelope { sequence = nextSequence, payload = payload, digest = Digest(nextSequence, payload) };
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope));
                using (var file = new FileStream(PathFor(nextSlot), FileMode.Create, FileAccess.Write, FileShare.None))
                { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
                sequence = nextSequence; activeSlot = nextSlot;
                return true;
            }
            catch (Exception ex) { Debug.LogWarning("ORE PRESS save write: " + ex.Message); return false; }
        }
    }
}
