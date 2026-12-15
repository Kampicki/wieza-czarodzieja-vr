# 🏹 Wieża Łucznika (VR + PC)

Gra w Unity: stoisz z łukiem na wieży bramnej zamku o zachodzie słońca, a z jaskiń w górach wychodzą fale goblinów, które ciskają w mury kamieniami. Między ścieżkami stoją ich obozy oblężnicze z katapultami.
Naciągasz cięciwę, strzelasz, a po każdej fali wybierasz ulepszenie. Wieża ma przetrwać jak najdłużej.

Grać można **w goglach VR** (jedną ręką trzymasz łuk, drugą naciągasz cięciwę) albo **na zwykłym komputerze** (mysz + klawiatura). Gra sama wykrywa, czy gogle są podłączone.

> Repo i plik `.exe` nazywają się jeszcze `wieza-czarodzieja` / `WiezaCzarodzieja` - tak zaczynał się projekt.

![Rozgrywka](Docs/pc_gra.png)

| | |
|---|---|
| ![Menu główne](Docs/pc_menu.png) | ![Samouczek](Docs/pc_samouczek.png) |
| ![Ulepszenia](Docs/pc_ulepszenia.png) | ![Koniec gry](Docs/pc_koniec.png) |
| ![Zamek](Docs/pc_zamek.png) | ![Jaskinia goblinów](Docs/pc_jaskinia.png) |

**Widok z gogli VR**

| | |
|---|---|
| ![Naciągnięty łuk w VR](Docs/vr_luk.png) | ![Karty ulepszeń w VR](Docs/vr_ulepszenia.png) |
| ![Tablica na wieży](Docs/vr_tablica.png) | ![Płonąca wieża](Docs/vr_wieza_plonie.png) |

## Sterowanie

### Gogle VR

| Akcja | Kontroler |
|---|---|
| Łuk | trzymasz w **lewej ręce** |
| Naciągnij cięciwę | prawą ręką sięgnij do cięciwy (poczujesz lekkie drgnięcie) i **przytrzymaj spust** (albo grip) |
| Strzał | odciągnij rękę do siebie i **puść** - im mocniej naciągniesz, tym szybciej i dalej leci strzała |
| Anuluj strzał | puść, zanim naciągniesz, albo odsuń rękę daleko od łuku |
| Obrót | prawa gałka (snap turn) |
| Start / restart | dotknij fioletowej kuli albo ją zestrzel |
| Ulepszenie po fali | dotknij jednej z trzech kart albo ją zestrzel |
| Pauza | **MENU** (lewy kontroler), w pauzie **B** = menu główne |
| Pomiń samouczek | **B** albo **Y** |

Kto gra na siedząco, dostaje automatycznie podniesiony widok, żeby widzieć ponad murem.

### Komputer (mysz + klawiatura)

| Akcja | Klawisz |
|---|---|
| Rozglądanie się / celowanie | **Mysz** |
| Naciągnij łuk | **LPM** przytrzymaj (pierścień wokół celownika pokazuje naciąg) |
| Strzał | **puść LPM** - strzała leci w celownik |
| Chodzenie po szczycie wieży | **WASD** |
| Ulepszenie po fali | klik w kartę albo **1 / 2 / 3** |
| Pauza | **ESC** |
| Pomiń samouczek | **TAB** |

## Zasady

- Przy pierwszej grze odpala się krótki **samouczek** (strzał, trzy gobliny do zestrzelenia, skąd idą wrogowie). Można go powtórzyć z ekranu *Jak grać*.
- Gobliny wychodzą z **jaskiń** na końcu trzech ścieżek; przed wylotem jaskini, z której idzie atak, świeci czerwony słup światła. Przed falą świecą ścieżki, którymi przyjdzie, a strzałki przy krawędzi ekranu (PC) pokazują wrogów poza kadrem.
- Strzał w **głowę** = podwójne obrażenia. Kilka goblinów jedną strzałą / wybuchem = **COMBO**.
- Co 3. fala idą **brutale**, od 2. fali **bombowce** (zestrzel je, zanim wybuchną pod murem), co 5. fala **Wódz Ogrów** z paskiem życia.
- Wieża nie ma paska HP - jej stan widać **po niej samej**: uszkodzona zaczyna się palić i dymić, a gra ostrzega „Wieża słabnie!”.
- Po każdej fali jedno z 3 losowych **ulepszeń**: Ostre Groty, Wybuchowe Groty, Szybki Naciąg, Przebicie, Sokole Oko, Kamienne Mury, Salwa, Łańcuch Piorunów, Ogniste Strzały, Lodowe Strzały, Katapulta, Szczęśliwy Strzał, Wampiryzm, Ognisty Duch.

## Wymagania

- **Unity 6000.6.10f1** (Unity Hub), z modułem *Windows Build Support*
- Tryb VR: gogle **PC VR przez OpenXR**:
  - **Meta Quest** (2/3/Pro) przez **Quest Link** (kabel) albo **Air Link**. W aplikacji *Meta Quest Link* na PC: *Ustawienia → Ogólne → OpenXR Runtime → ustaw Meta Quest Link jako aktywny*.
  - albo dowolne gogle przez **SteamVR** (Index, Vive itd.)
- Bez gogli gra startuje w **trybie PC**.

## Jak odpalić (np. na szkolnym komputerze)

```powershell
git clone https://github.com/Kampicki/wieza-czarodzieja-vr.git
```

1. Unity Hub → **Add → Add project from disk** → wybierz folder repo.
2. Otwórz scenę `Assets/Scenes/WizardTower.unity`.
3. Podłącz gogle (Quest Link / Air Link / SteamVR) i kliknij **Play**. Bez gogli włączy się tryb PC.
4. Zamiast Play możesz zbudować grę: menu **Wieża → Zbuduj .exe (Windows)**. Plik wyląduje w `Build/WiezaCzarodzieja.exe`.

**VR - szybka checklista przed pokazem**
- Gogle połączone przez Link/Air Link *zanim* uruchomisz grę, aktywny runtime OpenXR ustawiony na Meta Quest Link (albo SteamVR).
- Jeśli zamiast widoku w goglach pokazało się menu na monitorze, gra nie wykryła gogli - sprawdź runtime OpenXR i uruchom ją ponownie.
- Stań przodem do ścieżek (kula startowa i tablica są przed tobą). Obracać się można prawą gałką.

Argumenty uruchomienia `.exe`:

| Argument | Co robi |
|---|---|
| `-pc` | wymusza tryb PC nawet z goglami |
| `-xrsim` | symulator XR - sterowanie VR myszką i klawiaturą, bez gogli |
| `-shots <folder>` | gra sama przechodzi menu, samouczek, rozgrywkę i pauzę, robi zrzuty ekranu i się zamyka |
| `-vrshots -shots <folder>` | to samo z widoku gogli (ręce ustawiane automatycznie) |

## Jak to jest zrobione

Wszystko jest generowane skryptami, więc łatwo to zmieniać:

| Co | Gdzie |
|---|---|
| Modele 3D (lowpoly): wieża, zamek (mury, baszty, donżon, chaty), jaskinia, obóz goblinów (namioty, palisada, katapulta, sztandary), łuk, strzała, gobliny, drzewa, trawa itd. | `Blender/build_models.py` → `Assets/Models/*.fbx`, plus `Blender/Models.blend` |
| Scena, materiały, efekty, URP (SSAO, bloom, cienie), OpenXR, rig VR | `Assets/Editor/WizardTowerBuilder.cs` (menu **Wieża → Zbuduj wszystko**) |
| Interfejs PC (menu, HUD, samouczek, pauza, ustawienia) | `Assets/Scripts/ScreenUI.cs` + `UiKit.cs`: budowany w kodzie, grafiki UI generowane proceduralnie |
| Logika gry | `Assets/Scripts/` |
| Testy automatyczne (PlayMode) | `Assets/Tests/GameplaySmokeTest.cs` (pętla gry), `Assets/Tests/VrControlsTest.cs` (VR bez gogli: start dotykiem, naciąg, strzał, anulowanie, ulepszenie, pauza) - *Window → General → Test Runner* |

### Przebudowanie modeli z Blendera

```powershell
blender --background --python Blender/build_models.py -- Assets/Models
```

Potem w Unity: **Wieża → Zbuduj wszystko**.

### Skrypty gry

- `Platform`: wykrywa gogle, włącza tryb VR albo PC
- `Bow` / `Arrow`: łuk (VR: chwyt cięciwy drugą ręką, naciąg, łuk ustawia się w linii strzały; PC: celownik z kompensacją opadania), lot strzały, trafienia w głowę, wbijanie się, efekty ulepszeń
- `VrControls`: przyciski gogli (pauza, pominięcie samouczka), automatyczna wysokość dla grających na siedząco
- `PcPlayer`: sterowanie myszą i klawiaturą, kamera menu, przelot na wieżę, łuk w kadrze
- `ScreenUI` / `UiKit` / `UIHover` / `UIGradient`: menu, HUD, samouczek, strzałki do wrogów, pauza, ustawienia
- `Tutorial`: samouczek przed pierwszą falą (PC i VR)
- `GameManager`: stan gry, wieża, punkty, rekord (PlayerPrefs), ulepszenia
- `TowerFire`: ogień i dym na uszkodzonej wieży zamiast paska HP
- `WaveSpawner` / `PathMarkers`: fale goblinów z trzech jaskiń, świecące słupy i strzałki na ścieżkach
- `Goblin` + `ThrownRock`: chodzenie, rzut kamieniem w wieżę, animacja proceduralna, ragdoll po śmierci
- `Upgrades` / `UpgradeEffects` / `UpgradeOrb`: ulepszenia, ich efekty i wybór w VR
- `Vegetation`: rozsiewa ~5700 kępek trawy, kwiatów i krzaków przy starcie i łączy je w kilka dużych siatek
- `HudBoard`: tablica na wieży i duże napisy w świecie (VR)

## Zasoby i licencje

- Dźwięki i muzyka: zasoby **CC0** (domena publiczna) z [OpenGameArt.org](https://opengameart.org), w tym dźwięki łuku z paczki [Medieval sound effects - Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) (Ben Jaszczak & Brian Nelson) i dźwięki trafień z paczki *100 CC0 SFX*
- Czcionki: [Inter](Assets/Fonts/LICENSE-Inter.txt) i [Cinzel](Assets/Fonts/LICENSE-Cinzel.txt) (SIL Open Font License)
- Modele: własne, generowane skryptem Blendera

## Technologia

Unity 6 · URP (Forward+, SSAO, bloom, ACES, DoF w pauzie) · XR Interaction Toolkit 3.7 · OpenXR · Input System · uGUI · Blender
