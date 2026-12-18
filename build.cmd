@echo off
rem Compila o programa e roda os testes com o compilador C# que ja vem no Windows.
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set CSC="%FW%\csc.exe" /nologo /codepage:65001 /optimize+ /warnaserror+ /lib:"%FW%\WPF" /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll
if not exist bin mkdir bin

%CSC% /target:exe /out:bin\Tests.exe src\Scanner.cs src\Treemap.cs tests\Tests.cs || exit /b 1
bin\Tests.exe || exit /b 1
%CSC% /target:winexe /out:bin\AnalisadorDeArmazenamento.exe /win32manifest:src\app.manifest /resource:src\MainWindow.xaml,MainWindow.xaml src\*.cs || exit /b 1
echo Pronto: bin\AnalisadorDeArmazenamento.exe
