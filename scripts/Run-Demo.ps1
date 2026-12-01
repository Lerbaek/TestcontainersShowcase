#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('1', '2', '3', '4', 'All')]
    [string] $Stage = 'All',
    [ValidateSet('public', IgnoreCase = $false)]
    [string] $Profile
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -LiteralPath (Join-Path $repository 'demo-images.json') -Raw | ConvertFrom-Json

if ([string]::IsNullOrWhiteSpace($Profile)) {
    $Profile = $env:SHOWCASE_IMAGE_PROFILE
}

if ([string]::IsNullOrWhiteSpace($Profile)) {
    $Profile = $manifest.defaultProfile
}

if ($Profile -cne 'public' -or $null -eq $manifest.profiles.PSObject.Properties[$Profile]) {
    throw "Unknown image profile '$Profile'. Choose public."
}

$projects = [ordered]@{
    '1' = 'tests\01.ContainerBasics\ContainerBasics.Tests.csproj'
    '2' = 'tests\02.ServiceMethod\ServiceMethod.Tests.csproj'
    '3' = 'tests\03.HttpService\HttpService.Tests.csproj'
    '4' = 'tests\04.EndToEnd\EndToEnd.Tests.csproj'
}

$selectedStages = if ($Stage -eq 'All') { $projects.Keys } else { @($Stage) }
$previousProfile = $env:SHOWCASE_IMAGE_PROFILE
Push-Location $repository

try {
    $env:SHOWCASE_IMAGE_PROFILE = $Profile

    foreach ($number in $selectedStages) {
        $description = if ($number -eq '1') { 'standalone public images' } else { "profile: $Profile" }
        Write-Host "`n=== Stage $number ($description) ==="
        $timer = [System.Diagnostics.Stopwatch]::StartNew()

        if ($number -eq '4') {
            $apiImage = "testcontainers-showcase-api:$Profile"
            & docker image inspect $apiImage *> $null

            if ($LASTEXITCODE -ne 0) {
                throw "Local API image '$apiImage' is unavailable. Ensure Docker is running, then run: pwsh -File .\scripts\Prepare-Demo.ps1 -Profile $Profile"
            }
        }

        $project = Join-Path $repository $projects[$number]
        & dotnet test --project $project --no-build --no-restore --output Detailed --show-stdout All

        if ($LASTEXITCODE -ne 0) {
            throw "Stage $number failed (exit code $LASTEXITCODE). Stopping the demo."
        }

        Write-Host ("Stage {0}: {1:N1} seconds." -f $number, $timer.Elapsed.TotalSeconds)
    }
}
finally {
    $env:SHOWCASE_IMAGE_PROFILE = $previousProfile
    Pop-Location
}
