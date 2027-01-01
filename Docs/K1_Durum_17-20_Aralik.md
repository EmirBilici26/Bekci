# K1 durumu · 17–20 Aralık (11. hafta sonu)

Yol haritasındaki 17–20 Aralık işleri ve bunların dayandığı 10. hafta altyapısı.

## Nasıl çalıştırılır

1. Unity'de **Bekci > Sahneyi Kur (Blokaj + Görev 1-2)** menüsüne tıklayın. `Assets/Scenes/Muze.unity` oluşur, Build Settings'e eklenir, gerekli katmanlar (Engel, Oyuncu, NPC, Zemin) eklenir.
2. Play. **WASD** hareket, **Shift** koş (ses çıkarır), **E** etkileşim, **F1** YZ görünümü.
3. **Bekci > Testler > Tüm testleri çalıştır**: A* ve GOAP birim testleri (Test Framework paketi gerekmez).
4. **Bekci > Testler > GOAP plan tablosunu yazdır**: üç başlangıç durumunda hırsızın planı (G-12 için ilk tablo).

Sahne kurucu sahneyi baştan yazar. Sahnede elle düzenleme yapmaya başladıktan sonra menüyü tekrar çalıştırmayın.

## İş paketleri

| Kod | İş | Durum | Nerede |
|---|---|---|---|
| Y-01 | Move, Sprint, Interact; koşma sesi olayı | Yazıldı | `Scripts/Gameplay/Player/PlayerController.cs`, `Input/PlayerControls.inputactions`, `AI/Perception/Hearing.cs` (`NoiseSystem`) |
| Y-02 | Yol grafı: ızgara, zemin maliyetleri | Yazıldı | `AI/Pathfinding/GridGraph.cs`, `FloorCost.cs` |
| Y-03 | A*: ikili yığın, oktil sezgisel, maliyetli kenar, birim testi | Yazıldı | `AI/Pathfinding/AStar.cs` (`MinHeap` dahil), `Editor/BekciTestleri.cs` |
| Y-04 | Kapı kapanınca yeniden yol; Seek/Arrive ile yol takibi | Yazıldı | `Door.cs` → `GridGraph.UpdateArea` → `GraphChanged`; `AI/Steering/PathFollower.cs` |
| Y-05 | Yardımcı önden gider, geride kalanı bekler; Görev 1 tetikleyicileri | Yazıldı (BT öncesi sürüm) | `NPC/Companion/CompanionController.cs`, `Quests/*` |
| R-01 | Robot FSM: State deseni, 4 durum | Yazıldı | `AI/FSM/*`, `NPC/Guard/GuardStates.cs` |
| R-02 | Duyusal bellek | Yazıldı | `AI/Perception/SensoryMemory.cs` |
| R-03 | Görüş konisi + raycast, işitme; 2 farklı rota | Yazıldı | `Vision.cs`, `Hearing.cs`, sahne kurucuda Robot A/B rotaları |
| R-04 | Görev 2 akışı: terminal, yakalanınca başarısızlık | Yazıldı | `QuestInteractable.cs`, `QuestManager.cs` |
| G-01 | F1 çatısı: ortak çizim arayüzü | Yazıldı | `AI/DebugView/AIDebugView.cs` (`AIBehaviour`, `AIDebugDraw`) |
| G-02 | GOAP WorldState, Action | Yazıldı | `AI/GOAP/GoapPlanner.cs` (`WorldState`, `GoapAction`) |
| G-03 | Planlayıcı (geriye doğru, maliyetli) + 3 eylemlik test | Yazıldı | `AI/GOAP/GoapPlanner.cs` (`ThiefActionLibrary` dahil) |
| — | Harita blokajı (5 bölge, 84×60), kapılar, görev akışı | Yazıldı | `Editor/MuzeSahneKurucu.cs` |

## K1 kontrolünde denenecekler

- **Görev 1**: Yardımcı kuzeydeki kuru koridoru seçer (ıslak güney koridoru kısa ama ×5 maliyetli). Servis kapısını E ile kapatın: F1'de "graf değişti" kutusu çıkar, yardımcı ıslak koridordan yeni yol çizer. Oyuncu 6 birimden fazla geride kalınca yardımcı bekler, 3,5 birime gelince devam eder.
- **A* NavMeshAgent kullanmıyor**: Yol `GridGraph.FindPath → AStar.FindPath`. Projede NavMesh yok.
- **Görev 2**: Robotlar farklı rotalarda devriye gezer. Koşunca (Shift) 9 birim içindeki robot Şüphelen'e geçer; kısa süre görülmek de Şüphelen, 0,4 sn görülmek ya da 3 birimden yakında görülmek Kovala. İz kaybolunca Ara, bellek 7 sn sonra unutulunca Devriye. Yakalanınca kayıt noktasından tekrar başlanır. Terminal robotları kapatır ve 2→3 kapısı açılır.
- **F1**: Robot durumu ve son geçiş, görüş konileri, işitme halkaları, bellek konumu, tüm yollar, ıslak hücreler (mavi), kapı durumları.

## Sonraki adımlara bırakılan noktalar

- Yardımcının kararları şu an `CompanionController` içinde düz koşullarla. 21–23 Aralık'ta (Y-06, Y-07) davranış ağacına taşınacak; hareket kodu aynen kalacak.
- Can sistemi ve tehdit listesi Y-08 (24 Ara). HUD'da can yok.
- GOAP'ta eylemlerin sahnede yürütülmesi G-08/G-09 (25–26 Ara). `GoapAction.Blocked` korunan eylem bayrağı olarak hazır.
- Eşit maliyet: hepsi açıkken kart planı ve sigorta planı ikisi de 6 maliyetli. Planlayıcı eşitlikte önce bulunanı seçer (şu an sigorta). Önerideki "kart → kasa" planı varsayılan olsun isteniyorsa maliyetlerden biri değiştirilmeli; rapora not.
- Parametrelerin hepsi Inspector'da (görüş açısı, işitme yarıçapı, bellek süresi, eşikler, hızlar).
