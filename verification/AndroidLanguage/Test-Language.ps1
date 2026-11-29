param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-\d+$')][string]$Serial,
    [string]$Adb = 'adb'
)

# Run on a disposable emulator profile with the APK installed and the app still in English.
# The test adds one 250 ml entry. Existing entries and preferences are never cleared.
$ErrorActionPreference = 'Stop'
$package = 'com.companyname.DrinkWater.Android'
$dumpFile = "/data/local/tmp/drinkwater-language-$PID.xml"

function Invoke-Device {
    $result = & $Adb -s $Serial @args
    if ($LASTEXITCODE) { throw "adb command failed: $($args -join ' ')" }
    return $result
}

$userId = (Invoke-Device shell am get-current-user).Trim()
$activity = (Invoke-Device shell cmd package resolve-activity --brief --user $userId $package | Select-Object -Last 1).Trim()
if (!$activity.StartsWith("$package/")) { throw 'Install the APK in the active emulator profile first.' }

function Start-App { $null = Invoke-Device shell am start --user $userId -n $activity }

function Find-Control([string]$Id, [string]$ExpectedText, [switch]$RequireDescription) {
    for ($attempt = 0; $attempt -lt 8; $attempt++) {
        $status = Invoke-Device shell uiautomator dump $dumpFile
        if (($status -join ' ') -notmatch 'dumped to:') { Start-Sleep -Milliseconds 300; continue }
        [xml]$tree = (Invoke-Device shell cat $dumpFile) -join ''
        $control = $tree.SelectSingleNode("//node[@resource-id='${package}:id/$Id']")
        if ($control -and (!$ExpectedText -or $control.text -ceq $ExpectedText) -and
            (!$RequireDescription -or $control.'content-desc')) { return $control }
        Start-Sleep -Milliseconds 300
    }
    throw "Expected control '$Id' with text '$ExpectedText'. Last value: '$($control.text)'"
}

function Tap-Control([string]$Id) {
    $control = Find-Control $Id
    $bounds = [regex]::Matches($control.bounds, '\d+') | ForEach-Object { [int]$_.Value }
    $null = Invoke-Device shell input tap ([int](($bounds[0] + $bounds[2]) / 2)) ([int](($bounds[1] + $bounds[3]) / 2))
}

try {
    Start-App
    $null = Find-Control 'pageTitle' 'Today'
    # The initial XML has placeholder totals until the asynchronous state load completes.
    $null = Find-Control 'progressBar' -RequireDescription
    $intake = (Find-Control 'consumedText').text
    if ($intake -notmatch '^(\d+) ml$') { throw "Unexpected intake: $intake" }
    $logged = "$([int]$Matches[1] + 250) ml"
    Tap-Control 'add250Button'
    $null = Find-Control 'consumedText' $logged
    Tap-Control 'navProfile'
    Tap-Control 'nameInput'
    $null = Invoke-Device shell input text 'LocaleTest'
    $draft = (Find-Control 'nameInput').text
    if (!$draft.Contains('LocaleTest')) { throw 'Could not create a draft profile name.' }
    $null = Invoke-Device shell input keyevent KEYCODE_BACK
    Tap-Control 'languageSk'
    $null = Find-Control 'pageTitle' 'Profil'
    $null = Find-Control 'nameInput' $draft
    Tap-Control 'navToday'
    $null = Find-Control 'pageTitle' 'Dnes'
    $null = Find-Control 'consumedText' $logged
    $null = Invoke-Device shell am force-stop --user $userId $package
    Start-App
    $null = Find-Control 'pageTitle' 'Dnes'
    $null = Find-Control 'consumedText' $logged
    Tap-Control 'navHistory'
    $null = Find-Control 'pageTitle' 'História'
    Tap-Control 'openInsightsButton'
    $insight = (Find-Control 'insightSummaryText').text
    if ($insight -notmatch '[áäčďéíľňóôŕšťúýž]') { throw "Missing Slovak insight from packaged .NET resources: $insight" }
    $null = Invoke-Device shell input keyevent KEYCODE_BACK
    Tap-Control 'languageEn'
    $null = Find-Control 'pageTitle' 'History'
    Tap-Control 'navToday'
    $null = Find-Control 'pageTitle' 'Today'
    $null = Find-Control 'consumedText' $logged
    Write-Output 'PASS: English first launch, Slovak labels, draft preservation, cold restart and unchanged intake on both switches.'
}
finally {
    $null = Invoke-Device shell rm -f $dumpFile
}
