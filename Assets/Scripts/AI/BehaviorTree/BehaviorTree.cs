using System;
using System.Collections.Generic;

namespace Bekci.AI.BT
{
    public enum NodeStatus { Running, Success, Failure }

    /// <summary>
    /// Davranış ağacı düğümü (Y-06). Ağaç her karede kökten değerlendirilir (tepkisel ağaç):
    /// üstteki dal uygun hale gelince alttaki kendiliğinden bırakılır.
    /// </summary>
    public abstract class Node
    {
        public readonly string name;
        protected Node(string name) { this.name = name; }

        /// <summary>trace: bu karede çalışan düğümlerin adı (F1 görünümü için). null olabilir.</summary>
        public NodeStatus Tick(List<string> trace)
        {
            int mark = trace != null ? trace.Count : 0;
            trace?.Add(name);
            NodeStatus s = OnTick(trace);
            if (s == NodeStatus.Failure) trace?.RemoveRange(mark, trace.Count - mark); // denenip olmayan dal gösterilmez
            return s;
        }

        protected abstract NodeStatus OnTick(List<string> trace);
    }

    /// <summary>Çocukları sırayla dener; Failure dönmeyen ilk çocukta durur ("veya").</summary>
    public class Selector : Node
    {
        readonly Node[] children;
        public Selector(string name, params Node[] children) : base(name) { this.children = children; }

        protected override NodeStatus OnTick(List<string> trace)
        {
            foreach (Node c in children)
            {
                NodeStatus s = c.Tick(trace);
                if (s != NodeStatus.Failure) return s;
            }
            return NodeStatus.Failure;
        }
    }

    /// <summary>Çocukları sırayla çalıştırır; Success dönmeyen ilk çocukta durur ("ve").</summary>
    public class Sequence : Node
    {
        readonly Node[] children;
        public Sequence(string name, params Node[] children) : base(name) { this.children = children; }

        protected override NodeStatus OnTick(List<string> trace)
        {
            foreach (Node c in children)
            {
                NodeStatus s = c.Tick(trace);
                if (s != NodeStatus.Success) return s;
            }
            return NodeStatus.Success;
        }
    }

    public class Condition : Node
    {
        readonly Func<bool> test;
        public Condition(string name, Func<bool> test) : base(name) { this.test = test; }
        protected override NodeStatus OnTick(List<string> trace) => test() ? NodeStatus.Success : NodeStatus.Failure;
    }

    public class ActionNode : Node
    {
        readonly Func<NodeStatus> run;
        public ActionNode(string name, Func<NodeStatus> run) : base(name) { this.run = run; }
        protected override NodeStatus OnTick(List<string> trace) => run();
    }

    /// <summary>Decorator: Success ile Failure'ı değiştirir.</summary>
    public class Inverter : Node
    {
        readonly Node child;
        public Inverter(Node child) : base("Değil") { this.child = child; }

        protected override NodeStatus OnTick(List<string> trace)
        {
            NodeStatus s = child.Tick(null);
            return s == NodeStatus.Running ? s : s == NodeStatus.Success ? NodeStatus.Failure : NodeStatus.Success;
        }
    }

    /// <summary>Decorator: çocuk başarılı olduktan sonra belirli süre yeniden çalışmaz (Failure döner).</summary>
    public class Cooldown : Node
    {
        readonly Node child;
        readonly float seconds;
        readonly Func<float> clock;
        float readyAt = float.NegativeInfinity;

        public Cooldown(float seconds, Func<float> clock, Node child) : base("Bekleme süresi")
        {
            this.seconds = seconds;
            this.clock = clock;
            this.child = child;
        }

        protected override NodeStatus OnTick(List<string> trace)
        {
            if (clock() < readyAt) return NodeStatus.Failure;
            NodeStatus s = child.Tick(trace);
            if (s == NodeStatus.Success) readyAt = clock() + seconds;
            return s;
        }
    }

    /// <summary>Düğümlerin paylaştığı veriler (anahtar → değer).</summary>
    public class Blackboard
    {
        readonly Dictionary<string, object> data = new Dictionary<string, object>();
        public void Set<T>(string key, T value) => data[key] = value;
        public T Get<T>(string key, T fallback = default(T)) => data.TryGetValue(key, out object v) && v is T ? (T)v : fallback;
        public void Remove(string key) => data.Remove(key);
    }
}
