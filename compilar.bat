@echo off
rem Compila con el compilador C# incluido en Windows (.NET Framework 4.x). No requiere instalar nada.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:dist\Promptoteca.exe /win32icon:assets\app.ico /win32manifest:src\app.manifest /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:assets\fondo.jpg,fondo.jpg /resource:assets\portada.jpg,portada.jpg /resource:assets\logo_icb.png,logo_icb.png /resource:assets\marca.png,marca.png src\*.cs
exit /b %ERRORLEVEL%
