# Run only on a disposable Windows runner with no existing SpeedGate preferences.
param([Parameter(Mandatory)][string]$File)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$preference = Join-Path $env:LOCALAPPDATA 'SpeedGate\adapter.txt'
if (!$env:GITHUB_ACTIONS -or (Test-Path $preference)) { throw 'Requires a clean Actions runner' }

function Find-AdapterList($app) {
    if (!$app.WaitForInputIdle(30000)) { throw 'App timeout' }
    Start-Sleep -Seconds 5
    $app.Refresh()
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
    $combo = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ComboBox))
    $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep -Milliseconds 500
    $items = $combo.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ListItem))
    if ($items.Count -lt 2) { throw 'No selectable active adapter' }
    return $items
}

function Close-TestWindow($app) {
    if (!$app.HasExited) {
        $null = $app.CloseMainWindow()
        if (!$app.WaitForExit(15000)) { throw 'Shutdown timeout' }
    }
    if ($app.ExitCode -ne 0) { throw 'Abnormal exit' }
}

$pattern = [System.Windows.Automation.SelectionItemPattern]::Pattern
$app = Start-Process -FilePath $File -PassThru
try {
    $items = Find-AdapterList $app
    $name = $items[1].Current.Name
    $items[1].GetCurrentPattern($pattern).Select()
    Start-Sleep -Seconds 1
    if (!(Test-Path $preference)) { throw 'Adapter preference not saved' }
} finally {
    Close-TestWindow $app
}
$app = Start-Process -FilePath $File -PassThru
try {
    $items = Find-AdapterList $app
    if ($items[1].Current.Name -ne $name -or !$items[1].GetCurrentPattern($pattern).Current.IsSelected) {
        throw 'Adapter preference not restored'
    }
    $items[0].GetCurrentPattern($pattern).Select()
    Start-Sleep -Seconds 1
    if (Test-Path $preference) { throw 'Automatic selection did not clear preference' }
    Write-Output 'Verified manual selection, restart persistence and automatic reset.'
} finally {
    Close-TestWindow $app
}
