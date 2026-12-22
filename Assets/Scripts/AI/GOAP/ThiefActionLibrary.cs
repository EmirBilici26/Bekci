using System.Collections.Generic;

namespace Bekci.AI.Goap
{
    /// <summary>
    /// Usta hırsızın proje önerisindeki 8 eylemi (öneri tablosu). Testlerde ve G-08'de kullanılır.
    /// Hedef: kaçtı = true.
    /// </summary>
    public static class ThiefActionLibrary
    {
        public const string KartVar = "kartVar";
        public const string KasaAcik = "kasaAçık";
        public const string LazerKapali = "lazerKapalı";
        public const string CatiAcik = "çatıAçık";
        public const string ElmasVar = "elmasVar";
        public const string Kacti = "kaçtı";

        public static List<GoapAction> Create()
        {
            return new List<GoapAction>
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
        }

        public static WorldState Goal() => new WorldState().Set(Kacti, true);

        public static GoapAction Find(List<GoapAction> actions, string name) => actions.Find(a => a.name == name);
    }
}
