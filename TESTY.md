# MrPrepperPlus 0.6.5 — sprawdzenia

- Kompilacja trzynastu plików C# 5 na rzeczywistych bibliotekach Mono/Unity z przesłanego `Managed(1).rar` oraz BepInEx 5/Harmony: bez błędów i ostrzeżeń. Gotowa DLL odnosi się do środowiska gry, nie .NET 8.
- **129/129 testów zachowania** na atrapach gry/Unity/Harmony: `tests/test-results.json`. Obejmują wcześniejsze funkcje, kliknięcia/zwolnienie przycisku/drag poza okno, wyłączenie blokady, przewijanie i zachowanie klawiatury, natywny interfejs, minimalizację, mapowanie instrukcji, usuwanie wybranego stosu, pełne usunięcie z natywnym wynikiem false, błędną ilość, zmianę sceny i stosu, błąd kopii oraz układ widoku usuwania.
- **23/23 nowe kontrole interfejsów** rzeczywistej DLL i Unity: `tests/new-api-results.json`. Bez uruchamiania kodu gry. Sprawdzono przeciążenie `RemoveItem(InterfaceItem,int)`, listę ekwipunku, pola przedmiotu oraz metody Input/BaseInput/EventSystem.
- Zachowane **135/135 wcześniejszych kontraktów** dla identycznej biblioteki: `tests/game-api-results.json`. W tej aktualizacji nie zmieniano wcześniejszych haków rozgrywki.
- Zachowane cztery testy .NET operacji podmiany pliku z 0.6.0: `tests/InstallerIO`. Poprawka niepustej nazwy kopii w File.Replace pozostaje w instalatorze.

Rewizja Assembly-CSharp.dll: SHA-256 `6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15`, MVID `34fcce15-e589-49bb-abf6-2094ff81c72b`.

Nie uruchamiano Windowsowego Mr. Prepper, rzeczywistych podpięć Harmony/Mono ani instalatora Windows PowerShell. Testy nie potwierdzają pełnego działania w rozgrywce. Blokada kliknięć zapisuje liczbę podpiętych metod i błędy w logu oraz raporcie diagnostycznym.

Odtworzenie testów zachowania: `dotnet run --project tests/Tests.csproj` z .NET SDK 8. Atrapy są używane wyłącznie w testach i nie trafiają do DLL pluginu.

## Pamięć opcji 0.6.2

11 nowych scenariuszy sprawdza ponowne uruchomienie, oczekiwanie na WasLoaded i obiekty gry, zapamiętane wartości, przywrócenie ochrony/turbo, zachowanie wyboru podczas zamykania, F12 przed wczytaniem, checkbox pamięci, pomijanie akcji jednorazowych, ręczne wyłączenie i zastąpienie zestawu profilem. Dodatkowo potwierdzono natywny getter SaveingManager.WasLoaded: `tests/persistence-api-results.json`. Poprzednią wersję 0.6.1 użytkownik potwierdził jako działającą; nowej logiki 0.6.2 nie uruchomiono w Windows.

## Zasilanie i Delete — 0.6.3

13 dodatkowych scenariuszy: zasilanie bez źródeł, ręcznie wyłączone odbiorniki, reentrancja i zmiana listy, odtworzenie fizycznej sieci, F12, zakres blokowania paliwa/tankowanie/wyjątki, zachowanie współczynników, NaN/Infinity, zgodność hooków oraz Delete z zaznaczeniem, polami tekstowymi, kursorem i wyłączoną blokadą kliknięć. Dodatkowe 15/15 rzeczywistych kontroli pól/metod: `tests/power-api-results.json`. Sam crash nie został odtworzony, a nowe zachowanie 0.6.3 nie zostało uruchomione w grze na Windows.

## Oświetlenie pokoju — 0.6.4

11 nowych scenariuszy obejmuje światło bez lamp/prądu, przejście między pokojami, wyjście na zewnątrz, F12, jasność i NaN, brak ponownych zapisów przy niezmienionym stanie, zmiany naturalnego oświetlenia, nowe materiały, zewnętrzne kolory, restart z zapamiętaniem, zgodność hooków i osobne renderery przedmiotów. Potwierdzono 10/10 dodatkowych pól/metod rzeczywistej gry: `tests/room-light-api-results.json`. Nie uruchamiano nowej funkcji w Windows; wymagane pozostaje sprawdzenie wyglądu w rozgrywce.

## Unstuck i ponowne wejście — 0.6.5

18 nowych scenariuszy obejmuje czyszczenie dialogu bez powtarzania nagród, osierocony dialog, stare callbacki i ponowne użycie tego samego obiektu, blokady postaci/kamery/trybu fabularnego, cel zegara wymagany do kolejnej rozmowy, zachowanie pracy/turbo/pauzy, snapshot przed doładowaniem dokładnej sceny, zachowanie bieżącego plecaka, brak wywołań pełnego wczytania/zapisu, dom, zmienioną lokację/kontekst, zajęte operacje, F12, wznowioną rozmowę, błąd snapshotu i zakończenie ładowania. Potwierdzono 37/37 dodatkowych rzeczywistych interfejsów: `tests/recovery-api-results.json`. Nie odtworzono faktycznej blokady NPC w działającej grze Windows; testy są na atrapach oraz rzeczywistych metadanych.
