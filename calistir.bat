@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo [1/3] Model egitiliyor (ilk seferde paketler indirilir, 1-2 dk surebilir)...
dotnet run --project src\ImageClassifier.Trainer
if errorlevel 1 goto hata

echo.
echo [2/3] Arayuz derleniyor...
dotnet build src\ImageClassifier.App -c Release
if errorlevel 1 goto hata

echo.
echo [3/3] Uygulama aciliyor...
start "" "src\ImageClassifier.App\bin\Release\net8.0-windows\ImageClassifier.App.exe"
echo.
echo Bitti. Egitim sonuclari (dogruluk) yukarida yaziyor.
pause
exit /b 0

:hata
echo.
echo HATA olustu. Yukaridaki ciktiyi kopyalayip gonder.
pause
exit /b 1
