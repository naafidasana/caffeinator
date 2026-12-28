@echo off
setlocal
set "PATH=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer;%PATH%"
dotnet publish "%~dp0Caffeinator.csproj" -r win-x64 -o "%~dp0publish"
