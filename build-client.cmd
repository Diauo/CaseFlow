@echo off
setlocal
cd /d "%~dp0"
set DOTNET=E:\workspace\dotnet\dotnet.exe
if not exist "%DOTNET%" set DOTNET=dotnet
echo [CaseFlow] Building client (net10.0, SPT 5.0 IL2CPP)...
"%DOTNET%" build src\CaseFlow.Client -c Release --configfile NuGet.Config
if errorlevel 1 (
  echo [CaseFlow] BUILD FAILED
  exit /b 1
)
echo.
echo [CaseFlow] Output: src\CaseFlow.Client\bin\Release\net10.0\CaseFlow.Client.dll
echo [CaseFlow] Deploy target: E:\Games\SPT_EFT_5.0\BepInEx\plugins\CaseFlow\CaseFlow.Client.dll
exit /b 0
