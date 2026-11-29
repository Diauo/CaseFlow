@echo off
setlocal
cd /d "%~dp0"
echo [CaseFlow] Building client (netstandard2.1)...
dotnet build src\CaseFlow.Client -c Release
if errorlevel 1 (
  echo [CaseFlow] BUILD FAILED
  exit /b 1
)
echo.
echo [CaseFlow] Output: src\CaseFlow.Client\bin\Release\netstandard2.1\CaseFlow.Client.dll
echo [CaseFlow] Deploy target: E:\Games\SPT_EFT\BepInEx\plugins\CaseFlow\CaseFlow.Client.dll
exit /b 0
