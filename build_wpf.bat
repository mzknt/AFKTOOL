@echo off
cd /d "%~dp0"

tasklist /fi "imagename eq AFKTOOL.exe" 2>nul | find /i "AFKTOOL.exe" >nul
if not errorlevel 1 (
    echo AFKTOOL.exe is running. Close it and run this file again.
    pause
    exit /b 1
)

echo Building C# WPF version...
dotnet publish AFKTOOL.WPF\AFKTOOL.WPF.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false
if errorlevel 1 goto error

if not exist dist mkdir dist
copy /Y "AFKTOOL.WPF\bin\Release\net10.0-windows\win-x64\publish\AFKTOOL.exe" "dist\AFKTOOL.exe"
if errorlevel 1 goto error

echo.
echo Done: %~dp0dist\AFKTOOL.exe
pause
exit /b 0

:error
echo.
echo Build failed. Check that .NET 10 SDK is installed and try again.
pause
exit /b 1
