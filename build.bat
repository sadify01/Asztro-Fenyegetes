@echo off
setlocal
cd /d "%~dp0"

echo.
echo Asztro Fenyegetes — Windows exe es Linux csomag
echo.

if exist "kiadas\windows" rmdir /s /q "kiadas\windows"
if exist "kiadas\linux" rmdir /s /q "kiadas\linux"

echo [1/2] Windows exe...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o "kiadas\windows"
if errorlevel 1 goto fail

echo.
echo [2/2] Linux fajlok...
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o "kiadas\linux"
if errorlevel 1 goto fail

copy /Y "inditas.sh" "kiadas\linux\inditas.sh" >nul

echo.
echo Kesz.
echo Windows: kiadas\windows\AsztroFenyegetes.exe   (dupla kattintas)
echo Linux:   kiadas\linux\   majd:  bash inditas.sh
echo.
pause
exit /b 0

:fail
echo.
echo A forditas nem sikerult.
pause
exit /b 1
