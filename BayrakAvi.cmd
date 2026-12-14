@echo off
setlocal
set "cache=%~dp0.bayrakavi"
set "app=%cache%\windows-x64"
set "zip=%~dp0BayrakAvi-Windows-x64.zip"
set "url=https://github.com/ugurbabis/BayrakAvi/releases/latest/download/BayrakAvi-Windows-x64.zip"

if exist "%app%\BayrakAvi.exe" goto launch

set "staging=%cache%\download-%RANDOM%-%RANDOM%"
md "%staging%" || goto failed
if exist "%zip%" goto unpack
set "download=%staging%.zip"
set "zip=%download%"
echo Bayrak Avi indiriliyor...
"%SystemRoot%\System32\curl.exe" --fail --location --retry 2 --connect-timeout 15 --output "%zip%" "%url%" || goto failed

:unpack
echo Bayrak Avi hazirlaniyor...
"%SystemRoot%\System32\tar.exe" -xf "%zip%" -C "%staging%" || goto failed
if not exist "%staging%\BayrakAvi.exe" goto failed
ren "%staging%" "windows-x64" >nul 2>&1
if not exist "%app%\BayrakAvi.exe" goto failed
if exist "%staging%" rd /s /q "%staging%"
if defined download del /q "%download%"

:launch
start "" /d "%app%" "%app%\BayrakAvi.exe"
if errorlevel 1 goto failed
exit /b 0

:failed
if defined staging if exist "%staging%" rd /s /q "%staging%"
if defined download if exist "%download%" del /q "%download%"
echo Bayrak Avi baslatilamadi.
echo Internet baglantisini kontrol edin veya BayrakAvi-Windows-x64.zip dosyasini bu betigin yanina koyun.
echo %url%
pause
exit /b 1
