@echo off
rem Runs the tools from source: gareth start, gareth patch, gareth deploy. It needs the .NET 10 SDK.
where dotnet >nul 2>nul
if errorlevel 1 (
    echo The .NET 10 SDK was not found. Install it from https://dotnet.microsoft.com/download, or download a release instead. 1>&2
    exit /b 1
)
dotnet run --project "%~dp0src\Gareth.Tools" --configuration Release -- %*
