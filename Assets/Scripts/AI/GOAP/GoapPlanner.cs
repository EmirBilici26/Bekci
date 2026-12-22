using System.Collections.Generic;

namespace Bekci.AI.Goap
{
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

            public override string ToString()
            {
                if (!found) return "plan yok";
                var names = new List<string>();
                foreach (var a in plan) names.Add(a.name);
                return string.Join(" → ", names) + $"  (maliyet {cost:0.##})";
            }
        }

        class Node
        {
            public WorldState unsatisfied;
            public float g;
            public Node parent;
            public GoapAction action; // bu düğüme gelirken (geriye doğru) seçilen eylem
        }

        /// <param name="maxExpanded">Sonsuz aramaya karşı güvenlik sınırı</param>
        public static Result Plan(WorldState current, WorldState goal, IEnumerable<GoapAction> actions, int maxExpanded = 5000)
        {
            var result = new Result();
            var usable = new List<GoapAction>();
            foreach (var a in actions) if (a != null && !a.Blocked) usable.Add(a);

            var root = new Node { unsatisfied = Unsatisfied(goal, current), g = 0f };
            var open = new MinHeap<Node>();
            var bestG = new Dictionary<string, float>();
            open.Push(root, root.unsatisfied.Count);
            bestG[root.unsatisfied.Key()] = 0f;

            while (open.Count > 0)
            {
                Node node = open.Pop();
                string key = node.unsatisfied.Key();
                if (bestG.TryGetValue(key, out float known) && known < node.g) continue; // eski kopya
                result.expanded++;
                if (result.expanded > maxExpanded) break;

                if (node.unsatisfied.Count == 0)
                {
                    // Geriye doğru zincir: kökten uzaklaştıkça önce yapılacak eylemler gelir.
                    for (Node n = node; n.action != null; n = n.parent) result.plan.Add(n.action);
                    result.cost = node.g;
                    result.found = true;
                    return result;
                }

                foreach (var action in usable)
                {
                    if (!IsRelevant(action, node.unsatisfied)) continue;
                    if (!TryRegress(node.unsatisfied, action, current, out WorldState next)) continue;

                    float g = node.g + action.cost;
                    string nk = next.Key();
                    if (bestG.TryGetValue(nk, out float old) && old <= g) continue;
                    bestG[nk] = g;
                    var child = new Node { unsatisfied = next, g = g, parent = node, action = action };
                    open.Push(child, g + next.Count);
                }
            }
            return result;
        }

        /// <summary>Hedefin, mevcut dünyada zaten sağlanan maddelerini çıkar.</summary>
        static WorldState Unsatisfied(WorldState goal, WorldState current)
        {
            var u = new WorldState();
            foreach (var kv in goal.Values)
                if (!current.Satisfies(kv.Key, kv.Value)) u.Set(kv.Key, kv.Value);
            return u;
        }

        /// <summary>Eylem en az bir koşulu sağlıyor ve hiçbir koşulla çelişmiyor mu?</summary>
        static bool IsRelevant(GoapAction action, WorldState unsatisfied)
        {
            bool helps = false;
            foreach (var kv in action.effects.Values)
            {
                if (!unsatisfied.TryGet(kv.Key, out bool wanted)) continue;
                if (wanted != kv.Value) return false;
                helps = true;
            }
            return helps;
        }

        static bool TryRegress(WorldState unsatisfied, GoapAction action, WorldState current, out WorldState next)
        {
            next = unsatisfied.Clone();
            foreach (var kv in action.effects.Values) next.Remove(kv.Key);
            foreach (var kv in action.preconditions.Values)
            {
                if (next.TryGet(kv.Key, out bool existing) && existing != kv.Value) return false; // çelişki
                if (!current.Satisfies(kv.Key, kv.Value)) next.Set(kv.Key, kv.Value);
            }
            return true;
        }
    }
}
