namespace Bekci.AI.Goap
{
    /// <summary>
    /// GOAP eylemi: ad, maliyet, önkoşullar ve etkiler.
    /// Blocked = true olan eylem planlayıcıda kullanılmaz (yardımcı kartı/sigortayı koruyorsa: "korunan eylem", G-10).
    /// Eylemin sahnede nasıl yürütüleceği (NavMesh yolu, animasyon...) G-08/G-09'da ayrı katmanda eklenecek.
    /// </summary>
    [System.Serializable]
    public class GoapAction
    {
        public string name;
        public float cost;
        public readonly WorldState preconditions = new WorldState();
        public readonly WorldState effects = new WorldState();
        public bool Blocked { get; set; }

        public GoapAction(string name, float cost)
        {
            this.name = name;
            this.cost = cost;
        }

        /// <summary>Akıcı kurulum: new GoapAction("Kasa kapısını aç", 1).Requires("kartVar").Gives("kasaAçık")</summary>
        public GoapAction Requires(string key, bool value = true)
        {
            preconditions.Set(key, value);
            return this;
        }

        public GoapAction Gives(string key, bool value = true)
        {
            effects.Set(key, value);
            return this;
        }

        public override string ToString() => $"{name} ({cost})";
    }
}
