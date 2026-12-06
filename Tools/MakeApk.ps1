# 안드로이드 테스트 APK 만들기.
# 안드로이드 도구는 한글이 든 폴더에서 동작하지 않으므로, C:\GOFBuild에 복사본을 만들어 그곳에서 Unity를 화면 없이 실행합니다.
# 원본 프로젝트와 게임 저장은 바꾸지 않습니다. 완성된 APK는 원본 프로젝트의 Builds\Android에 놓입니다.
$ErrorActionPreference = 'Stop'
$source = Split-Path -Parent $PSScriptRoot
$target = 'C:\GOFBuild\God_of_Football'
$version = ((Get-Content (Join-Path $source 'ProjectSettings\ProjectVersion.txt'))[0] -split ': ')[1].Trim()
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { Write-Host "Unity $version 을(를) 찾지 못했습니다."; exit 1 }

Write-Host '1/3 복사본을 최신으로 맞추는 중...'
New-Item -ItemType Directory -Force $target | Out-Null
foreach ($name in 'Assets', 'Packages', 'ProjectSettings') {
    robocopy (Join-Path $source $name) (Join-Path $target $name) /MIR /NFL /NDL /NJH /NJS /NP /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { Write-Host "복사하지 못했습니다: $name"; exit 1 }
}
# 휴대폰 구글 로그인용 웹 클라이언트 ID를 빌드가 읽을 수 있게 (APK에는 client_id만 들어가고 client_secret은 들어가지 않음)
$oauth = Join-Path $source 'Local\google-oauth.local.json'
$oauthCopy = Join-Path $target 'Local\google-oauth.local.json'
if (Test-Path $oauth) { New-Item -ItemType Directory -Force (Split-Path $oauthCopy) | Out-Null; Copy-Item $oauth $oauthCopy -Force }
elseif (Test-Path $oauthCopy) { Remove-Item $oauthCopy -Force }

Write-Host '2/3 APK를 만드는 중... (처음에는 아주 오래 걸립니다. 이 창을 닫지 마세요)'
$log = 'C:\GOFBuild\build.log'
$out = Join-Path $target 'Builds\Android'
if (Test-Path $out) { Get-ChildItem $out -Filter *.apk | Remove-Item -Force }
$p = Start-Process -FilePath $unity -ArgumentList '-batchmode', '-quit', '-projectPath', $target, '-buildTarget', 'Android', '-executeMethod', 'MyFootballCareer.EditorTools.TestBuild.BuildApk', '-logFile', $log -PassThru -Wait
$apk = $null
if (Test-Path $out) { $apk = Get-ChildItem $out -Filter *.apk | Select-Object -First 1 }
if ($p.ExitCode -ne 0 -or $null -eq $apk) {
    Write-Host "APK를 만들지 못했습니다. 기록: $log"
    Get-Content $log | Select-String -Pattern 'error|Exception|FAILED' | Select-Object -Last 15
    exit 1
}

# 부품마다 32비트/64비트가 폴더와 맞는지 확인 (섞이면 어떤 휴대폰에서는 켜지지 않음)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($apk.FullName)
$wrong = @()
foreach ($e in $zip.Entries) {
    if ($e.FullName -notlike 'lib/*.so') { continue }
    $stream = $e.Open(); $head = New-Object byte[] 20; $got = 0
    while ($got -lt 20) { $n = $stream.Read($head, $got, 20 - $got); if ($n -le 0) { break }; $got += $n }
    $stream.Dispose()
    $want = if ($e.FullName -like 'lib/arm64-v8a/*') { 183 } else { 40 }
    if ([BitConverter]::ToUInt16($head, 18) -ne $want) { $wrong += $e.FullName }
}
$zip.Dispose()
if ($wrong.Count -gt 0) { Write-Host '부품의 종류가 맞지 않아 멈춥니다:'; $wrong; exit 1 }

Write-Host '3/3 완성된 APK를 옮기는 중...'
$final = Join-Path $source 'Builds\Android'
New-Item -ItemType Directory -Force $final | Out-Null
Copy-Item $apk.FullName $final -Force
Write-Host ("완성: " + (Join-Path $final $apk.Name))
