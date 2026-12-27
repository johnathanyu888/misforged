# Runs one Unity method without opening the editor, and prints only what matters. Close the project in Unity first.
# powershell -File Tools/unity.ps1 WorldBuilder.Shots
param([string]$method = 'WorldBuilder.Shots', [switch]$play)      # -play for tests that run the game and close Unity themselves
$p = Split-Path $PSScriptRoot -Parent; $o = "$p\Logs\shots"; $log = "$p\Logs\$method.log"; New-Item -ItemType Directory -Force $o | Out-Null; $t = Get-Date
$i = New-Object System.Diagnostics.ProcessStartInfo 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe', "-batchmode $(if (!$play) { '-quit' }) -projectPath `"$p`" -buildTarget Android -executeMethod $method -shots `"$o`" -logFile `"$log`""
$i.UseShellExecute = $false; $u = [System.Diagnostics.Process]::Start($i); $u.WaitForExit()
"$method exit $($u.ExitCode) after $([int]((Get-Date)-$t).TotalSeconds)s. Pictures: Logs\shots"
Select-String -Path $log -CaseSensitive -Pattern 'error CS', 'Shader error', 'MISFORGED', 'Exception:', 'Aborting' | Select-Object -First 400 -ExpandProperty Line -Unique
exit $u.ExitCode
