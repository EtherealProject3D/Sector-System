param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = 'D:\Chat-GPT\Sector System'
$branch = 'feature/fm-000-foundation'
$remote = 'https://github.com/EtherealProject3D/Sector-System.git'
function Invoke-SectorGit {
    param([string[]]$GitArguments)
    & $gitExe -C $root @GitArguments
    if ($LASTEXITCODE -ne 0) { throw "Git failed: $($GitArguments -join ' ')" }
}
function Assert-PlainPath([string]$Path) {
    $part = [IO.Path]::GetFullPath($Path)
    while ($part) {
        if (Test-Path -LiteralPath $part) {
            $item = Get-Item -LiteralPath $part -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Review reparse point before setup: $part"
            }
        }
        $parent = Split-Path -Path $part -Parent
        if ($parent -eq $part) { break }
        $part = $parent
    }
}
function LogoHashes {
    $folder = Join-Path $root 'Logo'
    if (!(Test-Path -LiteralPath $folder -PathType Container)) { throw 'Original Logo folder is missing.' }
    $pending = New-Object 'System.Collections.Generic.Stack[string]'
    $pending.Push($folder)
    while ($pending.Count -gt 0) {
        foreach ($item in Get-ChildItem -LiteralPath $pending.Pop() -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected Logo link: $($item.FullName)" }
            if ($item.PSIsContainer) { $pending.Push($item.FullName) }
            else { [pscustomobject]@{ Path=$item.FullName; Hash=(Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash } }
        }
    }
}
function Assert-Logo($Before) {
    $after = @(LogoHashes)
    if ($after.Count -ne $Before.Count) { throw 'Logo file count changed; stop and review.' }
    foreach ($file in $Before) {
        $found = @($after | Where-Object Path -EQ $file.Path)
        if ($found.Count -ne 1 -or $found[0].Hash -ne $file.Hash) { throw "Logo changed: $($file.Path)" }
    }
}
$gitExe = (Get-Command git.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
Get-Command dotnet -ErrorAction Stop | Out-Null
Assert-PlainPath $root
$before = @(LogoHashes)
if (!$before.Count) { throw 'No original logo files found.' }
$hasGit = Test-Path -LiteralPath (Join-Path $root '.git')
if ($hasGit) {
    Assert-PlainPath (Join-Path $root '.git')
    $origin = Invoke-SectorGit -GitArguments @('remote','get-url','origin')
    if ($origin.TrimEnd('/') -notin @($remote,$remote.Substring(0,$remote.Length-4))) { throw 'Unexpected origin; no changes made.' }
    $tracked = @(Invoke-SectorGit -GitArguments @('status','--porcelain','--untracked-files=no'))
    if ($tracked.Count) { throw 'Tracked work is present. Preserve and reconcile it before continuing.' }
} else {
    $other = @(Get-ChildItem -LiteralPath $root -Force | Where-Object Name -NE 'Logo')
    if ($other.Count) { throw 'Directory contains existing work outside Logo; no initialization performed.' }
}
if ($CheckOnly) {
    Write-Host "Preflight passed: $root; $($before.Count) logo files hashed; existing checkout: $hasGit. No changes made."
    return
}
$log = Join-Path $env:TEMP ('Sector-Resume-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
Start-Transcript -LiteralPath $log | Out-Null
try {
    if (!$hasGit) {
        Invoke-SectorGit -GitArguments @('init','--initial-branch=dev')
        Invoke-SectorGit -GitArguments @('remote','add','origin',$remote)
    }
    Invoke-SectorGit -GitArguments @('fetch','origin')
    # Never allow checkout to replace any original Logo entry.
    $remoteLogo = @(Invoke-SectorGit -GitArguments @('ls-tree','-r','--name-only',"origin/$branch",'--','Logo'))
    if ($remoteLogo.Count) { throw 'Remote branch contains Logo assets; reconcile them explicitly before checkout.' }
    & $gitExe -C $root show-ref --verify --quiet "refs/heads/$branch"
    $branchExists = $LASTEXITCODE
    if ($branchExists -eq 0) { Invoke-SectorGit -GitArguments @('checkout',$branch) }
    elseif ($branchExists -eq 1) { Invoke-SectorGit -GitArguments @('checkout','--track','-b',$branch,"origin/$branch") }
    else { throw 'Unable to inspect local branches.' }
    Invoke-SectorGit -GitArguments @('merge','--ff-only',"origin/$branch")
    Assert-Logo $before
    Write-Host 'Using existing foundation commit:'
    Invoke-SectorGit -GitArguments @('rev-parse','HEAD')
    & (Join-Path $root 'scripts\Verify.ps1') -Launch
    Assert-Logo $before
    Write-Host 'Build and launch completed. Test tabs, navigation, dual panes and settings in the visible window.'
    Write-Host 'No commit, push, main promotion or OneDrive cleanup was performed.'
} finally {
    Stop-Transcript | Out-Null
    Write-Host "Setup/build log: $log"
}

