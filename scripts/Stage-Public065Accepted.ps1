$ErrorActionPreference='Stop'
$repo='EtherealProject3D/Sector-System'
if($env:GITHUB_REPOSITORY -cne $repo){throw 'Unexpected repository.'}
$headers=@{Authorization=('Bearer '+$env:GH_TOKEN);Accept='application/vnd.github+json';'User-Agent'='SectorRelease';'X-GitHub-Api-Version'='2022-11-28'}
$api="https://api.github.com/repos/$repo"
$release=Invoke-RestMethod -Uri "$api/releases/479053640" -Headers $headers
if(!$release.draft -or $release.prerelease -or $release.tag_name -cne 'v0.6.5' -or
    $release.target_commitish -cne 'cb3f001e91f5ba0277ddf8235395e993bbcdbe24'){throw 'Unexpected draft release state.'}
$upload=($release.upload_url -split '\{')[0]
if(([Uri]$upload).Host -cne 'uploads.github.com'){throw 'Unexpected asset upload host.'}
$older=@{zip='03529a8586f4c4ba5614680bcd7ed81dde00040dcb2aac1288eeb0d1c0eb5c64';msi='0d71440171aade5d66f6a8a16740e7c6d0c561b4a2e45a9ba1c1996151176d40'}
$existing=@(Invoke-RestMethod -Uri $release.assets_url -Headers $headers)
foreach($type in 'zip','msi'){
    $name="SectorSystem-v0.6.5-win-x64.$type"
    $path=Join-Path "accepted/$type" $name
    $file=Get-Item -LiteralPath $path
    $expected=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    if((Get-Content -LiteralPath ($file.FullName+'.sha256') -Raw).Trim() -cne ($expected+'  '+$name)){throw "Original Actions checksum failed for $name."}
    if($type -eq 'zip' -and $expected -cne 'd975806afa00a5add6198232c73c2df5fa19a6f7fbd1d0f654a966f82a63e960'){throw 'ZIP is not the one recorded in the original Actions job.'}
    foreach($suffix in '', '.sha256'){
        $item=Get-Item -LiteralPath ($file.FullName+$suffix)
        $digest='sha256:'+(Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $asset=$existing|Where-Object name -ceq $item.Name|Select-Object -First 1
        if($asset -and ($asset.digest -cne $digest -or $asset.state -ne 'uploaded')){
            $ownOldHash=if(!$suffix){$older[$type]}else{
                [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
                    [Text.Encoding]::ASCII.GetBytes($older[$type]+'  '+$name+[char]13+[char]10))).ToLowerInvariant()
            }
            $allowed=@('sha256:'+$ownOldHash)
            if($suffix){
                $allowed+=('sha256:'+([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
                    [Text.Encoding]::ASCII.GetBytes($older[$type]+'  '+$name+[char]10))).ToLowerInvariant()))
            }
            if($asset.digest -notin $allowed -and !($asset.state -eq 'starter' -and $asset.size -eq 0)){
                throw "Refusing to replace an unexpected draft asset $($item.Name)."
            }
            $null=Invoke-RestMethod -Uri "$api/releases/assets/$($asset.id)" -Method Delete -Headers $headers
            $asset=$null
        }
        if(!$asset){
            $url=$upload+'?name='+[Uri]::EscapeDataString($item.Name)
            $kind=if($suffix){'text/plain'}elseif($type -eq 'zip'){'application/zip'}else{'application/octet-stream'}
            $asset=Invoke-RestMethod -Uri $url -Headers $headers -Method Post -ContentType $kind -InFile $item.FullName -TimeoutSec 150
        }
        if($asset.state -ne 'uploaded' -or $asset.size -ne $item.Length -or $asset.digest -cne $digest){throw "GitHub verification failed for $($item.Name)."}
        "Verified Actions artifact and staged release asset $($item.Name) $digest $($item.Length) bytes."
    }
}
