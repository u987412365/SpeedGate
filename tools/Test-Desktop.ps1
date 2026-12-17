param([Parameter(Mandatory)][string]$File)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Net.Http
$app = Start-Process -FilePath $File -PassThru
$http = [System.Net.Http.HttpClient]::new()
$http.Timeout = [TimeSpan]::FromSeconds(10)
try {
    if (!$app.WaitForInputIdle(30000)) { throw 'App timeout' }
    Start-Sleep -Seconds 3
    $app.Refresh()
    if ($app.MainWindowTitle -ne 'SpeedGate') { throw 'Missing SpeedGate window' }
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
    $combo = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ComboBox))
    if (!$combo) { throw 'Missing adapter selector' }
    $button = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'ApplyLimit'))
    if (!$button -or !$button.Current.IsEnabled) { throw 'Missing process limit control' }
    foreach ($field in @('DownLimit', 'UpLimit')) {
        $inputField = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.PropertyCondition]::new(
                [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $field))
        $value = $inputField.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
        $value.SetValue('12.5')
        if ($value.Current.Value -ne '12.5') { throw "Cannot edit $field" }
    }
    Write-Output 'Verified editable download and upload limits.'
    $seen = $false
    for ($i = 0; $i -lt 25; $i++) {
        # Download a small, public NuGet metadata document inside this process.
        $null = $http.GetStringAsync('https://api.nuget.org/v3/index.json').GetAwaiter().GetResult()
        Start-Sleep -Milliseconds 450
        $nodes = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.Condition]::TrueCondition)
        $names = @($nodes | ForEach-Object { $_.Current.Name })
        if (($names -contains "$PID") -and ($names -contains (Get-Process -Id $PID).ProcessName)) {
            $seen = $true
            break
        }
        if ($names -match ('ProcessRate.*Pid = ' + $PID + ', Name = powershell,')) {
            $seen = $true
            break
        }
    }
    if (!$seen) {
        $names | Where-Object { $_ -match 'ETW|0x[0-9a-f]{8}' }
        throw "Traffic from this process was not detected. UI elements: $($nodes.Count)"
    }
    Write-Output 'Verified live traffic with the test process name and PID.'
} finally {
    $http.Dispose()
    if (!$app.HasExited) {
        $null = $app.CloseMainWindow()
        if (!$app.WaitForExit(12000)) { throw 'App shutdown timeout' }
    }
}
if ($app.ExitCode -ne 0) { throw "Exit code $($app.ExitCode)" }
$sessions = logman query -ets
if ($LASTEXITCODE -ne 0 -or $sessions -match "SpeedGate-$($app.Id)-") { throw 'ETW cleanup failed' }
Write-Output 'Verified normal exit and ETW session cleanup.'
