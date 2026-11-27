# Mr Prepper Cooler 0.1.0

Osobny dodatek do BepInEx 5: domyślnie **30 FPS**, oszczędzanie po Alt+Tab, opcjonalne lżejsze efekty. Działa obok MrPrepperPlus i nie wymaga włączania cheatów.

## Instalacja

1. Zamknij grę. BepInEx 5 powinien już być zainstalowany.
2. Wypakuj `MrPrepperCooler_0.1.0` obok pliku EXE gry.
3. Uruchom `INSTALUJ.cmd` albo skopiuj `build\MrPrepperCooler.dll` do `BepInEx\plugins`.
4. Uruchom grę. Dodatek zaczyna włączony z limitem 30 FPS.

**F6** włącza/wyłącza dodatek. **Ctrl+F6** przełącza profile. Przez kilka sekund wyświetlany jest napis ze stanem; nie ma dodatkowego klikalnego okna. Odinstalowanie: przy zamkniętej grze usuń tylko `BepInEx\plugins\MrPrepperCooler.dll`.

## Profile

| Profil | Działanie |
| --- | --- |
| 0 — tylko limit, domyślny | Jakość obrazu pozostaje bez zmian. Limit 30 FPS i oszczędzanie w tle. |
| 1 — laptop | Zasięg cieni maks. 40, rozdzielczość cieni maks. Medium, maks. 2 światła pikselowe. Wyłączone sondy odbić czasu rzeczywistego, SSAO/AO, odbicia ekranowe i motion blur. |
| 2 — ciszej | Cienie maks. 20 / Low, maks. 1 światło pikselowe. Dodatkowo wyłącza głębię ostrości, dodatkowe AA, AA postprocess, ziarno i bloom. |

Profile zachowują ustawienia już niższe od ich limitów. Po wyłączeniu lub powrocie do profilu 0 przywracają własne zmiany, bez nadpisywania wykrytych późniejszych zmian z innego źródła. Ustawienia jakości zapisane przez grę i rozdzielczość nie są edytowane. Zmiana ustawień w menu gry ponownie ustala bazę do przywrócenia.

## VSync i tło

Przy 60 Hz dodatek wybiera VSync co drugi obrót ekranu, przy 120 Hz — co czwarty: około 30 FPS. Obsługiwane są dzielniki 1–4, z tolerancją 2,5% dla rzeczywistej częstotliwości. Jeśli ekran nie pozwala uzyskać okolic 30 FPS tym sposobem (np. 144 Hz), dodatek wyłącza VSync i używa programowego limitu. Stan pokazuje zastosowaną metodę.

Domyślnie `PauseInBackground = true` pozwala Unity zatrzymać pracę po utracie aktywności okna. Ustawiany jest też limit 5 FPS w tle na wypadek, gdy aplikacja nadal wykonuje klatki. Po powrocie limit wraca do 30. Można wyłączyć pauzowanie w konfiguracji i pozostawić 5 FPS. Dodatek nie zmienia `timeScale` ani ustawień fizyki.

Gra ma własne zapisy FPS/VSync, dlatego dodatek pilnuje limitu w LateUpdate i na rozpoznanej rewizji podmienia działanie jej FrameRateLimiter. Domyślny limit nie gwarantuje konkretnej temperatury: zależy ona też od sprzętu, obciążenia symulacji i chłodzenia. Nie wykonano pomiarów temperatury ani wydajności na Twoim laptopie.

## Konfiguracja

Po pierwszym uruchomieniu: `BepInEx\config\local.mrprepper.cooler.cfg` (edytuj przy wyłączonej grze).

| Klucz | Domyślnie | Zakres |
| --- | --- | --- |
| Enabled | true | F6 przełącza i zapisuje |
| TargetFPS | 30 | 15–120 |
| PreferVSync | true | VSync, gdy dzielnik daje żądany FPS |
| PauseInBackground | true | Pauza Unity po Alt+Tab |
| BackgroundFPS | 5 | 1–15 |
| GraphicsProfile | 0 | 0, 1, 2; Ctrl+F6 przełącza |
| ToggleKey | F6 | Klawisz i jego wariant z Ctrl |

## Zgodność i sprawdzenia

Gotowy plugin oraz instalator oparto na przesłanym Assembly-CSharp.dll:
`6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15`.
Instalator sprawdza hash. W samej DLL hooki gry są ograniczone do tej rewizji; ogólny limit Unity ma osobną ścieżkę awaryjną. Szczegóły wykrywania są w `BepInEx\LogOutput.log`.

Przeszły: kompilacja C# 5 na bibliotekach Mono/Unity/BepInEx/Harmony gry, 17 testów zachowania na atrapach oraz 25 kontroli rzeczywistych interfejsów. Nie uruchamiano gry w Windows ani rzeczywistych detourów Harmony. Źródła i raporty są w paczce, bibliotek gry nie dołączono.

Testy: `dotnet run --project tests/Tests.csproj` (.NET SDK 8). Kompilacja źródeł na Windows: `Build.ps1 -GamePath "D:\Games\Mr. Prepper"`; `-BuildOnly` pomija instalację.

Dokumentacja Unity 2019.4: [VSync](https://docs.unity3d.com/2019.4/Documentation/ScriptReference/QualitySettings-vSyncCount.html), [praca w tle](https://docs.unity3d.com/2019.4/Documentation/ScriptReference/Application-runInBackground.html).
