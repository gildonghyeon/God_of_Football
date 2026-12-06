# 인스타 릴스용 홍보 영상 만들기 (세로 1080x1920, 약 30초).
# 1) C:\GOFBuild\Trailer에 프로젝트 복사본을 만들어 녹화용 PC 실행 파일을 만듭니다 (원본 프로젝트·APK용 복사본은 바꾸지 않음).
# 2) 실행 파일이 홍보용 세이브로 장면을 차례로 띄우며 한 장씩 그림으로 저장합니다 (진짜 저장·서버는 건드리지 않음).
# 3) ffmpeg로 그림과 게임 배경음악을 합쳐 Builds\Trailer\GodOfFootball_reels.mp4를 만듭니다.
$ErrorActionPreference = 'Stop'
$source = Split-Path -Parent $PSScriptRoot
$work = 'C:\GOFBuild\Trailer'
$target = Join-Path $work 'God_of_Football'
$exe = Join-Path $work 'Player\GOF.exe'
$frames = Join-Path $work 'frames'
$version = ((Get-Content (Join-Path $source 'ProjectSettings\ProjectVersion.txt'))[0] -split ': ')[1].Trim()
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
$ffmpeg = (Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if (-not $ffmpeg) { $ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source }
if (-not (Test-Path $unity)) { Write-Host "Unity $version 을(를) 찾지 못했습니다."; exit 1 }
if (-not $ffmpeg) { Write-Host 'ffmpeg를 찾지 못했습니다.'; exit 1 }

Write-Host '1/4 복사본을 최신으로 맞추는 중...'
New-Item -ItemType Directory -Force $target | Out-Null
foreach ($name in 'Assets', 'Packages', 'ProjectSettings') {
    robocopy (Join-Path $source $name) (Join-Path $target $name) /MIR /NFL /NDL /NJH /NJS /NP /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { Write-Host "복사하지 못했습니다: $name"; exit 1 }
}

Write-Host '2/4 녹화용 실행 파일을 만드는 중... (처음에는 오래 걸립니다)'
$log = Join-Path $work 'build.log'
$p = Start-Process -FilePath $unity -ArgumentList '-batchmode', '-quit', '-projectPath', $target, '-buildTarget', 'Win64', '-executeMethod', 'MyFootballCareer.EditorTools.TrailerBuild.Build', "-trailerExe=$exe", '-logFile', $log -PassThru -Wait
if ($p.ExitCode -ne 0 -or -not (Test-Path $exe)) {
    Write-Host "실행 파일을 만들지 못했습니다. 기록: $log"
    Get-Content $log | Select-String -Pattern 'error|Exception|FAILED' | Select-Object -Last 15
    exit 1
}

Write-Host '3/4 장면을 녹화하는 중...'
$key = 'HKCU:\Software\DefaultCompany\God_of_Football'   # PC 실행 파일의 설정 저장 자리 (녹화 전에는 없었으면 끝나고 지움)
$hadKey = Test-Path $key
$runLog = Join-Path $work 'run.log'
$p = Start-Process -FilePath $exe -ArgumentList '-screen-fullscreen', '0', '-screen-width', '720', '-screen-height', '1280', '-popupwindow', '-trailerOut', $frames, '-logFile', $runLog -PassThru
if (-not $p.WaitForExit(900000)) { $p.Kill(); Write-Host '녹화가 15분 안에 끝나지 않아 멈췄습니다.' }
if (-not $hadKey -and (Test-Path $key)) { Remove-Item $key -Recurse -Force }
$count = (Get-ChildItem $frames -Filter 'f*.png' -ErrorAction SilentlyContinue).Count
if ($count -lt 30) { Write-Host "녹화된 장면이 없습니다. 기록: $runLog"; Get-Content $runLog | Select-String -Pattern 'Exception|Error' | Select-Object -Last 15; exit 1 }

Write-Host "4/4 영상으로 합치는 중... ($count 장)"
$outDir = Join-Path $source 'Builds\Trailer'
New-Item -ItemType Directory -Force $outDir | Out-Null
$out = Join-Path $outDir 'GodOfFootball_reels.mp4'
$seconds = [math]::Round($count / 30.0, 2)
$fade = [math]::Max(0, $seconds - 1.5)
& $ffmpeg -y -loglevel error -framerate 30 -i (Join-Path $frames 'f%05d.png') -stream_loop -1 -i (Join-Path $frames 'music.wav') `
    -vf "scale=1080:1920:flags=lanczos,format=yuv420p" -af "volume=0.9,afade=t=out:st=$($fade):d=1.5" `
    -t $seconds -c:v libx264 -preset slow -crf 18 -r 30 -c:a aac -b:a 192k -ar 44100 -movflags +faststart $out
if ($LASTEXITCODE -ne 0) { Write-Host '영상으로 합치지 못했습니다.'; exit 1 }
Write-Host ("완성: " + $out)
