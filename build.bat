@echo off
REM Ochiq Alifbo: bitta .exe fayl yig'ish (.NET 8 SDK kerak: https://dotnet.microsoft.com/download/dotnet/8.0)
dotnet test tests\OchiqAlifbo.Core.Tests || exit /b 1
dotnet publish src\OchiqAlifbo.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
echo.
echo Tayyor: publish\OchiqAlifbo.exe
