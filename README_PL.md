# MrPrepperPlus 0.6.6 — gotowa DLL + źródła PL/EN

Aktualizacja przygotowana na podstawie przesłanego `Managed(1).rar`. Pakiet zawiera skompilowany plugin, źródła, instalator i wyniki sprawdzeń. Biblioteki gry nie są dołączone.

## Nowości 0.6.6 — skok do dnia i zapis bez spania

Nowa zakładka **Skok do dnia** jest dostępna w menu **F7**. Wpisz miesiąc i dzień lub wybierz dzień na siatce 1–30, ustaw godzinę i minutę, a następnie kliknij **Przygotuj skok → SKOCZ DO TEGO DNIA**. Podgląd pokazuje pełną datę i numer dnia gry. Przyciski **−1 dzień / +1 dzień / +7 dni** zmieniają wybrany cel. Możesz skakać w przód i wstecz.

Miesiące mają 30 dni. Numeracja odpowiada kalendarzowi gry: dzień 1 miesiąca 1 to pierwszy dzień, a godziny **00:00–02:59 należą jeszcze do poprzedniego dnia kalendarza**. Zakres: miesiące 1–1000, dni 1–30, godziny 0–23, minuty 0–59. Menu ma teraz dwa rzędy zakładek, żeby mieściło się w mniejszym oknie.

To bezpośrednia zmiana daty i godziny, bez symulowania każdej pominiętej minuty. **Zaległe wizyty i zdarzenia mogą uruchomić się po wznowieniu czasu. Cofnięcie daty nie cofa ukończonych zadań, zawartości plecaka ani już rozegranych wydarzeń.** Nie jest to zamiennik wczytywania starszego zapisu. Turbo i wybrana pauza pozostają bez zmian. Zegar, światło i bieżąca strona kalendarza są odświeżane od razu. Przed skokiem warto użyć przycisku zapisu.

**ZAPISZ TERAZ — bieżący slot, bez spania** jest w zakładkach **Skok do dnia** oraz **Czas / profile**. Zbiera bieżący postęp i zapisuje aktywny slot z obsługą zapisu w trakcie dnia. Nie uruchamia snu ani przejścia do nowego dnia. Poprzedni plik slotu jest kopiowany do `BepInEx/MrPrepperPlusManualSaveBackups/<data-id>/`, zanim gra go nadpisze; jeśli kopia nie może powstać, zapis jest zatrzymany. Natywne kopie gry nadal są tworzone. Błąd zapisu jest pokazywany zamiast komunikatu o powodzeniu.

Obie akcje czekają na zakończenie pracy/craftingu, dialogu, snu, kontroli, ładowania, innego zapisu i operacji na przedmiotach. Nie są dostępne w sekwencjach korzystających z osobnego czasu fabularnego. Zamknij otwarte okna gry i upewnij się, że postać ma sterowanie. Przygotowany skok wygasa po 20 sekundach; zmiana celu, wczytanej gry lub lokacji unieważnia go. **F12 anuluje przygotowany skok**, ale nie cofa zastosowanej daty ani wykonanego zapisu. Akcje nie odtwarzają się automatycznie po uruchomieniu gry.


## Funkcje z 0.6.5 — Unstuck i ponowne wejście do lokacji

W zakładce **Trainer**, na samej górze, jest sekcja **Pomoc po zablokowanym dialogu**.

1. **UNSTUCK po dialogu — odblokuj sterowanie** domyka przejściowy stan rozmowy, usuwa pozostawione blokady postaci/kamery oraz trybu fabularnego. Zatrzymuje timer rozmowy i jej stare callbacki UI, żeby nie zablokowały ponownie postaci. Nie wywołuje procedury nagród ani oznaczania pominiętych kwestii jako przeczytanych. Bieżące prace budowy/craftingu zachowują swoje odliczanie, a wybrane turbo lub pauza pozostają wybrane.
2. Jeśli to nie pomaga, **Przygotuj ponowne wejście do bieżącej lokacji**, a potem **POTWIERDŹ ponowne wejście**. Zbierany jest aktualny stan gry w pamięci i przeładowywana jest dokładnie ta osobna scena lokacji. Główna scena z plecakiem i postępem pozostaje. Postać trafia do punktu wejścia, a obiekty/wrogowie lokacji mogą odtworzyć się tak jak przy zwykłym wejściu.

To nie jest wczytywanie wcześniejszego zapisu. Ta funkcja nie korzysta z LoadGame, QuickLoad ani ReloadScene; nie wywołuje SaveFile. Używa bieżącego stanu w pamięci i natywnego przejścia do lokacji. Nie tworzy nowego slotu ani nie przywraca starszych plików. Nie odtwarza dokładnej pozycji każdego obiektu w świecie.

Ponowne wejście jest dostępne na osobnej lokacji, przy dokładnie jednej doładowanej scenie. **W domu dostępny jest Unstuck**, a przejście jest odrzucane zamiast wczytania starego save'a. Opcja czeka na zakończenie operacji na przedmiotach/pracy i nie uruchamia drugiego ładowania w trakcie pierwszego. Zmiana lokacji, wznowienie rozmowy albo F12 przed rozpoczęciem przejścia anuluje oczekujące ponowne wejście.

Są to akcje jednorazowe, nie są automatycznie powtarzane po uruchomieniu gry. Korzystaj po faktycznie zablokowanym dialogu; awaryjne domknięcie nie zastępuje odgrywania treści rozmowy ani nie naprawia dowolnego błędu skryptu zadania. Nową wersję trzeba sprawdzić w działającej grze na Twoim komputerze.

## Funkcje z 0.6.4 — oświetlenie aktualnego pokoju

W zakładce **Trainer**, obok zasilania bez generatorów, dodano **„Oświetl pokój Preppersa”**. Opcja rozjaśnia pokój, w którym aktualnie znajduje się postać, także bez lamp i prądu. Suwak **Jasność pokoju** ma zakres 0,1–1,0 (domyślnie 0,4).

Oświetlenie podąża za graczem między pokojami rozpoznawanymi przez grę. Po opuszczeniu pokoju, wyjściu na zewnątrz, wyłączeniu opcji lub F12 przywracane są poprzednie kolory pomieszczenia i przedmiotów. Bieżące zmiany naturalnego oświetlenia gry są uwzględniane przy przywracaniu. Wybór przełącznika i jasność korzystają z istniejącego zapamiętywania ustawień.

Wykorzystywany jest natywny parametr materiałów wnętrza. Mod nie tworzy dodatkowych lamp ani źródeł energii. Odczyt materiałów jest wykonywany przy zmianie pokoju, jasności lub zawartości, a nie przy każdym sprawdzeniu pozycji. Nowa funkcja wymaga próby wizualnej w grze na Twoim komputerze.

## Funkcje z 0.6.3 — prąd i klawisz Delete

- **Trainer → Zasilanie bez generatorów**: zasila odbiorniki bez stawiania fizycznego generatora, również przy braku zasilania sieciowego. Ręcznie wyłączone urządzenia pozostają wyłączone. Istniejące generatory nie tracą paliwa wskutek zwykłego zużycia, gdy opcja jest aktywna. Wyłączenie przywraca obliczenia fizycznej sieci. Opcja korzysta z pamięci wybranych przełączników i F12.
- **Przedmioty → Usuwanie z plecaka → zaznacz stos → Delete**: usuwa cały zaznaczony stos. Kursor musi być nad oknem trainera. Podczas pisania w wyszukiwarce/polu ilości, w innym widoku lub podczas przypisywania skrótu Delete nie usuwa przedmiotów. Działa z włączoną lub wyłączoną blokadą kliknięć. Kopia przed zmianami, jeśli włączona, obejmuje tę operację.
- **Generatory bez zużycia** zachowują natywne współczynniki paliwa. Zamiast zerowania parametrów blokowany jest sam ubytek podczas natywnych procedur zużycia i pomijania czasu. Tankowanie oraz pozostałe callbacki urządzenia zachowują zwykłą obsługę.
- Dodano ochronę przed NaN/Infinity w obciążeniu generatora. Gra wylicza obciążenie z dzieleniem przez produkcję energii; przy zerowej produkcji wynik może nie być skończony. Raport diagnostyki zapisuje liczbę przechwyconych wartości.

Awarii przy stawianiu generatora nie odtworzono na tym komputerze. Nie jest potwierdzone, że powyższe zmiany usuwają jej przyczynę. Jeżeli problem wróci, zachowaj logi po awarii: `BepInEx\LogOutput.log` oraz log Unity `Player.log` lub `output_log.txt` z folderu gry w `AppData\LocalLow\Rejected Games\MrPrepper`. Do próby samego zasilania nie trzeba stawiać generatorów. Na czas sprawdzania awarii można osobno wyłączyć INSTANT budowanie.

## Pamięć opcji z 0.6.2

W Ustawieniach jest domyślnie włączone **„Zapamiętuj włączone opcje i przywracaj po wczytaniu zapisu”**. Zmiana przełącznika zapisuje wybór. Następne uruchomienie przywraca go po zakończeniu natywnego wczytywania gry, razem z zapisanymi wartościami mnożników i pojemności. Zapamiętywane są również turbo i ochrona parametrów.

F12 wyłącza opcje, anuluje oczekujące przywracanie i zapisuje stan wyłączony. Zwykłe zamknięcie gry zachowuje wcześniejszy wybór, mimo że podczas wyłączania plugin cofa swoje zmiany w pamięci. Wyłączenie checkboxa pozostawia bieżące cheaty aktywne, ale usuwa ich automatyczne wznawianie. Ponowne włączenie zapamiętuje aktualny zestaw.

Jednorazowe dodawanie/usuwanie przedmiotów, uzupełnianie stosów i chwilowa pauza nie są odtwarzane. Niedostępne funkcje i niezatwierdzone eksperymentalne stosy są pomijane. Przy pierwszej instalacji żadne cheaty nie są wybrane.

Ustawienia pozostają w `BepInEx\config\local.mrprepper.plus.cfg` — aktualizacja nie wymaga ich kasowania.

## Funkcje dodane w 0.6.1

- **Ustawienia → Blokuj kliknięcia przez okno trainera** — domyślnie włączone. Klikanie i przewijanie menu nie powinno wykonywać akcji w grze ani wciskać przycisków jej interfejsu pod spodem. Przechwycony w menu przycisk pozostaje zablokowany do zwolnienia, również po wyjściu kursorem poza okno lub zamknięciu menu. Poza oknem gra przyjmuje normalne kliknięcia. Klawiatura zachowuje dotychczasową obsługę.
- **Przedmioty → Usuwanie z plecaka** — wyszukaj i zaznacz konkretny stos; usuń 1, 10, własną ilość albo cały zaznaczony stos. Używana jest metoda usuwania gry, wraz z odświeżeniem ekwipunku. Dwa stosy tego samego przedmiotu pozostają osobnymi pozycjami.
- Opcjonalna kopia przed zmianami ekwipunku obejmuje też usuwanie. Po zmianie zapisu/sceny lub zniknięciu stosu oczekująca operacja jest anulowana. Usuwanie całego stosu jest również anulowane, jeśli w trakcie kopii zmieniła się jego ilość.
- Zachowano poprawkę instalatora PowerShell: podmiana DLL używa rzeczywistej ścieżki kopii.

Usunięcie działa od razu. Cofnij je przez wczytanie wcześniejszego zapisu. Kopia obejmuje stan zapisany na dysku, nie bieżący niezapisany plecak.

## Instalacja

1. Zamknij Mr. Prepper. Pozostaw zainstalowany BepInEx 5.
2. Wypakuj folder `MrPrepperPlus_0.6.6` do katalogu z `MrPrepper.exe`.
3. Uruchom `INSTALUJ.cmd`. Instaluje gotową DLL; kompilator nie jest potrzebny.
4. Wczytaj zapis. **F7** otwiera menu, **F12** wyłącza opcje.
5. Usuwanie jest w zakładce **Przedmioty**, a blokada kliknięć w **Ustawieniach**.

Ręcznie: skopiuj `build\MrPrepperPlus.dll` do `BepInEx\plugins\MrPrepperPlus.dll`, zastępując poprzedni plugin. Powinna pozostać jedna aktywna kopia. Instalator odkłada poprzednie DLL poza `plugins`, w `BepInEx\MrPrepperPlusInstallBackups`, i wyłącza dodatkowe pliki nazwane `MrPrepperPlus*.dll`.

Przy pierwszej instalacji cheaty są wyłączone. Kolejne uruchomienia przywracają zapamiętany zestaw, jeśli pamięć opcji pozostaje włączona. Dotychczasowe ustawienia i skróty są zachowane. Cztery nowe opcje domyślnie obsługuje się przyciskami; własne skróty można przypisać w ustawieniach.

## Funkcje z 0.6.0

| Opcja | Działanie |
| --- | --- |
| Bez omdleń | Blokuje wejście do zwykłej procedury omdlenia/śmierci i nocnego upadku, zanim zostanie ustawiona flaga `dead`. Zachowuje jawne `ForceDie` i aresztowanie przez agenta. |
| Bez nocnego przymusu snu | Zatrzymuje nocny kontroler, także już działający, i usuwa jego odliczanie/efekty. Ręczny sen w łóżku nadal działa. Wyłączenie opcji ponownie uruchamia zwykły kontroler. |
| INSTANT: budowanie / naprawy | Kończy aktywnie budowany pokój oraz uruchomioną pracę zarządzaną przez `BuilderManager`, w tym etapy napraw i rakiety. Korzysta z oryginalnych procedur kończenia, nagród i zdarzeń. |
| INSTANT: crafting / gotowanie / rozbiórka | Przetwarza całą aktywną partię przy stole przez oryginalną korutynę. Obsługuje także pracę rozpoczętą przed włączeniem opcji. Maksymalnie 25 kroków ukończenia na klatkę ogranicza zawieszanie interfejsu przy dużej ilości. |

Instant przy stole zachowuje zwykłe koszty i wynik każdego przedmiotu. Darmowy crafting jest osobnym przełącznikiem. Zatrzymany projekt należy wznowić, a nowy rozpocząć normalnie; mod nie teleportuje postaci do stanowiska ani nie uruchamia niezamówionych projektów. Podczas pauzy instant nie wykonuje dalszych kroków.

Wyłączenie instant w połowie partii pozostawia wykonane przedmioty i wznawia zwykłe odliczanie pozostałej pracy. Zakończenie pracy przechodzi też przez oryginalne zakończenie zegara, zamknięcie jego interfejsu i callbacki `onDone`.

Blokadę omdleń włącz przed upadkiem postaci. Nie jest to wskrzeszanie ani cofanie rozpoczętej już sekwencji utraty przytomności. Brak nocnego przymusu nie zastępuje ręcznego snu i zapisu wykonywanego przez grę podczas snu.

## Poprawki po sprawdzeniu rzeczywistej biblioteki

- Szybki crafting omija wymuszane przez grę minimum pięciu minut. Jest to teraz **jedna minuta na sztukę**, z prawidłową obsługą partii.
- Czasy zapisane w `BuilderCommand` pozostają bez zmian. Skrócenie dotyczy uruchamianego odliczania, aby nie zmieniać podstawy obliczania postępu rakiety.
- Dodawanie rozpoznaje przedmioty po rzeczywistym `ItemInfo.Name`, a nie przez porównywanie całych kopii metadanych.
- Lista ekwipunku jest odświeżana metodą gry. Wypełniane stosy odświeżają także swój interfejs.
- `maxStack = 0` jest interpretowany zgodnie z kodem gry jako domyślny limit 999, a nie błąd.
- Dodawanie wstrzymuje się podczas pauzy; nie zużywa wtedy limitu oczekiwania.
- Darmowy crafting uwzględnia ścieżkę składników leżących w skrzyni stołu. Zmiany licznika i usuwania są ograniczone do synchronicznego wywołania `ItemControl.Craft`.
- Ścieżka zapisów jest pobierana z `SaveingManager.GetSavePath()`. Można ją także odczytać przyciskiem w ustawieniach.
- W tej grze sytość uczestniczy również w obsłudze obrażeń, dlatego opcja ponownie ma nazwę „Sytość / zdrowie”.

## Pozostałe funkcje z 0.5.0

Menu PL/EN, rozmiar okna, RGB i krycie tła, minimalizacja, okno mieszczące się na ekranie, ulubione przedmioty i własne kategorie, porcje +1/+10/+50, profile, eksport diagnostyki i edycja skrótów.

Uzupełnianie stosów przestrzega zwykłych limitów. Dodawanie dzieli żądanie na normalne porcje i czeka na zaobserwowanie poprzedniej w plecaku. Przerwanie nie cofa porcji już przekazanej grze. Równoczesne zdobywanie/zużywanie tego samego przedmiotu może zaburzyć obserwację. Istniejące nadmierne stosy nie są automatycznie usuwane ani dzielone. Powiększanie stosów pozostaje osobnym eksperymentem, domyślnie niedostępnym do włączenia bez ustawienia zgody w menu.

Profile „Normalna gra”, „Budowanie” i „Eksploracja” zachowują dotychczasowy zakres. Nie uruchamiają automatycznie nowych opcji instant, braku omdleń, eksperymentalnych stosów ani darmowego craftingu.

**F12** działa również podczas pisania i przypisywania klawisza. Cofa własne odwracalne ustawienia, anuluje oczekujące operacje i przywraca obsługę odliczania. Nie usuwa uzyskanych przedmiotów i nie cofa postępu gry.

## Kopie zapisów

Folder jest odczytywany z gry, jeśli konfiguracja go jeszcze nie określa. Automatyczne kopie przed dodawaniem/wypełnianiem/usuwaniem przedmiotów pozostają domyślnie wyłączone; można je włączyć w Ustawieniach. Dostępna jest też kopia ręczna.

Kopie są w `BepInEx\MrPrepperPlusBackups`; podfolder `files` zawiera pliki do przywrócenia, a `BACKUP.txt` ich SHA-256. Nie są automatycznie kasowane. Limit: 2048 plików / 128 MiB, bez dowiązań. Po błędzie kopii oczekująca zmiana ekwipunku jest anulowana.

Kopiowany jest stan już zapisany na dysku. Mod nie wymusza zapisu i nie gwarantuje spójności wieloplikowego zapisu w toku. Dla punktu przywracania zapisz grę i poczekaj na zakończenie zapisu. Przywracaj przy zamkniętej grze. Aktualizacja nie naprawia automatycznie wcześniejszego niewczytującego się zapisu.

## Rewizja gry i diagnostyka

Zaawansowane opcje są ograniczone do przeanalizowanego `Assembly-CSharp.dll`:

```text
SHA-256: 6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15
MVID:    34fcce15-e589-49bb-abf6-2094ff81c72b
```

Po zmianie biblioteki gry te opcje zgłoszą brak zgodnej rewizji. Instalacja gotowej DLL także sprawdza hash. To chroni przed użyciem rozpoznanej logiki na innej kompilacji.

W Diagnostyce **GOTOWE** oznacza znaleziony mechanizm, **UŻYTO** — wykonanie kodu opcji, a **CZĘŚCIOWO** — dostępność części składowych. Nie są to certyfikaty pełnej zgodności rozgrywki. Raport zapisuje się do `BepInEx\MrPrepperPlusDiagnostics`.

Sprawdzenia: **152 testy zachowania**, **143 kontrole metadanych aktualizacji** oraz zachowane wyniki 135 wcześniejszych kontraktów dla tej samej biblioteki gry i kompilacja na przesłanych bibliotekach Mono/Unity oraz dostępnych BepInEx 5/Harmony, bez błędów i ostrzeżeń. Nie uruchamiano Windowsowego Mr. Prepper, natywnego środowiska Harmony ani instalatora na komputerze użytkownika. Szczegóły w `TESTY.md`.

## Kompilacja źródeł i skróty

Gotowa DLL jest instalowana przez `INSTALUJ.cmd`. Aby samodzielnie skompilować na bibliotekach swojej instalacji:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -GamePath "D:\Games\Mr. Prepper"
```

`-BuildOnly` kompiluje bez instalacji, `-UsePrebuilt` wybiera dołączoną DLL. BepInEx musi już być obecny.

Najważniejsze domyślne klawisze: F7 menu, F9 tempo 1x, F10 ochrona parametrów, F12 wyłączenie opcji, NUM 0 pauza, NUM 8 turbo, NUM 1/2/3 parametry, NUM 4 pojemność, NUM 5 szybka budowa, NUM 6 szybki crafting, NUM 7 darmowy crafting, NUM 9 ruch. Pełna lista i przypisywanie są w Ustawieniach. Nowe opcje nie zajmują automatycznie kolejnych klawiszy.
