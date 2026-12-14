# 🔮 Wieża Czarodzieja (VR + PC)

Gra w Unity: stoisz na szczycie magicznej wieży o zachodzie słońca, a z lasu nadciągają fale goblinów i ciskają w mury kamieniami.
Ładujesz kule ognia, rzucasz je we wrogów i pijesz mikstury, żeby wieża przetrwała jak najdłużej.

Grać można **w goglach VR** albo **na zwykłym komputerze** (mysz + klawiatura). Gra sama wykrywa, czy gogle są podłączone.

![Menu główne](Docs/pc_menu.png)
![Rozgrywka](Docs/pc_gra.png)

| | |
|---|---|
| ![Wieża i gobliny](Docs/screenshot_wieza.png) | ![Pauza](Docs/pc_pauza.png) |
| ![Jak grać](Docs/pc_jak_grac.png) | ![Koniec gry](Docs/pc_koniec.png) |

## Sterowanie

### Komputer (mysz + klawiatura)

| Akcja | Klawisz |
|---|---|
| Rozglądanie się / celowanie | **Mysz** |
| Ładowanie kuli ognia | **LPM** przytrzymaj (pierścień wokół celownika pokazuje moc) |
| Rzut | **Puść LPM**: kula leci w celownik, dłużej ładowana = większy wybuch |
| Chodzenie po szczycie wieży | **WASD** (podejdź do blanki, żeby zobaczyć gobliny pod murem) |
| Czerwona mikstura (+35 HP wieży) | **Q** |
| Niebieska mikstura (pełna mana) | **E** |
| Pauza | **ESC** |

Czerwone znaczniki nad głowami pokazują gobliny, pomarańczowe pokazują brutali.

### Gogle VR

| Akcja | Kontroler |
|---|---|
| Ładowanie kuli ognia | **Spust**: trzymaj, kula rośnie do ~1 s |
| Rzut | **Puść spust**: zamach ręką = mocniejszy i dalszy rzut |
| Czym rzucasz | Prawa ręka: czubek różdżki, lewa ręka: dłoń |
| Mikstury | **Grip** na miksturze na stole, potem przyłóż ją do ust |
| Obrót | Gałka (snap turn) |
| Start / restart | Dotknij różdżką fioletowej kuli albo trafiaj w nią kulą ognia |

**Zasady**
- Gobliny idą trzema ścieżkami z obozów w lesie. Zatrzymują się kilkanaście metrów od wieży i rzucają w nią kamieniami.
- Co 3. fala przychodzą **brutale**: więksi, w hełmach i mocniej rzucają.
- Kilka goblinów jednym wybuchem daje **COMBO** i bonusowe punkty. Każda odparta fala to dodatkowe punkty.
- Mikstury odnawiają się po kilkunastu sekundach. Rekord zapisuje się na komputerze.

## Menu (PC)

- **Menu główne**: Graj, Jak grać, Ustawienia, Wyjdź. W tle kamera krąży wokół wieży.
- **Ustawienia**: czułość myszy, pole widzenia (FOV), głośność, pełny ekran, jakość grafiki (NISKA = szybciej na słabszym sprzęcie).
- **Pauza (ESC)**: wznów, jak grać, ustawienia, menu główne, wyjście. Gra pauzuje się sama, gdy przełączysz okno.
- **Koniec gry**: wynik, fala, pokonane gobliny, czas obrony, rekord. Do wyboru: zagraj ponownie albo menu.

## Wymagania

- **Unity 6000.6.10f1** (Unity Hub), z modułem *Windows Build Support*
- Tryb VR: gogle **PC VR przez OpenXR**:
  - **Meta Quest** (2/3/Pro) przez **Quest Link** (kabel) albo **Air Link**. W aplikacji *Meta Quest Link* na PC: *Ustawienia → Ogólne → OpenXR Runtime → ustaw Meta Quest Link jako aktywny*.
  - albo dowolne gogle przez **SteamVR** (Index, Vive itd.)
- Bez gogli gra startuje w **trybie PC**. Argumenty uruchomienia: `-pc` wymusza tryb PC, `-xrsim` włącza symulator XR (testowanie sterowania VR myszką).

## Jak odpalić (np. na szkolnym komputerze)

```powershell
git clone https://github.com/Kampicki/wieza-czarodzieja-vr.git
```

1. Unity Hub → **Add → Add project from disk** → wybierz folder repo.
2. Otwórz scenę `Assets/Scenes/WizardTower.unity`.
3. Kliknij **Play**. Z podłączonymi goglami (Link / SteamVR) włączy się VR, bez nich tryb PC.
4. Zamiast Play możesz zbudować grę: menu **Wieża → Zbuduj .exe (Windows)**. Plik wyląduje w `Build/WiezaCzarodzieja.exe`.

Po `git pull` zmiany wchodzą same, bo Unity przeimportuje pliki.

## Jak to jest zrobione

Wszystko jest generowane skryptami, więc łatwo to zmieniać:

| Co | Gdzie |
|---|---|
| Modele 3D (lowpoly) | `Blender/build_models.py` generuje 21 modeli (wieża, gobliny, drzewa, trawa, kwiaty, krzaki itd.) do `Assets/Models/*.fbx`, plus `Blender/Models.blend` |
| Scena, materiały, efekty, URP (SSAO, bloom, cienie), OpenXR | `Assets/Editor/WizardTowerBuilder.cs` (menu **Wieża → Zbuduj wszystko**) |
| Interfejs PC (menu, HUD, pauza, ustawienia) | `Assets/Scripts/ScreenUI.cs` + `UiKit.cs`: budowany w kodzie, grafiki UI generowane proceduralnie |
| Logika gry | `Assets/Scripts/` |
| Dźwięki | syntezowane w kodzie (`Sfx.cs`), zero plików audio |
| Font | Inter (SIL Open Font License), `Assets/Fonts` |
| Test automatyczny | `Assets/Tests/GameplaySmokeTest.cs` (Window → General → Test Runner → PlayMode) |
| Zrzuty ekranu | `WiezaCzarodzieja.exe -shots <folder>`: gra sama przechodzi menu, rozgrywkę i pauzę i robi zdjęcia |

### Przebudowanie modeli z Blendera

```powershell
blender --background --python Blender/build_models.py -- Assets/Models
```

Potem w Unity: **Wieża → Zbuduj wszystko**.

### Skrypty gry

- `Platform`: wykrywa gogle, włącza tryb VR albo PC
- `PcPlayer`: sterowanie myszą i klawiaturą, kamera menu, przelot na wieżę, różdżka w kadrze
- `ScreenUI` / `UiKit` / `UIHover` / `UIGradient`: menu, HUD (paski, celownik z ładowaniem, znaczniki wrogów, mikstury), pauza, ustawienia
- `GameManager`: stan gry, HP wieży, mana, punkty, rekord (PlayerPrefs)
- `WaveSpawner`: fale goblinów idące trzema ścieżkami z obozów
- `Goblin` + `ThrownRock`: chodzenie, rzut kamieniem w wieżę, animacja proceduralna, ragdoll po śmierci
- `SpellHand`: ładowanie i rzut kulą ognia (VR: prędkość ręki; PC: celownik z kompensacją opadania), wspomaganie celowania
- `Fireball`: lot z lekką grawitacją i naprowadzaniem, wybuch obszarowy, combo
- `Potion`: łapanie (XR Interaction Toolkit) lub klawisz Q/E, respawn
- `Vegetation`: rozsiewa ~5700 kępek trawy, kwiatów i krzaków przy starcie i łączy je w kilka dużych siatek
- `HudBoard`: tablica na wieży i duże napisy w świecie (VR)

## Technologia

Unity 6 · URP (Forward+, SSAO, bloom, ACES, DoF w pauzie) · XR Interaction Toolkit 3.7 · OpenXR 1.18 · Input System · uGUI · Blender 5.3
