# 🏹 Wieża Łucznika (VR + PC)

Gra w Unity: stoisz z łukiem na wieży bramnej zamku o zachodzie słońca, a z jaskiń w górach krętymi ścieżkami nadciągają fale goblinów, które ciskają w mury kamieniami. Na początku jest jedna jaskinia - po każdym pokonanym bossie z ziemi wynurza się kolejna, aż do czterech.
Naciągasz cięciwę, strzelasz łukiem po balistycznym torze, za gobliny zdobywasz **doświadczenie** (nowy poziom = darmowe ulepszenie) i **monety**, które po fali wydajesz w **sklepie**. Grasz jedną z **trzech postaci** z innym łukiem - kolejne odblokowujesz w grze. Cel: przetrwać **30 fal** i pokonać czterech różnych bossów.

Grać można **w goglach VR** (jedną ręką trzymasz łuk, drugą naciągasz cięciwę) albo **na zwykłym komputerze** (mysz + klawiatura). Gra sama wykrywa, czy gogle są podłączone.

> Repo i plik `.exe` nazywają się jeszcze `wieza-czarodzieja` / `WiezaCzarodzieja` - tak zaczynał się projekt.

![Rozgrywka](Docs/pc_gra.png)

| | |
|---|---|
| ![Menu główne](Docs/pc_menu.png) | ![Samouczek](Docs/pc_samouczek.png) |
| ![Wybór postaci](Docs/pc_postacie.png) | ![Sklep między falami](Docs/pc_sklep.png) |
| ![Koniec gry](Docs/pc_koniec.png) | ![Jak grać](Docs/pc_jak_grac.png) |
| ![Zamek](Docs/pc_zamek.png) | ![Jaskinia goblinów](Docs/pc_jaskinia.png) |
| ![Nowa jaskinia wynurza się z ziemi](Docs/pc_nowa_jaskinia.png) | ![Nowi wrogowie i bossowie](Docs/pc_wrogowie.png) |
| ![Wspinacz na drabinie](Docs/pc_wspinacz.png) | |

**Widok z gogli VR**

| | |
|---|---|
| ![Naciągnięty łuk w VR](Docs/vr_luk.png) | ![Sklep w VR](Docs/vr_sklep.png) |
| ![Wybór postaci w VR](Docs/vr_postacie.png) | ![Tablica na wieży](Docs/vr_tablica.png) |
| ![Płonąca wieża](Docs/vr_wieza_plonie.png) | |

## Sterowanie

### Gogle VR

| Akcja | Kontroler |
|---|---|
| Łuk | trzymasz w **lewej ręce** |
| Naciągnij cięciwę | prawą ręką sięgnij do cięciwy (poczujesz lekkie drgnięcie) i **przytrzymaj spust** (albo grip) |
| Strzał | odciągnij rękę do siebie i **puść** - im mocniej naciągniesz, tym szybciej i dalej leci strzała |
| Anuluj strzał | puść, zanim naciągniesz, albo odsuń rękę daleko od łuku |
| Obrót | prawa gałka (snap turn) |
| Wybór postaci | w menu dotknij jednej z trzech kart po lewej |
| Start / restart | dotknij fioletowej kuli albo ją zestrzel |
| Sklep po fali | dotknij karty, żeby kupić (albo ją zestrzel); niżej przyciski **LOSUJ** i **NASTĘPNA FALA** |
| Pauza | **MENU** (lewy kontroler), w pauzie **B** = menu główne |
| Pomiń samouczek | **B** albo **Y** |

Kto gra na siedząco, dostaje automatycznie podniesiony widok, żeby widzieć ponad murem.

### Komputer (mysz + klawiatura)

| Akcja | Klawisz |
|---|---|
| Rozglądanie się / celowanie | **Mysz** |
| Naciągnij łuk | **LPM** przytrzymaj - linia pokazuje tor lotu strzały (celownika nie ma) |
| Strzał | **puść LPM** - strzała leci po pokazanym torze |
| Chodzenie po szczycie wieży | **WASD** |
| Wybór postaci | **GRAJ** → klik w kartę albo **1 / 2 / 3**, **ENTER** = start |
| Sklep po fali | klik w kartę albo **1 / 2 / 3** (wybór za poziom albo zakup), **4** = naprawa wieży, **R** = losuj ponownie, **SPACJA** = następna fala |
| Pauza | **ESC** |
| Pomiń samouczek | **TAB** |

## Zasady

- Przy pierwszej grze odpala się krótki **samouczek** (strzał, trzy gobliny do zestrzelenia, skąd idą wrogowie). Można go powtórzyć z ekranu *Jak grać*.
- Gra ma **30 fal**. Gobliny wychodzą z **jaskiń** i idą do wieży **krętymi ścieżkami** (ok. 65 m). Na starcie otwarta jest **jedna jaskinia**; po każdym bossie (fale 8, 15 i 22) ziemia drży i **wynurza się kolejna** - z nową ścieżką do wieży, więc pod koniec atakują z czterech stron. Przed wylotem otwartej jaskini świeci czerwony słup światła, świecą też ścieżki, którymi idzie fala, a strzałki przy krawędzi ekranu (PC) pokazują wrogów poza kadrem.
- Każda fala ma swój motyw (np. *Tarczownicy*, *Zwiadowcy*, *Wspinacze*), a nowy rodzaj wroga gra przedstawia przy pierwszym spotkaniu.
- Strzał w **głowę** = podwójne obrażenia. Kilka goblinów jedną strzałą / wybuchem = **COMBO**.
- Wrogowie dochodzą stopniowo - patrz tabela niżej. Bossowie mają pasek życia z imieniem. Katapulta i Ognisty Duch nie sięgają wylotów jaskiń - wrogowie muszą najpierw podejść.
- Wieża nie ma paska HP - jej stan widać **po niej samej**: uszkodzona zaczyna się palić i dymić, a gra ostrzega „Wieża słabnie!”.
- Za każdego goblina rośnie **pasek doświadczenia** u góry ekranu (więcej XP za trudniejszych wrogów i bossów). **Nowy poziom = 1 darmowe ulepszenie** do wybrania po fali (1 z 3 kart); każdy kolejny poziom wymaga więcej XP, więc ulepszeń przybywa powoli (ok. 4 do fali 8, ok. 16 do końca gry).
- Karty mają **rzadkość**: zwykłe, rzadkie i **epickie** (Salwa, Łańcuch Piorunów, Wybuchowe Groty, Katapulta, Ognisty Duch). Epickie trafiają się rzadko, z wyższym poziomem trochę częściej.
- Za gobliny wpadają też **monety** (premia za combo, przetrwaną falę i bossa). Po każdej fali otwiera się **sklep**: wybór za nowy poziom, **dokupienie karty** za monety (200, każda następna 2× droższa), **naprawa wieży** (+30 HP, drożeje z falami), **losowanie** nowej oferty i przycisk *Następna fala*. Ulepszenia: Ostre Groty, Wybuchowe Groty, Szybki Naciąg, Przebicie, Sokole Oko, Kamienne Mury, Salwa, Łańcuch Piorunów, Ogniste Strzały, Lodowe Strzały, Katapulta, Szczęśliwy Strzał, Wampiryzm, Ognisty Duch.
- Strzała leci **łukiem** (grawitacja) i zostawia wyraźną smugę w kolorze postaci (albo magii z ulepszeń). Zamiast celownika przy naciąganiu widać **tor lotu** (PC i VR): linia kończy się tam, gdzie wbije się strzała, i uwzględnia naciąg, postać oraz ulepszenia. Do idących goblinów i tak trzeba mierzyć z wyprzedzeniem. Słabo naciągnięty łuk wyrzuca strzałę wyraźnym łukiem, pełny naciąg = szybki, płaski strzał. Elfka strzela najbardziej płasko, strzały Krasnoluda opadają najmocniej.

### Postacie

| Postać | Łuk | Cecha | Jak odblokować |
|---|---|---|---|
| **Łowca** | Łuk myśliwski - zrównoważony | +25% monet | od początku |
| **Elfka** | Długi łuk elfów - szybki naciąg, płaski tor, słabsze strzały | każda strzała przebija 1 goblina | przetrwaj 3 fale |
| **Krasnolud** | Ciężki łuk bojowy - wolny naciąg, mocno opada, ogromne obrażenia | strzały wybuchają przy trafieniu | pokonaj Wodza Ogrów (fala 8) |

### Wrogowie

| Wróg | Od fali | Co robi |
|---|---|---|
| **Goblin** | 1 | rzuca kamieniami spod murów |
| **Bombowiec** | 2 | biegnie pod mur i wybucha - zestrzel go wcześniej |
| **Zwiadowca** | 3 | szybki, biegnie zygzakiem |
| **Brutal** | 4 | duży i wytrzymały, rzuca ciężkimi kamieniami |
| **Tarczownik** | 6 | tarcza zatrzymuje strzały (pęka po 3 trafieniach) - celuj w głowę nad nią |
| **Szaman** | 10 | stoi z tyłu i co kilka sekund leczy gobliny wokół siebie |
| **Wspinacz** | 12 | stawia drabinę pod wieżą i się po niej wspina - zdejmij go, zanim wejdzie na górę |
| **Łucznik** | 17 | zatrzymuje się daleko i strzela płonącymi strzałami |

| Boss | Fala | Moc |
|---|---|---|
| **Wódz Ogrów** | 8 | ogromny, rzuca głazami |
| **Arcyszaman** | 15 | teleportuje się do przodu, wzywa zwiadowców, leczy |
| **Kamienny Troll** | 22 | kamienna skóra - w tułów tylko 40% obrażeń, w głowę pełne; poniżej 40% życia wpada w szał |
| **Król Goblinów** | 30 | przy 2/3 i 1/3 życia osłania się złotą tarczą i wzywa brutali i bombowce; po nim - **zwycięstwo** |

Rekord fal i wybrana postać zapisują się między uruchomieniami gry.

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
| Teren (łąka, wzgórza, klif, udeptane kręte ścieżki) | `Assets/Scripts/IslandTerrain.cs` + `GoblinPaths.cs`: siatka generowana w kodzie przy starcie |
| Scena, materiały, efekty, nowi wrogowie (przemalowane modele + tarcza, drabina, kostur, korona), URP (SSAO, bloom, cienie), OpenXR, rig VR | `Assets/Editor/WizardTowerBuilder.cs` (menu **Wieża → Zbuduj wszystko**) |
| Interfejs PC (menu, HUD, wybór postaci, sklep, samouczek, pauza, ustawienia) | `Assets/Scripts/ScreenUI.cs` + `UiKit.cs`: budowany w kodzie, grafiki UI generowane proceduralnie |
| Logika gry | `Assets/Scripts/` |
| Testy automatyczne (PlayMode) | `Assets/Tests/GameplaySmokeTest.cs` (pętla gry), `Assets/Tests/VrControlsTest.cs` (VR bez gogli: start dotykiem, naciąg, strzał, anulowanie, zakup w sklepie, pauza), `Assets/Tests/TrajectoryTest.cs` (strzała trafia tam, gdzie kończy się tor lotu), `Assets/Tests/WavesAndEnemiesTest.cs` (30 fal i bossowie, kręta ścieżka, wynurzanie jaskini, tarcza, leczenie, pancerz trolla, tarcza króla, wspinacz) - *Window → General → Test Runner* |

### Przebudowanie modeli z Blendera

```powershell
blender --background --python Blender/build_models.py -- Assets/Models
```

Potem w Unity: **Wieża → Zbuduj wszystko**.

### Skrypty gry

- `Platform`: wykrywa gogle, włącza tryb VR albo PC
- `Bow` / `Arrow`: łuk (VR: chwyt cięciwy drugą ręką, naciąg, łuk ustawia się w linii strzały; PC: strzał w środek ekranu), lot strzały, trafienia w głowę, wbijanie się, efekty ulepszeń
- `ArrowTrajectory`: tor lotu strzały widoczny przy naciąganiu (VR i PC), liczony tym samym modelem lotu co strzała (`Arrow.Predict`)
- `VrControls`: przyciski gogli (pauza, pominięcie samouczka), automatyczna wysokość dla grających na siedząco
- `PcPlayer`: sterowanie myszą i klawiaturą, kamera menu, przelot na wieżę, łuk w kadrze
- `ScreenUI` / `UiKit` / `UIHover` / `UIGradient`: menu, HUD, samouczek, strzałki do wrogów, pauza, ustawienia
- `Tutorial`: samouczek przed pierwszą falą (PC i VR)
- `GameManager`: stan gry, wieża, monety, sklep, rekord fal (PlayerPrefs)
- `Heroes`: trzy postacie z różnymi łukami (statystyki, wygląd łuku, odblokowanie)
- `TowerFire`: ogień i dym na uszkodzonej wieży zamiast paska HP
- `WaveDefs`: plan 30 fal (motywy, kolejność nowych wrogów, bossowie, rosnąca trudność)
- `WaveSpawner` / `PathMarkers`: fale goblinów z otwartych jaskiń, świecące słupy i strzałki wzdłuż krętych ścieżek
- `GoblinPaths` / `Caves` / `CaveGate` / `IslandTerrain`: kręte ścieżki, jaskinie wynurzające się z ziemi po bossach, teren z odsłanianą ścieżką
- `Goblin` + `ThrownRock` + `ShieldBlock`: marsz po ścieżce, rzut kamieniem w wieżę, moce (leczenie, wspinaczka, teleport, przywołanie, szał, tarcza króla), tarcza tarczownika, animacja proceduralna, ragdoll po śmierci
- `Upgrades` / `UpgradeEffects`: ulepszenia, ceny i ich efekty
- `VrShop` / `ShopButton` / `VrHeroPanel`: sklep i wybór postaci w VR (karty do dotknięcia albo zestrzelenia)
- `UiCards`: karty ulepszeń i postaci (PC i VR)
- `Vegetation`: rozsiewa ~5700 kępek trawy, kwiatów i krzaków przy starcie i łączy je w kilka dużych siatek
- `HudBoard`: tablica na wieży i duże napisy w świecie (VR)

## Zasoby i licencje

- Dźwięki i muzyka: zasoby **CC0** (domena publiczna) z [OpenGameArt.org](https://opengameart.org), w tym dźwięki łuku z paczki [Medieval sound effects - Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) (Ben Jaszczak & Brian Nelson) i dźwięki trafień z paczki *100 CC0 SFX*
- Czcionki: [Inter](Assets/Fonts/LICENSE-Inter.txt) i [Cinzel](Assets/Fonts/LICENSE-Cinzel.txt) (SIL Open Font License)
- Modele: własne, generowane skryptem Blendera

## Technologia

Unity 6 · URP (Forward+, SSAO, bloom, ACES, DoF w pauzie) · XR Interaction Toolkit 3.7 · OpenXR · Input System · uGUI · Blender
