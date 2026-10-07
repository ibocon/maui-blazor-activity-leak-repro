param(
    [Parameter(Mandatory)][string]$Serial,
    [switch]$Workaround,
    [int]$Cycles = 5
)

$ErrorActionPreference = 'Stop'
$pkg = 'com.companyname.leakrepro'
$flavor = if ($Workaround) { 'fixed' } else { 'leak' }
$extra = if ($Workaround) { '-p:ApplyWorkaround=true' } else { '-p:ApplyWorkaround=false' }

dotnet build "$PSScriptRoot/LeakRepro.csproj" -f net10.0-android -c Release $extra --artifacts-path "$PSScriptRoot/.artifacts/$flavor"
if ($LASTEXITCODE -ne 0) { throw 'build failed' }

$apk = Get-ChildItem "$PSScriptRoot/.artifacts/$flavor" -Recurse -Filter '*-Signed.apk' | Select-Object -First 1
adb -s $Serial install -r $apk.FullName | Out-Host
adb -s $Serial logcat -c

for ($i = 1; $i -le $Cycles; $i++) {
    adb -s $Serial shell monkey -p $pkg -c android.intent.category.LAUNCHER 1 | Out-Null
    Start-Sleep -Seconds 8
    adb -s $Serial shell input keyevent KEYCODE_BACK   # root page: finishes the Activity, process stays alive
    Start-Sleep -Seconds 2
}
adb -s $Serial shell monkey -p $pkg -c android.intent.category.LAUNCHER 1 | Out-Null
Start-Sleep -Seconds 12

adb -s $Serial logcat -d -s LeakRepro | Select-String 'LEAKREPRO' | Select-Object -Last 3
adb -s $Serial shell dumpsys meminfo $pkg | Select-String 'Activities|Views'
