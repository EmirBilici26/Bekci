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
}
