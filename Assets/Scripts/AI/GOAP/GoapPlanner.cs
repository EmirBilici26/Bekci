using System;
using System.Collections.Generic;
using System.Linq;

namespace Bekci.AI.Goap
{
    /// <summary>
    /// Koşul kümesi: anahtar → bool (ör. "kartVar" = true). Dünya durumu, önkoşul, etki ve hedef aynı yapıyla ifade edilir.
    /// </summary>
    public class WorldState
    {
        readonly Dictionary<string, bool> values;

        public WorldState(WorldState copyFrom = null) =>
            values = copyFrom != null ? new Dictionary<string, bool>(copyFrom.values) : new Dictionary<string, bool>();

        public IReadOnlyDictionary<string, bool> Values => values;
        public int Count => values.Count;

        public WorldState Set(string key, bool value) { values[key] = value; return this; }
        public bool TryGet(string key, out bool value) => values.TryGetValue(key, out value);
        public void Remove(string key) => values.Remove(key);

        /// <summary>Koşul sağlanıyor mu? Tanımsız anahtar false sayılır.</summary>
        public bool Satisfies(string key, bool value) => (values.TryGetValue(key, out bool v) && v) == value;

        /// <summary>Sıralı, karşılaştırılabilir anahtar (kapalı liste için).</summary>
        public string Key() =>
            string.Concat(values.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + (kv.Value ? "=1;" : "=0;")));
    }

    /// <summary>
    /// GOAP eylemi: ad, maliyet, önkoşullar ve etkiler.
    /// Blocked = true olan eylem planlayıcıda kullanılmaz (yardımcı kartı/sigortayı koruyorsa: "korunan eylem", G-10).
    /// Kurulum: new GoapAction("Kasa kapısını aç", 1).Requires("kartVar").Gives("kasaAçık")
    /// </summary>
    public class GoapAction
    {
        public readonly string name;
        public readonly float cost;
        public readonly WorldState preconditions = new WorldState(), effects = new WorldState();
        public bool Blocked { get; set; }

        public GoapAction(string name, float cost) { this.name = name; this.cost = cost; }

        public GoapAction Requires(string key, bool value = true) { preconditions.Set(key, value); return this; }
        public GoapAction Gives(string key, bool value = true) { effects.Set(key, value); return this; }
    }

    /// <summary>
    /// Geriye doğru (regresif) arama yapan GOAP planlayıcısı.
    /// Hedeften başlar: "henüz sağlanmamış koşullar" kümesi bir arama düğümüdür.
    /// Bir eylem, kümedeki en az bir koşulu sağlıyor ve hiçbiriyle çelişmiyorsa uygulanabilir;
    /// yeni küme = (küme − eylemin etkileri) ∪ (eylemin, mevcut dünyada sağlanmayan önkoşulları).
    /// Küme boşaldığında plan bulunmuştur. Arama, maliyete göre A* (sezgisel: kalan koşul sayısı;
    /// tüm eylem maliyetleri ≥ 1 olduğu için kabul edilebilir).
    /// Kaynak: Orkin (2006) "Three States and a Plan: The A.I. of F.E.A.R."
    /// </summary>
    public static class GoapPlanner
    {
        public class Result
        {
            public readonly List<GoapAction> plan = new List<GoapAction>();
            public float cost;
            public int expanded;
            public bool found;

            public override string ToString() =>
                found ? $"{string.Join(" → ", plan.Select(a => a.name))}  (maliyet {cost:0.##})" : "plan yok";
        }

        class Node
        {
            public WorldState unsatisfied;
            public string key;        // unsatisfied kümesinin anahtarı (bir kez hesaplanır)
            public float g;
            public Node parent;
            public GoapAction action; // bu düğüme gelirken (geriye doğru) seçilen eylem
        }

        /// <param name="maxExpanded">Sonsuz aramaya karşı güvenlik sınırı</param>
        public static Result Plan(WorldState current, WorldState goal, IEnumerable<GoapAction> actions, int maxExpanded = 5000)
        {
            var result = new Result();
            List<GoapAction> usable = actions.Where(a => a != null && !a.Blocked).ToList();
            var open = new MinHeap<Node>();
            var bestG = new Dictionary<string, float>();

            void Visit(Node n)
            {
                n.key = n.unsatisfied.Key();
                if (bestG.TryGetValue(n.key, out float old) && old <= n.g) return; // buraya daha ucuza gelinmiş
                bestG[n.key] = n.g;
                open.Push(n, n.g + n.unsatisfied.Count);
            }

            // Kök: hedefin, mevcut dünyada zaten sağlanmayan maddeleri
            var root = new WorldState();
            AddUnsatisfied(root, goal, current);
            Visit(new Node { unsatisfied = root });

            while (open.Count > 0)
            {
                Node node = open.Pop();
                if (bestG[node.key] < node.g) continue; // eski kopya
                if (++result.expanded > maxExpanded) break;

                if (node.unsatisfied.Count == 0)
                {
                    // Geriye doğru zincir: kökten uzaklaştıkça önce yapılacak eylemler gelir
                    for (Node n = node; n.action != null; n = n.parent) result.plan.Add(n.action);
                    result.cost = node.g;
                    result.found = true;
                    break;
                }

                foreach (GoapAction action in usable)
                    if (TryRegress(node.unsatisfied, action, current, out WorldState next))
                        Visit(new Node { unsatisfied = next, g = node.g + action.cost, parent = node, action = action });
            }
            return result;
        }

        /// <summary>conditions içinden mevcut dünyada sağlanmayanları target'a ekle. Var olan bir koşulla çelişirse false.</summary>
        static bool AddUnsatisfied(WorldState target, WorldState conditions, WorldState current)
        {
            foreach (var kv in conditions.Values)
            {
                if (target.TryGet(kv.Key, out bool existing) && existing != kv.Value) return false;
                if (!current.Satisfies(kv.Key, kv.Value)) target.Set(kv.Key, kv.Value);
            }
            return true;
        }

        /// <summary>Eylemi geriye doğru uygula. Hiçbir koşula yaramıyorsa ya da biriyle çelişiyorsa false.</summary>
        static bool TryRegress(WorldState unsatisfied, GoapAction action, WorldState current, out WorldState next)
        {
            next = null;
            bool helps = false;
            foreach (var kv in action.effects.Values)
            {
                if (!unsatisfied.TryGet(kv.Key, out bool wanted)) continue;
                if (wanted != kv.Value) return false;
                helps = true;
            }
            if (!helps) return false;

            next = new WorldState(unsatisfied);
            foreach (string key in action.effects.Values.Keys) next.Remove(key);
            return AddUnsatisfied(next, action.preconditions, current);
        }
    }

    /// <summary>Usta hırsızın proje önerisindeki 8 eylemi. Testlerde ve G-08'de kullanılır. Hedef: kaçtı = true.</summary>
    public static class ThiefActionLibrary
    {
        public const string KartVar = "kartVar", KasaAcik = "kasaAçık", LazerKapali = "lazerKapalı",
            CatiAcik = "çatıAçık", ElmasVar = "elmasVar", Kacti = "kaçtı";

        public static List<GoapAction> Create() => new List<GoapAction>
        {
            new GoapAction("Kartı al", 2).Gives(KartVar),
            new GoapAction("Kasa kapısını aç", 1).Requires(KartVar).Gives(KasaAcik),
            new GoapAction("Sigortadan lazerleri kapat", 3).Gives(LazerKapali),
            new GoapAction("Çatı camını kır", 4).Gives(CatiAcik),
            new GoapAction("Elmas 1'i al", 1).Requires(KasaAcik).Gives(ElmasVar),
            new GoapAction("Elmas 2'yi al", 1).Requires(LazerKapali).Gives(ElmasVar),
            new GoapAction("Elmas 3'ü al", 1).Requires(CatiAcik).Gives(ElmasVar),
            new GoapAction("Kaç", 2).Requires(ElmasVar).Gives(Kacti),
        };

        public static WorldState Goal() => new WorldState().Set(Kacti, true);

        public static GoapAction Find(List<GoapAction> actions, string name) => actions.Find(a => a.name == name);
    }
}
