$ErrorActionPreference='Stop'
$repo='EtherealProject3D/Sector-System'
if($env:GITHUB_REPOSITORY -cne $repo){throw 'Unexpected publication repository.'}
$tag='v0.6.6'
$target='c6edc89fe8a772dbc5e640420452b1e345fe0808'
$tagRef='refs/tags/v0.6.6^{}'
$refs=git ls-remote origin $tagRef
if($LASTEXITCODE -ne 0 -or $refs -notcontains ($target+[char]9+$tagRef)){throw 'The stable tag differs from the verified artifacts.'}
git fetch --no-tags origin main
if($LASTEXITCODE){throw 'Could not verify main.'}
git merge-base --is-ancestor $target origin/main
if($LASTEXITCODE){throw 'The stable build is not in main history.'}
git diff --quiet $target origin/main -- src tests scripts installer .github
if($LASTEXITCODE){throw 'Main differs from the verified build inputs.'}
$api="https://api.github.com/repos/$repo/releases"
$h=@{Authorization=('Bearer '+$env:GH_TOKEN);Accept='application/vnd.github+json';'User-Agent'='SectorRelease';'X-GitHub-Api-Version'='2022-11-28'}
$latest=Invoke-RestMethod -Uri "$api/latest" -Headers $h
if($latest.tag_name -notin 'v0.6.5',$tag){throw 'The latest release changed unexpectedly.'}
$files=foreach($type in 'zip','msi'){
    $base="SectorSystem-$tag-win-x64.$type"
    $asset=Get-Item -LiteralPath (Join-Path "accepted/$type" $base)
    $sum=Get-Item -LiteralPath ($asset.FullName+'.sha256')
    $hash=(Get-FileHash -LiteralPath $asset.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    if((Get-Content -LiteralPath $sum.FullName -Raw).Trim() -cne ($hash+'  '+$base)){throw "Original Actions checksum failed for $base."}
    "$type=$hash"|Add-Content -LiteralPath $env:GITHUB_OUTPUT
    $asset
    $sum
}
$notes=(
 '## Fixes','',
 '- Updates keep downloading while data is arriving. A stalled transfer or a timed-out GitHub request now gets a specific message.',
 '- Sector opens the native item menu after the right-click event returns. This addresses the menu loop seen in Properties crash reports.','',
 '## Downloads','',
 '- **Windows x64 MSI** for a per-user installation.',
 '- **Windows x64 ZIP** for portable use. Use **Extract All** in File Explorer, then launch **SectorSystem.exe**.','',
 'Both packages include SHA-256 checksum files. For an existing installation, open **Settings → About Sector → Check for updates**.'
) -join [char]10
$list=Invoke-RestMethod -Uri ($api+'?per_page=100') -Headers $h
$release=$list|Where-Object tag_name -ceq $tag|Select-Object -First 1
if(!$release){
    $draft=@{tag_name=$tag;target_commitish=$target;name="Sector System $tag";body=$notes;draft=$true;prerelease=$false;make_latest='false'}|ConvertTo-Json -Depth 5
    $release=Invoke-RestMethod -Uri $api -Method Post -Headers $h -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($draft))
}
if($release.prerelease -or $release.tag_name -cne $tag -or $release.target_commitish -cne $target){throw 'Unexpected release version or target.'}
$upload=($release.upload_url -split '\{')[0]
if(([Uri]$upload).Host -cne 'uploads.github.com'){throw 'Unexpected asset upload host.'}
$existing=Invoke-RestMethod -Uri $release.assets_url -Headers $h
foreach($file in $files){
    $digest='sha256:'+(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $entry=$existing|Where-Object name -ceq $file.Name|Select-Object -First 1
    if(!$entry){
        if(!$release.draft){throw 'A public download would be modified.'}
        $type=switch($file.Extension){'.zip'{'application/zip'} '.msi'{'application/octet-stream'} default{'text/plain'}}
        $uri=$upload+'?name='+[Uri]::EscapeDataString($file.Name)
        $entry=Invoke-RestMethod -Uri $uri -Headers $h -Method Post -ContentType $type -InFile $file.FullName -TimeoutSec 150
    }
    if($entry.digest -cne $digest -or $entry.state -cne 'uploaded' -or $entry.size -ne $file.Length){throw "GitHub did not receive $($file.Name) intact."}
    "Verified $($file.Name) $digest"
}
$current=Invoke-RestMethod -Uri $release.assets_url -Headers $h
if($current.Count -ne 4){throw 'The release does not have exactly four verified assets.'}
if($release.draft){
    $body=@{draft=$false;prerelease=$false;make_latest='true'}|ConvertTo-Json -Compress
    $release=Invoke-RestMethod -Uri "$api/$($release.id)" -Method Patch -Headers $h -ContentType 'application/json' -Body $body
}
if($release.draft -or $release.prerelease -or !$release.published_at){throw 'Publication did not return a public stable release.'}
"Published $($release.html_url)"
