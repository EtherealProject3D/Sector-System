$ErrorActionPreference='Stop'
$base='https://github.com/EtherealProject3D/Sector-System/releases/download/v0.6.6'
$folder=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP 'Public066Assets')
$hashes=@{zip=$env:ZIP_SHA;msi=$env:MSI_SHA}
foreach($type in 'zip','msi'){
    $name="SectorSystem-v0.6.6-win-x64.$type"
    $path=Join-Path $folder.FullName $name
    foreach($suffix in '', '.sha256'){
        curl.exe --fail --silent --show-error --location --retry 2 --max-time 100 --output ($path+$suffix) "$base/$name$suffix"
        if($LASTEXITCODE){throw "Public download failed for $name$suffix."}
    }
    if((Get-FileHash -LiteralPath $path).Hash -ne $hashes[$type] -or
       (Get-Content -LiteralPath ($path+'.sha256') -Raw).Trim() -cne ($hashes[$type]+'  '+$name)){
        throw "Public package verification failed for $type."
    }
    "PASS: Public $type and its checksum match the verified package."
}
$out=Join-Path $folder.FullName 'Extracted'
$zip=Join-Path $folder.FullName 'SectorSystem-v0.6.6-win-x64.zip'
Expand-Archive -LiteralPath $zip -DestinationPath $out
python scripts/release_zip.py $zip --sha256 $env:ZIP_SHA --extracted $out
if($LASTEXITCODE){throw 'The public ZIP did not match the extracted files.'}
$msi=Join-Path $folder.FullName 'SectorSystem-v0.6.6-win-x64.msi'
$setup=Start-Process msiexec.exe -ArgumentList ('/i "'+$msi+'" /qn /norestart') -Wait -PassThru
if($setup.ExitCode -ne 0){throw "Public MSI installation failed with $($setup.ExitCode)."}
$installed=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\SectorSystem\SectorSystem.exe'
$identity='0.6.6+c6edc89fe8a772dbc5e640420452b1e345fe0808'
foreach($exe in @((Join-Path $out 'SectorSystem.exe'),$installed)){
    $sample=./scripts/Measure-Performance.ps1 -Executable $exe -Trials 1 -StartupOnly | ConvertFrom-Json
    if($sample.Build -cne $identity -or !$sample.Trials[0].StartupReadyMs){throw 'The public build did not render with the expected commit.'}
    "PASS: Public application rendered as $($sample.Build)."
}
