# MrPrepperPlus 0.6.2 — sprawdzenia

- Kompilacja dziesięciu plików C# 5 na rzeczywistych bibliotekach Mono/Unity z przesłanego `Managed(1).rar` oraz BepInEx 5/Harmony: bez błędów i ostrzeżeń. Gotowa DLL odnosi się do środowiska gry, nie .NET 8.
- **87/87 testów zachowania** na atrapach gry/Unity/Harmony: `tests/test-results.json`. Obejmują wcześniejsze funkcje, kliknięcia/zwolnienie przycisku/drag poza okno, wyłączenie blokady, przewijanie i zachowanie klawiatury, natywny interfejs, minimalizację, mapowanie instrukcji, usuwanie wybranego stosu, pełne usunięcie z natywnym wynikiem false, błędną ilość, zmianę sceny i stosu, błąd kopii oraz układ widoku usuwania.
- **23/23 nowe kontrole interfejsów** rzeczywistej DLL i Unity: `tests/new-api-results.json`. Bez uruchamiania kodu gry. Sprawdzono przeciążenie `RemoveItem(InterfaceItem,int)`, listę ekwipunku, pola przedmiotu oraz metody Input/BaseInput/EventSystem.
- Zachowane **135/135 wcześniejszych kontraktów** dla identycznej biblioteki: `tests/game-api-results.json`. W tej aktualizacji nie zmieniano wcześniejszych haków rozgrywki.
- Zachowane cztery testy .NET operacji podmiany pliku z 0.6.0: `tests/InstallerIO`. Poprawka niepustej nazwy kopii w File.Replace pozostaje w instalatorze.

Rewizja Assembly-CSharp.dll: SHA-256 `6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15`, MVID `34fcce15-e589-49bb-abf6-2094ff81c72b`.

Nie uruchamiano Windowsowego Mr. Prepper, rzeczywistych podpięć Harmony/Mono ani instalatora Windows PowerShell. Testy nie potwierdzają pełnego działania w rozgrywce. Blokada kliknięć zapisuje liczbę podpiętych metod i błędy w logu oraz raporcie diagnostycznym.

Odtworzenie testów zachowania: `dotnet run --project tests/Tests.csproj` z .NET SDK 8. Atrapy są używane wyłącznie w testach i nie trafiają do DLL pluginu.

## Pamięć opcji 0.6.2

11 nowych scenariuszy sprawdza ponowne uruchomienie, oczekiwanie na WasLoaded i obiekty gry, zapamiętane wartości, przywrócenie ochrony/turbo, zachowanie wyboru podczas zamykania, F12 przed wczytaniem, checkbox pamięci, pomijanie akcji jednorazowych, ręczne wyłączenie i zastąpienie zestawu profilem. Dodatkowo potwierdzono natywny getter SaveingManager.WasLoaded: `tests/persistence-api-results.json`. Poprzednią wersję 0.6.1 użytkownik potwierdził jako działającą; nowej logiki 0.6.2 nie uruchomiono w Windows.
