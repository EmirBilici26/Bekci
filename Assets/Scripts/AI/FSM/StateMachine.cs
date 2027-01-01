using UnityEngine;

namespace Bekci.AI
{
    /// <summary>
    /// State deseni: her durum Enter, Execute ve Exit metotlarına sahiptir.
    /// T, durumun sahibi olan NPC'dir (ör. GuardAI). Kaynak: Buckland (2005) 2. bölüm.
    /// </summary>
    public abstract class State<T>
    {
        /// <summary>F1 görünümünde gösterilecek ad.</summary>
        public abstract string Name { get; }

        public virtual void Enter(T owner) { }
        public abstract void Execute(T owner);
        public virtual void Exit(T owner) { }
    }

    /// <summary>Genel sonlu durum makinesi. Geçişleri gerekçesiyle Console'a yazar ve sonuncusunu F1 için saklar.</summary>
    public class StateMachine<T>
    {
        readonly T owner;
        readonly string ownerName;

        public State<T> Current { get; private set; }
        /// <summary>Son geçiş: "Devriye → Şüphelen (ses)". Henüz geçiş yoksa boş.</summary>
        public string LastTransition { get; private set; } = "";

        public StateMachine(T owner, string ownerName) { this.owner = owner; this.ownerName = ownerName; }

        public void ChangeState(State<T> next, string reason)
        {
            LastTransition = $"{(Current != null ? Current.Name : "—")} → {next.Name} ({reason})";
            Debug.Log($"[FSM] {ownerName}: {LastTransition}");
            Current?.Exit(owner);
            Current = next;
            Current.Enter(owner);
        }

        public void Update() => Current?.Execute(owner);
    }
}
