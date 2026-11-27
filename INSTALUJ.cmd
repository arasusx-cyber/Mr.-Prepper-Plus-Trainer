@echo off
setlocal
echo Zamknij Mr. Prepper przed instalacja.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1" -GamePath "%~dp0.." -UsePrebuilt
if errorlevel 1 (
  echo Instalacja nie powiodla sie. Zobacz komunikat powyzej i README_PL.md.
) else (
  echo Gotowe. F7 = menu. F12 = wylacz wszystkie opcje.
)
pause
