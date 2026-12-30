@echo off
rem Fabrique le programme avec le compilateur fourni avec Windows, puis l'installeur si NSIS est sur le PC.
rem   construire.cmd               attend une touche avant de partir
rem   construire.cmd /silencieux   pour un autre script, avec un code d'erreur
setlocal
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" echo Compilateur de .NET Framework introuvable.& goto rate

for /f "tokens=5 delims==; " %%v in ('findstr /c:"string Version" src\Commun.cs') do set VERSION=%%~v
echo Perkut Lite %VERSION%

set LANGUES=
for %%f in (langues\*.txt) do call set LANGUES=%%LANGUES%% /resource:%%f,%%~nxf

if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:dist\Perkut.exe ^
  /win32icon:ressources\Perkut.ico /win32manifest:ressources\Perkut.manifest ^
  /resource:ressources\fenetre.ico,fenetre.ico /resource:ressources\depot.txt,depot.txt %LANGUES% ^
  /reference:System.dll /reference:System.Core.dll /reference:System.Management.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll /reference:Accessibility.dll ^
  src\*.cs
if errorlevel 1 goto rate
echo Programme  : dist\Perkut.exe

set NSIS=%ProgramFiles(x86)%\NSIS\makensis.exe
if not exist "%NSIS%" set NSIS=%ProgramFiles%\NSIS\makensis.exe
if not exist "%NSIS%" echo Installeur : il faut NSIS. Pour l'avoir : winget install NSIS.NSIS& goto fini
"%NSIS%" /V2 /INPUTCHARSET UTF8 /DVERSION=%VERSION% installeur\Perkut.nsi
if errorlevel 1 goto rate
echo Installeur : dist\Perkut-Setup.exe

:fini
if /i not "%~1"=="/silencieux" pause
exit /b 0

:rate
echo Erreur pendant la fabrication.
if /i not "%~1"=="/silencieux" pause
exit /b 1
