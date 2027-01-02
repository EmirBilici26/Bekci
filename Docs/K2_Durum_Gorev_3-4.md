# K2 durumu · Görev 3, Görev 4 ve yardımcının davranış ağacı

Yol haritasındaki 21–26 Aralık işleri. K1 için: `K1_Durum_17-20_Aralik.md`.

## Nasıl çalıştırılır

1. `Assets/Scenes/Muze.unity` sahnesini açıp Play'e basın. Görev 3-4 sahneye eklenmiş durumda.
2. **Bekci > Görev 3-4'ü sahneye ekle**: yalnızca `Görev 3-4 (hırsız, sürü)` grubunu yeniden kurar. Sahnenin geri kalanını silmez; Görev 2 kayıt noktasını, drone hızlarını ve yardımcının birkaç ayarını da günceller.
3. **Bekci > Testler > Görevi atla (Play sırasında)**: etkin görevi tamamlar, oyuncuyu sonraki görevin başına taşır.
4. **Bekci > Testler > Tüm testleri çalıştır**: 28 test (A*, GOAP, davranış ağacı, sürü ızgarası, saklanma, can).
5. **Bekci > Can sistemini sahneye ekle**: yalnızca `Can sistemi` grubunu (elektrikli kablo) yeniden kurar ve oyuncuda yoksa can bileşenini ekler.

## İş paketleri

| Kod | İş | Nerede |
|---|---|---|
| Y-06 | Davranış ağacı: Selector, Sequence, Condition, Action, Inverter, Cooldown, Blackboard | `AI/BehaviorTree/BehaviorTree.cs` |
| Y-07 | Yardımcının ağacı: Uyarı, Görev rolü, İzle | `NPC/Companion/CompanionController.cs` |
| Y-09 | Görev 2 rolü: saklanma yeri işaretleme | aynı dosya, `MarkHidingSpot` |
| Y-10 | Görev 3 rolü: yol kesme, telsiz | aynı dosya, `CutOff`, `ReportThief` |
| Y-17 | Görev 4 rolü: ikinci çoban | aynı dosya, `Herd` |
| R-05, R-06 | Çırak hırsız: Wander, Evade, Hide, engelden kaçınma | `NPC/Thief/ApprenticeThief.cs`, `AI/Steering/HidingSpot.cs` |
| R-07 | Oyuncunun görüş konisi | `Vision` (oyuncuda), `ThiefQuest.cs` |
| R-08 | Görev 3 akışı: 90 sn, yakalama | `Gameplay/Quests/Quest.cs` (`TimedQuest`), `ThiefQuest.cs` |
| G-04, G-05 | Ayrılma, hizalanma, birleşme; ızgara tabanlı komşu araması | `AI/Flocking/Flocking.cs` |
| G-06, G-07 | Flee, engelden kaçınma, istasyon, 150 sn | `NPC/Flock/FlockManager.cs`, `FlockQuest.cs` |

## Can sistemi (Y-08'in can kısmı)

- Can 0–100, görevler arasında taşınır; ekranda üç elmas (`PlayerHealth.cs`, `GameHUD.cs`). Elmas başına yaklaşık 33 can.
- Görev 1: ıslak koridordaki kablo saniyede 5 can götürür ama öldürmez (öğretici bölüm). Güney yarısından hasarsız geçilir (`HasarBolgesi.cs`).
- Görev 4: çarpan drone 8 can götürür, çarpmalar arası en az 1 sn (`FlockManager`, `hitDistance`, `hitDamage`).
- Can sıfırlanırsa görev kayıt noktasından tam canla başlar. Yakalanma ve süre dolması canı değiştirmez.
- Elmas çalınması (−33) Görev 5 ile eklenecek.

## Görev 2 değişiklikleri

- Drone'un kovalama hızı 5 → 7 (oyuncunun koşması 6,5): açıkta koşarak kurtulunmuyor, görüş hattını kesmek gerekiyor.
- Kayıt noktası galeriden koridora alındı; bekleyen oyuncu yakalanmıyor.

## Eksikler

- Tehdit listesi (Y-08), bulanık mantık (Y-15, Y-16). Ağaçta bunlara bağlı "Müdahale" dalı yok.
- Görev 5: usta hırsızın sahnedeki hali. GOAP planlayıcısı hazır.
- Sürü ölçümleri (G-14), YZ mimari diyagramı (Y-12).
- Süreler, mesafeler ve "10 drone'dan 8'i" koşulu öneridir; hepsi Inspector'dan değişir.
