$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$editor='C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$buildLog=Join-Path $root 'release.log'
$playerLog=Join-Path $root 'edition.log'
$qa=Join-Path $root 'QA\edition'
$game=Join-Path $root 'Builds\ReleaseCheck\SUBLEVEL3.exe'
if(Test-Path "$root\Unity\Temp\UnityLockfile"){throw 'Close the Unity editor before building.'}
$build=Start-Process -WindowStyle Hidden -FilePath $editor -ArgumentList "-batchmode -quit -projectPath `"$root\Unity`" -logFile `"$buildLog`" -executeMethod FinishEdition.CheckAndBuild" -Wait -PassThru
if($build.ExitCode -ne 0 -or @(Select-String -Path $buildLog -Pattern '\[Release\] Succeeded, 0 errors').Count -ne 2){throw "Check $buildLog"}
$test=Start-Process -WindowStyle Hidden -FilePath $game -WorkingDirectory (Split-Path $game) -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -autotest `"$qa`" -autotest-part edition -logFile `"$playerLog`"" -PassThru
python "$root\Installer\make.py"
if($LASTEXITCODE -ne 0){throw 'Package validation failed'}
if(!$test.WaitForExit(420000)){throw 'Automated player tour did not finish in seven minutes'}
if($test.ExitCode -ne 0 -or !(Select-String -Path $playerLog -Quiet -Pattern '\[AutoTest\] Done\.')){throw "Check $playerLog"}
Select-String -Path $playerLog -Pattern 'Exception:|\[AutoTest\] FAIL|\[AutoTest\] Done' | ForEach-Object Line
Get-ChildItem "$root\Builds" -File | Select-Object Name,Length

