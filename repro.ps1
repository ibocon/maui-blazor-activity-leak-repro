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
adb -s $Serial shell am force-stop $pkg
adb -s $Serial logcat -c

function Start-App {
    adb -s $Serial shell monkey -p $pkg -c android.intent.category.LAUNCHER 1 | Out-Null
    for ($t = 0; $t -lt 20; $t++) {
        Start-Sleep -Seconds 1
        if ((adb -s $Serial shell "dumpsys window | grep mCurrentFocus") -match $pkg) { return }
    }
    throw 'repro app never reached the foreground'
}

for ($i = 1; $i -le $Cycles; $i++) {
    Start-App
    Start-Sleep -Seconds 6
    $focus = adb -s $Serial shell "dumpsys window | grep mCurrentFocus"
    if ($focus -notmatch $pkg) { throw "foreground is not the repro app, refusing to send input: $focus" }
    adb -s $Serial shell input keyevent KEYCODE_BACK   # root page: finishes the Activity, process stays alive
    Start-Sleep -Seconds 2
}
Start-App
Start-Sleep -Seconds 18

adb -s $Serial logcat -d -s LeakRepro | Select-String 'LEAKREPRO' | Select-Object -Last 3
adb -s $Serial shell dumpsys meminfo $pkg | Select-String 'Activities|Views'
