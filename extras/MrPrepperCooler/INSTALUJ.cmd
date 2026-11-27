@echo off
setlocal
echo Zamknij Mr. Prepper przed instalacja.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1" -GamePath "%~dp0.." -UsePrebuilt
if errorlevel 1 (
  echo Instalacja nie powiodla sie. Zobacz komunikat powyzej i README_PL.md.
) else (
  echo Gotowe. F6 = cooler ON/OFF. Ctrl+F6 = profil grafiki.
)
pause
