# EXAM_STUDIO.exe (Windows) 를 만드는 스크립트
#   powershell -ExecutionPolicy Bypass -File build_exe.ps1
# 결과: ..\dist\EXAM_STUDIO.exe  (단일 파일, 설치 불필요)
$ErrorActionPreference = "Stop"

Push-Location $PSScriptRoot
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Error ".NET SDK 8 이 필요합니다 — https://dotnet.microsoft.com/download/dotnet/8.0"
    }

    dotnet publish ExamStudio.csproj `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -o ..\dist

    $exe = Join-Path (Resolve-Path ..\dist) "EXAM_STUDIO.exe"
    if (Test-Path $exe) {
        $size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
        Write-Host "OK  $exe  ($size MB)" -ForegroundColor Green
    } else {
        Write-Error "EXAM_STUDIO.exe 를 찾지 못했습니다"
    }
}
finally {
    Pop-Location
}
