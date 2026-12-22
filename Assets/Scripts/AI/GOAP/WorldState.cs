using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Bekci.AI.Goap
{
    /// <summary>
    /// GOAP dünya durumu: anahtar → bool. (ör. "kartVar" = true)
    /// Önkoşullar, etkiler ve hedefler de aynı yapıyla (koşul kümesi) ifade edilir.
    /// </summary>
    public class WorldState
    {
        readonly Dictionary<string, bool> values = new Dictionary<string, bool>();

        public WorldState() { }

        public WorldState(WorldState other)
        {
            foreach (var kv in other.values) values[kv.Key] = kv.Value;
        }

        public IReadOnlyDictionary<string, bool> Values => values;
        public int Count => values.Count;

        public WorldState Set(string key, bool value)
        {
            values[key] = value;
            return this;
        }

        /// <summary>Tanımsız anahtar false sayılır.</summary>
        public bool Get(string key) => values.TryGetValue(key, out bool v) && v;

        public bool Has(string key) => values.ContainsKey(key);

        public bool TryGet(string key, out bool value) => values.TryGetValue(key, out value);

        public void Remove(string key) => values.Remove(key);

        /// <summary>Bu durum verilen koşulların hepsini sağlıyor mu?</summary>
        public bool Satisfies(WorldState conditions)
        {
            foreach (var kv in conditions.values)
                if (Get(kv.Key) != kv.Value) return false;
            return true;
        }

        /// <summary>Koşulun tek bir maddesini sağlıyor mu?</summary>
        public bool Satisfies(string key, bool value) => Get(key) == value;

        public WorldState Clone() => new WorldState(this);

        /// <summary>Sıralı, karşılaştırılabilir anahtar (kapalı liste için).</summary>
        public string Key()
        {
            var sb = new StringBuilder();
            foreach (var kv in values.OrderBy(k => k.Key, System.StringComparer.Ordinal))
                sb.Append(kv.Key).Append(kv.Value ? "=1;" : "=0;");
            return sb.ToString();
        }

        public override string ToString()
        {
            if (values.Count == 0) return "{}";
            return "{" + string.Join(", ", values.Select(kv => kv.Value ? kv.Key : "!" + kv.Key)) + "}";
        }
    }
}
