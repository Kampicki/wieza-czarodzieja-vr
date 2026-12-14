# 🔮 Wieża Czarodzieja (VR)

Gra VR w Unity: stoisz na szczycie magicznej wieży o zachodzie słońca, a z lasu nadciągają fale goblinów.
Ładujesz kule ognia w dłoniach, rzucasz je ruchem ręki i pijesz mikstury, żeby wieża przetrwała jak najdłużej.

![Widok z wieży](Docs/screenshot_gracz.png)
![Wieża i gobliny](Docs/screenshot_wieza.png)

## Sterowanie

| Akcja | Kontroler |
|---|---|
| Ładowanie kuli ognia | **Spust (trigger)**: trzymaj, kula rośnie do ~1 s |
| Rzut | **Puść spust**: zamach ręką = mocniejszy i dalszy rzut, bez zamachu kula leci tam, gdzie celujesz |
| Czym rzucasz | Prawa ręka: czubek różdżki, lewa ręka: dłoń |
| Mikstury | **Grip** na miksturze na stole, potem przyłóż ją do ust |
| Obrót | Gałka (snap turn) |
| Start / restart | Dotknij różdżką fioletowej kuli albo trafiaj w nią kulą ognia |

- 🔴 **Czerwona mikstura**: +35 HP dla wieży
- 🔵 **Niebieska mikstura**: pełna mana
- Mikstury odnawiają się po kilkunastu sekundach. Upuszczone wracają same na stół.
- Kilka goblinów jednym wybuchem daje **COMBO** i bonusowe punkty. Co 3. fala przychodzą **brutale** (duzi, w hełmach, mocno biją).

## Wymagania

- **Unity 6000.6.10f1** (Unity Hub), z modułem *Windows Build Support*
- Gogle **PC VR przez OpenXR**:
  - **Meta Quest** (2/3/Pro) przez **Quest Link** (kabel) albo **Air Link**. W aplikacji *Meta Quest Link* na PC: *Ustawienia → Ogólne → OpenXR Runtime → ustaw Meta Quest Link jako aktywny*.
  - albo dowolne gogle przez **SteamVR** (Index, Vive itd.)
- **Bez gogli** gra sama odpala **XR Interaction Simulator** (mysz i klawiatura), więc da się ją sprawdzić na zwykłym komputerze.

## Jak odpalić (np. na szkolnym komputerze)

```powershell
git clone <adres-repo>
```

1. Unity Hub → **Add → Add project from disk** → wybierz folder repo.
2. Otwórz scenę `Assets/Scenes/WizardTower.unity`.
3. Załóż gogle i podłącz je (Link / SteamVR), potem kliknij **Play**.
4. Zamiast Play możesz zbudować grę: menu **Wieża → Zbuduj .exe (Windows)**. Plik wyląduje w `Build/WiezaCzarodzieja.exe`.

Po `git pull` zmiany wchodzą same, bo Unity przeimportuje pliki.

## Jak to jest zrobione

Wszystko jest generowane skryptami, więc łatwo to zmieniać:

| Co | Gdzie |
|---|---|
| Modele 3D (lowpoly) | `Blender/build_models.py` generuje 17 modeli i eksportuje je do `Assets/Models/*.fbx`, plus `Blender/Models.blend` do podglądu i edycji |
| Scena, materiały, efekty cząsteczkowe, URP, OpenXR | `Assets/Editor/WizardTowerBuilder.cs` (menu **Wieża → Zbuduj wszystko**) |
| Logika gry | `Assets/Scripts/` |
| Dźwięki | syntezowane w kodzie (`Sfx.cs`), zero plików audio |
| Test automatyczny | `Assets/Tests/GameplaySmokeTest.cs` (Window → General → Test Runner → PlayMode) |

### Przebudowanie modeli z Blendera

```powershell
blender --background --python Blender/build_models.py -- Assets/Models
```

Potem w Unity: **Wieża → Zbuduj wszystko**.

### Skrypty gry

- `GameManager`: stan gry, HP wieży, mana, punkty, rekord (zapisywany w PlayerPrefs)
- `WaveSpawner`: fale goblinów idące trzema ścieżkami z obozów
- `Goblin`: chodzenie, atak maczugą, animacja proceduralna (części ciała z Blendera to osobne obiekty), ragdoll po śmierci
- `SpellHand`: ładowanie i rzut kulą ognia, prędkość ręki, wspomaganie celowania, wibracje
- `Fireball`: lot z lekką grawitacją i naprowadzaniem, wybuch obszarowy, combo
- `Potion`: łapanie (XR Interaction Toolkit), picie przy ustach, respawn
- `HudBoard`: tablica na wieży i duże napisy nad polem bitwy
- `StartOrb`: magiczna kula startowa
- `XRSimulatorLauncher`: symulator, kiedy nie ma gogli

## Technologia

Unity 6 · URP (Forward+, bloom, ACES) · XR Interaction Toolkit 3.7 · OpenXR 1.18 · Input System · Blender 5.3
