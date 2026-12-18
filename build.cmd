@echo off
rem Compila o programa e roda os testes com o compilador C# que ja vem no Windows.
setlocal
cd /d "%~dp0"
set VERSION=1.3
set APP=bin\AnalisadorDeArmazenamento-v%VERSION%.exe
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set CSC="%FW%\csc.exe" /nologo /codepage:65001 /optimize+ /warnaserror+ /lib:"%FW%\WPF" /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll
if not exist bin mkdir bin
echo [assembly: System.Reflection.AssemblyVersion("%VERSION%")]> bin\Version.cs

%CSC% /target:exe /out:bin\Tests.exe src\Scanner.cs src\Treemap.cs tests\Tests.cs || exit /b 1
bin\Tests.exe || exit /b 1
%CSC% /target:winexe /out:"%APP%" /win32manifest:src\app.manifest /win32icon:src\icone.ico /resource:src\MainWindow.xaml,MainWindow.xaml src\*.cs bin\Version.cs || exit /b 1
echo Pronto: %APP%