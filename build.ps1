# Builds the program with the compiler that Windows brings along.
param([switch]$Test)
$f = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $m = "$env:WINDIR\System32\WinMetadata"
$facade = (Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll","$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime\*\*.dll","$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Threading.Tasks\*\System.Threading.Tasks.dll").FullName
$refs = $facade + (@('Foundation','Graphics','Media','Globalization','Storage') | ForEach-Object { "$m\Windows.$_.winmd" }) | ForEach-Object { "/r:$_" }
$src = @("$PSScriptRoot\src\Core.cs", "$PSScriptRoot\src\Screen.cs", "$PSScriptRoot\src\Mouse.cs", "$PSScriptRoot\src\App.cs", "$PSScriptRoot\src\Eye.cs", "$PSScriptRoot\src\Window.cs")
if ($Test) { $out = "$PSScriptRoot\test\Test.exe"; $kind = 'exe'; $src += "$PSScriptRoot\test\Test.cs"; $main = '/main:Test' }
else { $out = "$PSScriptRoot\Cultivation Watcher.exe"; $kind = 'winexe'; $main = '/main:App' }
& "$f\csc.exe" /nologo /optimize /platform:x64 "/target:$kind" "/out:$out" $main "/win32icon:$PSScriptRoot\src\icon.ico" "/resource:$PSScriptRoot\src\icon.ico,icon.ico" "/resource:$PSScriptRoot\src\iris.png,iris.png" /r:System.Security.dll $refs $src
exit $LASTEXITCODE
