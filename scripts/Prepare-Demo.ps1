#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('public', IgnoreCase = $false)]
    [string] $Profile,
    [switch] $DependenciesOnly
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

$images = $manifest.profiles.PSObject.Properties[$Profile].Value

if ($Profile -cne 'public' -or $null -eq $images) {
    throw "Unknown image profile '$Profile'. Choose public."
}

foreach ($key in @('sqlServer', 'ryuk', 'dotnetSdk', 'aspNetRuntime')) {
    if ([string]::IsNullOrWhiteSpace($images.$key)) {
        throw "Image profile '$Profile' is missing '$key' in demo-images.json."
    }
}

$standaloneImages = $manifest.profiles.public

foreach ($key in @('sqlServer', 'ryuk')) {
    if ([string]::IsNullOrWhiteSpace($standaloneImages.$key)) {
        throw "Stage 1 requires public '$key' in demo-images.json."
    }
}

Push-Location $repository

try {
    $sdk = & dotnet --version

    if ($LASTEXITCODE -ne 0 -or $sdk -notmatch '^10\.0\.') {
        throw 'Install a .NET 10 SDK compatible with global.json, then rerun preparation.'
    }

    $dockerInfo = & docker info --format '{{json .}}' | ConvertFrom-Json

    if ($LASTEXITCODE -ne 0) {
        throw 'Docker is unavailable. Start Docker with Linux containers, then rerun preparation.'
    }

    if ($dockerInfo.OSType -ne 'linux' -or $dockerInfo.Architecture -ne 'x86_64') {
        throw 'This demo requires Linux x64 containers.'
    }

    if ($dockerInfo.MemTotal -lt 4GB) {
        throw 'Docker must report at least 4 GiB available memory. Adjust its allocation before preparation.'
    }

    Write-Host "Preparing standalone public stage 1; stages 2-4 profile: $Profile; SDK: $sdk"

    $requiredImages = @(
        $standaloneImages.sqlServer
        $standaloneImages.ryuk
        $images.sqlServer
        $images.ryuk
        $images.dotnetSdk
        $images.aspNetRuntime
    ) | Select-Object -Unique

    foreach ($image in $requiredImages) {
        & docker pull $image

        if ($LASTEXITCODE -ne 0) {
            throw "Could not pull '$image'. Check stage-1 public and selected-profile registry access; no fallback is used."
        }
    }

    & dotnet restore .\TestcontainersShowcase.slnx

    if ($LASTEXITCODE -ne 0) {
        throw 'Solution restore failed.'
    }

    & dotnet build .\TestcontainersShowcase.slnx --no-restore --nologo

    if ($LASTEXITCODE -ne 0) {
        throw 'Solution build failed.'
    }

    if (-not $DependenciesOnly) {
        $runtime = & docker image inspect $images.aspNetRuntime --format '{{json .Config}}' | ConvertFrom-Json

        if ($LASTEXITCODE -ne 0) {
            throw 'Could not inspect the selected runtime image.'
        }

        $appUid = $runtime.Env | Where-Object { $_ -match '^APP_UID=[1-9][0-9]*$' }

        if ($null -eq $appUid) {
            throw 'The runtime image must define a nonzero APP_UID for the Dockerfile final user.'
        }

        $buildArguments = @(
            'build'
            '--file'
            (Join-Path $repository 'src\BookCatalogue\Dockerfile')
            '--build-arg'
            "SDK_IMAGE=$($images.dotnetSdk)"
            '--build-arg'
            "RUNTIME_IMAGE=$($images.aspNetRuntime)"
            '--tag'
            "testcontainers-showcase-api:$Profile"
            $repository
        )

        & docker @buildArguments

        if ($LASTEXITCODE -ne 0) {
            throw "API image build failed for profile '$Profile'."
        }

        Write-Host "Prepared testcontainers-showcase-api:$Profile ($appUid)."
    }
}
finally {
    Pop-Location
}
