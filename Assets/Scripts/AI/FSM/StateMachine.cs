using System.Collections.Generic;
using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// Genel sonlu durum makinesi. Geçişleri gerekçesiyle kaydeder (F1 ve rapor için).
    /// </summary>
    public class StateMachine<T>
    {
        readonly T owner;
        readonly List<string> history = new List<string>();

        public State<T> Current { get; private set; }
        public State<T> Previous { get; private set; }
        public float TimeInState => Time.time - enteredAt;
        public IReadOnlyList<string> History => history;
        /// <summary>Geçişleri Console'a yaz.</summary>
        public bool logTransitions = true;
        public string ownerName = "";

        float enteredAt;
        const int MaxHistory = 4;

        public StateMachine(T owner) { this.owner = owner; }

        public void ChangeState(State<T> next, string reason = "")
        {
            if (next == null) return;
            Current?.Exit(owner);
            Previous = Current;
            Current = next;
            enteredAt = Time.time;

            string from = Previous != null ? Previous.Name : "—";
            string entry = string.IsNullOrEmpty(reason) ? $"{from} → {next.Name}" : $"{from} → {next.Name} ({reason})";
            history.Add(entry);
            if (history.Count > MaxHistory) history.RemoveAt(0);
            if (logTransitions) Debug.Log($"[FSM] {ownerName}: {entry}");

            Current.Enter(owner);
        }

        public void Update() => Current?.Execute(owner);

        public bool IsIn(State<T> state) => Current == state;
    }
}
