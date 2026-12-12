$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Run in the disposable hosted Windows 11 VM.'}
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
function Wait-For($description,[scriptblock]$probe,[int]$seconds=30){
    $deadline=[DateTime]::UtcNow.AddSeconds($seconds)
    do{
        $result=& $probe
        if($result){return $result}
        Start-Sleep -Milliseconds 250
    }while([DateTime]::UtcNow -lt $deadline)
    throw "Timed out waiting for $description."
}
$folder=Join-Path $env:RUNNER_TEMP 'PublicSectorAssets'
$name='SectorSystem-v0.6.5-win-x64.zip'
$zip=Join-Path $folder $name
$dest=(New-Item -ItemType Directory -Path (Join-Path $folder 'ExplorerOutput')).FullName
$shell=New-Object -ComObject Shell.Application
$entry=$shell.NameSpace($folder).ParseName($name)
$inside=$shell.NameSpace($zip)
$shown=@($inside.Items() | ForEach-Object {[IO.Path]::GetFileName($_.Path)})
foreach($required in 'SectorSystem.exe','Assets','Views'){if($shown -notcontains $required){throw "Explorer omitted $required in the public ZIP."}}
$verb=$entry.Verbs() | Where-Object {([string]$_.Name).Replace('&','') -match '^Extract All(?:\s|\.|\u2026|$)'} | Select-Object -First 1
if(!$verb){throw 'No native Extract All command.'}
$desktop=[Windows.Automation.AutomationElement]::RootElement
$all=[Windows.Automation.Condition]::TrueCondition
$child=[Windows.Automation.TreeScope]::Children
$desc=[Windows.Automation.TreeScope]::Descendants
$old=@($desktop.FindAll($child,$all)|ForEach-Object{$_.Current.NativeWindowHandle})
$verb.DoIt()
$wizard=Wait-For 'actual Explorer Extract All window' {
    $desktop.FindAll($child,$all)|Where-Object{$_.Current.NativeWindowHandle -notin $old -and $_.Current.Name -like 'Extract Compressed*'}|Select-Object -First 1
}
$type=[Windows.Automation.AutomationElement]::ControlTypeProperty
$name=[Windows.Automation.AutomationElement]::NameProperty
$editCondition=[Windows.Automation.PropertyCondition]::new($type,[Windows.Automation.ControlType]::Edit)
$edit=Wait-For 'the destination box inside Explorer' {
    $wizard.FindFirst($desc,$editCondition)
} 12
$value=$edit.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
$value.SetValue($dest)
if($value.Current.Value -cne $dest){throw 'Could not set the Explorer destination.'}
$buttonCondition=[Windows.Automation.PropertyCondition]::new($name,'Extract')
$button=Wait-For 'the Explorer Extract button' { $wizard.FindFirst($desc,$buttonCondition) } 12
$button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
$null=Wait-For 'all 523 public ZIP files in the Explorer destination' {
    @(Get-ChildItem -LiteralPath $dest -File -Force -Recurse).Count -ge 523
} 70
python scripts/release_zip.py $zip --sha256 d975806afa00a5add6198232c73c2df5fa19a6f7fbd1d0f654a966f82a63e960 --extracted $dest
if($LASTEXITCODE){throw 'Public Explorer extraction differs from the original ZIP.'}
'PASS: Explorer Extract All produced all 523 byte-identical files from the public ZIP.'
