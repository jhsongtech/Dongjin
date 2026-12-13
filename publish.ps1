# 배포용 Dongjin.exe 만들기
# 결과: publish\Dongjin.exe 파일 하나. .NET 런타임이 exe 안에 들어 있어서
#       사용하는 PC에는 .NET을 따로 설치할 필요가 없다. 이 파일만 복사해서 실행하면 된다.
#
# 이 스크립트를 돌리는 개발 PC에는 .NET 10 SDK가 필요하다.
#   https://dotnet.microsoft.com/download/dotnet/10.0

$ErrorActionPreference = 'Stop'

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
$localSdk = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet-sdk10\dotnet.exe'
if (Test-Path $localSdk) { $dotnet = $localSdk }
if (-not $dotnet) { throw '.NET 10 SDK를 찾을 수 없습니다. https://dotnet.microsoft.com/download/dotnet/10.0 에서 설치하세요.' }

& $dotnet publish "$PSScriptRoot\Dongjin\Dongjin.csproj" -c Release -o "$PSScriptRoot\publish"
if ($LASTEXITCODE -ne 0) { throw "빌드 실패 (exit $LASTEXITCODE)" }

Write-Host ''
Write-Host "완료: $PSScriptRoot\publish\Dongjin.exe"
