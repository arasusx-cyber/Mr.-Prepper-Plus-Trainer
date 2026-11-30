# Mr. Prepper Plus Trainer

Trainer z menu **PL / EN** do Mr. Prepper: wygodniejsze budowanie, crafting, zarządzanie plecakiem i ustawienia rozgrywki. Dodatkowo dostępny jest osobny **Mr Prepper Cooler**, domyślnie ograniczający grę do 30 FPS.

## Pobierz

| Paczka | Co zawiera |
| --- | --- |
| **[MrPrepperPlus 0.6.6 — pobierz ZIP](https://github.com/arasusx-cyber/Mr.-Prepper-Plus-Trainer/raw/refs/heads/main/downloads/MrPrepperPlus_0.6.6_PL_EN.zip)** | Gotowy trainer, instalator, źródła i instrukcja PL/EN. |
| **[Mr Prepper Cooler 0.1.0 — pobierz ZIP](https://github.com/arasusx-cyber/Mr.-Prepper-Plus-Trainer/raw/refs/heads/main/downloads/MrPrepperCooler_0.1.0.zip)** | Osobny dodatek: 30 FPS, oszczędzanie w tle i opcjonalne lżejsze efekty. |

Wymagany jest **BepInEx 5** w instalacji gry. Paczki zawierają gotowe DLL; kompilowanie nie jest potrzebne. Biblioteki i pliki gry nie są dołączone.

## Nowości 0.6.6

- **F7 → Skok do dnia:** wybierz miesiąc, dzień i godzinę, sprawdź podgląd, a potem potwierdź jednorazowy przeskok w przód lub wstecz. Kalendarz ma miesiące po 30 dni i granicę dnia o 03:00. Zegar, światło oraz bieżąca strona kalendarza odświeżają się po zmianie.
- **ZAPISZ TERAZ:** zapis bieżącego slotu bez spania i bez zmiany dnia, dostępny w zakładkach **Skok do dnia** i **Czas / profile**. Przed nadpisaniem poprzedni plik slotu trafia do `BepInEx/MrPrepperPlusManualSaveBackups`; błąd kopii zatrzymuje zapis.
- Skok nie symuluje pominiętych godzin: **zaległe zdarzenia mogą uruchomić się po wznowieniu czasu; cofnięcie daty nie cofa zadań ani plecaka**. Obie akcje wymagają zakończenia dialogu, snu, pracy i ładowania. Nie są powtarzane po restarcie.
- Zakładki menu są w dwóch rzędach, żeby mieściły się w mniejszym oknie.

Poprzednia paczka [0.6.5](downloads/MrPrepperPlus_0.6.5_PL_EN.zip) pozostaje dostępna. Szczegóły obsługi i ograniczeń w [instrukcji PL](README_PL.md).

## Funkcje z 0.6.5

Na górze zakładki **Trainer** dodano sekcję **Pomoc po zablokowanym dialogu**:

- **UNSTUCK po dialogu** domyka przejściowy stan rozmowy i oddaje sterowanie postaci/kamerze. Ochrona przed starymi callbackami UI zapobiega ponownemu blokowaniu przez tę samą zakończoną animację. Nie powtarza nagród ani oznaczania pominiętych kwestii jako przeczytanych.
- **Przygotuj ponowne wejście do bieżącej lokacji → POTWIERDŹ** zbiera aktualny stan w pamięci i przeładowuje dokładnie osobną scenę lokacji. Główna scena z plecakiem i bieżącym postępem pozostaje. Postać wraca do wejścia, a obiekty i wrogowie mogą odtworzyć się jak przy zwykłym wejściu.

To nie jest wczytanie wcześniejszego zapisu. W domu użyj Unstuck; przycisk ponownego wejścia nie przełącza się na wczytywanie starego save'a. Akcje są jednorazowe i nie odtwarzają się po restarcie. F12 anuluje przejście oczekujące na rozpoczęcie. Szczegóły w [instrukcji PL](README_PL.md).

Poprzednia paczka [0.6.4](downloads/MrPrepperPlus_0.6.4_PL_EN.zip) pozostaje dostępna.

## Funkcje z 0.6.4

**Oświetl pokój Preppersa** — nowy przełącznik w zakładce Trainer. Rozjaśnia aktualny pokój bez lamp i prądu. Obok jest suwak jasności (0,1–1,0; domyślnie 0,4).

Światło podąża za graczem między pokojami rozpoznawanymi przez grę. Przy wyjściu, wyłączeniu lub F12 poprzednie kolory pokoju i przedmiotów wracają. Wybór i jasność są zapamiętywane. Używana jest istniejąca obsługa materiałów wnętrz, bez dodawania kolejnych lamp.

Poprzednia paczka [0.6.3](downloads/MrPrepperPlus_0.6.3_PL_EN.zip) pozostaje dostępna.

## Funkcje z 0.6.3

- **Zasilanie bez generatorów** — osobna opcja w zakładce Trainer. Zapewnia prąd odbiornikom bez fizycznych źródeł energii, zachowuje ręcznie wyłączone urządzenia i przy wyłączeniu przywraca fizyczne obliczenia sieci.
- **Delete w plecaku** — w widoku usuwania zaznacz konkretny stos i naciśnij Delete, trzymając kursor nad oknem trainera. Pola tekstowe, inne widoki i przypisywanie skrótu są wyłączone z tej obsługi. Kopie przed zmianami nadal obowiązują.
- **Generatory bez zużycia** — sam ubytek paliwa blokowany jest wewnątrz natywnych procedur, bez zerowania stałych zużycia. Tankowanie i callbacki urządzeń zachowują normalną obsługę.
- Ochrona przed NaN/Infinity w obciążeniu generatora. Nie jest to potwierdzenie przyczyny zgłoszonego crasha przy stawianiu generatora; potrzebne są logi, jeśli problem się powtórzy.

Poprzednia paczka [0.6.2](downloads/MrPrepperPlus_0.6.2_PL_EN.zip) pozostaje dostępna.

## Pamięć opcji z 0.6.2

**Zapamiętywanie wybranych opcji** — domyślnie włączone w Ustawieniach. Przełączniki, turbo i ochrona parametrów wracają po ponownym uruchomieniu i zakończeniu wczytywania zapisu. Wartości mnożników, pojemności i wyglądu menu również pozostają zapisane.

**F12** wyłącza opcje i zapisuje stan wyłączony, również gdy oczekiwały na przywrócenie. Zwykłe zamknięcie gry zachowuje wcześniejszy wybór. Jednorazowe dodawanie/usuwanie przedmiotów, uzupełnianie stosów i chwilowa pauza nie są automatycznie powtarzane.

Poprzednia paczka [0.6.1](downloads/MrPrepperPlus_0.6.1_PL_EN.zip) pozostaje dostępna.

## Funkcje z 0.6.1

- **Usuwanie z plecaka:** wybór konkretnego stosu, usunięcie 1, 10, własnej ilości lub całego zaznaczonego stosu. Opcja jest w zakładce **Przedmioty**.
- **Blokada kliknięć przez menu:** domyślnie włączony checkbox w **Ustawieniach**. Obejmuje też przewijanie i zwolnienie przycisku po przeciągnięciu kursora poza okno.
- Opcjonalne kopie przed zmianami ekwipunku obejmują również usuwanie. Oczekująca operacja jest anulowana po zmianie sceny lub wybranego stosu.
- Zachowana poprawka instalatora PowerShell dotycząca podmiany istniejącej DLL.

## Funkcje trainera

- Bez omdleń i bez nocnego przymusu snu; ręczne spanie pozostaje dostępne.
- Szybkie lub natychmiastowe budowanie, naprawy, crafting, gotowanie i rozbiórka.
- Dodawanie przedmiotów, ulubione, własne kategorie, uzupełnianie zwykłych stosów i usuwanie z plecaka.
- Parametry postaci, pojemność plecaka, szybkość ruchu i tempo gry.
- Opcje żywności, generatorów, samochodu i kontroli agenta.
- Zmiana rozmiaru i wyglądu okna, język PL/EN, własne skróty, profile, kopie zapisów i diagnostyka.

Powiększanie limitów stosów pozostaje eksperymentalne. Przy pierwszej instalacji cheaty są wyłączone; kolejne uruchomienia przywracają zapamiętany wybór, jeśli pamięć opcji jest włączona. Pełne działanie i ograniczenia opisuje [instrukcja PL](README_PL.md); dostępna jest też [instrukcja EN](README_EN.md).

## Instalacja

1. Zamknij grę.
2. Pobierz ZIP trainera i wypakuj folder `MrPrepperPlus_0.6.6` obok EXE gry.
3. Uruchom `INSTALUJ.cmd` w wypakowanym folderze.
4. Uruchom grę i wczytaj zapis. **F7** otwiera menu, **F12** wyłącza opcje.

Ręcznie można skopiować `build\MrPrepperPlus.dll` z paczki do `BepInEx\plugins`, zastępując poprzedni trainer. Zostaw jedną aktywną kopię DLL. Instalator odkłada poprzednie wersje do katalogu kopii poza `plugins`.

Usuwanie przedmiotów działa od razu. Opcjonalne kopie obejmują stan już zapisany na dysku; nie wymuszają zapisu bieżącej rozgrywki.

## Mr Prepper Cooler

Cooler można zainstalować osobno lub razem z trainerem. Wypakuj jego paczkę obok EXE gry i uruchom zawarty w niej `INSTALUJ.cmd`.

- Domyślnie **30 FPS**, z zachowaniem jakości obrazu.
- Oszczędzanie po Alt+Tab; powrót do normalnego limitu po odzyskaniu aktywności okna.
- **F6:** włącz/wyłącz Cooler. **Ctrl+F6:** zmień profil 0 / laptop / ciszej.
- VSync używany, gdy częstotliwość ekranu pozwala uzyskać żądany FPS; w pozostałych przypadkach stosowany jest limit programowy.
- Profile lżejszych efektów są opcjonalne. Wyłączenie przywraca własne zmiany.

[Instrukcja Coolera i konfiguracja](extras/MrPrepperCooler/README_PL.md). Nie wykonano pomiarów temperatury na laptopie; wynik zależy od sprzętu i obciążenia gry.

## Zgodność i sprawdzenia

Gotowe paczki oparto na konkretnej bibliotece `Assembly-CSharp.dll`, sprawdzanej przez instalator:

```text
SHA-256: 6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15
```

Przeszły kompilacja na bibliotekach Mono/Unity gry, **152 testy zachowania trainera**, **17 testów Coolera** i **143 kontrole metadanych aktualizacji**. Testy zachowania używają atrap Unity/Harmony; nie wykonano testu tej aktualizacji w działającej grze na Windows. Raporty i zakres sprawdzeń: [TESTY.md](TESTY.md), [testy trainera](tests), [testy Coolera](extras/MrPrepperCooler/tests).

## Źródła

Trainer: [src](src), [historia zmian](CHANGELOG.md). Cooler: [extras/MrPrepperCooler](extras/MrPrepperCooler). Kompilacja źródeł na Windows: `Build.ps1 -GamePath "D:\Games\Mr. Prepper"`; dodaj `-BuildOnly`, aby pominąć instalację. Testy wymagają .NET SDK 8.

To nieoficjalne dodatki społecznościowe, niezwiązane z twórcami gry.
