<#
Starts MMS against a new isolated review database filled with synthetic records.
Never opens the development database. Press Ctrl+C to stop both servers.
With -Test, runs the browser tests in tests/browser and stops. Other arguments go to Playwright.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Directory = (Join-Path $env:LOCALAPPDATA ("MMS\QA\Batch5-" + (Get-Date -Format "yyyyMMdd-HHmmss"))),
    [string]$Certificate = (Join-Path $env:LOCALAPPDATA "MMS\tls\localhost.pem"),
    [switch]$Test,
    [Parameter(ValueFromRemainingArguments)][string[]]$TestArguments
)
$ErrorActionPreference = "Stop"
if ($TestArguments -and -not $Test) { throw "Unknown argument: $TestArguments. Only -Test accepts more arguments." }
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$Directory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Directory)
$database = Join-Path $Directory "qa.db"

if (-not (Test-Path $Certificate)) { throw "Export the development certificate first. See README section 4.3." }
if ($Directory.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { throw "Choose a directory outside the repository." }
foreach ($port in 7180, 5173) {
    if (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue) {
        throw "Port $port is in use. Stop the other MMS instance first."
    }
}

$names = "Database__Path", "MMS_DEV_CERT", "NODE_EXTRA_CA_CERTS", "ASPNETCORE_ENVIRONMENT", "ASPNETCORE_URLS",
    "Bootstrap__FullName", "Bootstrap__Email", "Bootstrap__Password", "MMS_QA_PASSWORD", "Monitoring__IntervalSeconds"
$previous = @{}
foreach ($name in $names) { $previous[$name] = [Environment]::GetEnvironmentVariable($name) }
$servers = @()

function Invoke-Step([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program $($Arguments -join ' ') failed." }
}

Push-Location $root
try {
    $new = -not (Test-Path $database)
    $secretFile = Join-Path $Directory "review-password.txt"
    if (-not $new -and -not (Test-Path $secretFile)) { throw "$Directory is not a review directory." }
    New-Item -ItemType Directory -Force $Directory | Out-Null

    $env:Database__Path = $database
    $env:MMS_DEV_CERT = $Certificate
    $env:NODE_EXTRA_CA_CERTS = $Certificate
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:ASPNETCORE_URLS = "https://localhost:7180"
    # New simulated readings appear while someone is looking.
    $env:Monitoring__IntervalSeconds = "15"

    Invoke-Step dotnet @("build", "MMS.slnx", "-v", "q", "--nologo")
    Invoke-Step dotnet @("ef", "database", "update", "--project", "src/backend", "--no-build")
    if ($new) {
        # A random local password. It protects synthetic data only and stays outside the repository.
        [Guid]::NewGuid().ToString("N").Substring(0, 20) | Set-Content -Encoding ascii $secretFile
    }
    $env:MMS_QA_PASSWORD = (Get-Content $secretFile).Trim()
    if ($new) {
        $env:Bootstrap__FullName = "Rana Haddad"
        $env:Bootstrap__Email = "admin@mms.example"
        $env:Bootstrap__Password = $env:MMS_QA_PASSWORD
        Invoke-Step dotnet @("run", "--project", "src/backend", "--no-build", "--no-launch-profile", "--", "--bootstrap-admin")
    }
    Remove-Item Env:Bootstrap__FullName, Env:Bootstrap__Email, Env:Bootstrap__Password -ErrorAction SilentlyContinue

    $servers += Start-Process dotnet -PassThru -NoNewWindow -ArgumentList "run --project src/backend --no-build --no-launch-profile" `
        -RedirectStandardOutput (Join-Path $Directory "api.log") -RedirectStandardError (Join-Path $Directory "api-error.log")
    $servers += Start-Process node -PassThru -NoNewWindow -WorkingDirectory (Join-Path $root "src/frontend") `
        -ArgumentList "node_modules/vite/bin/vite.js" `
        -RedirectStandardOutput (Join-Path $Directory "web.log") -RedirectStandardError (Join-Path $Directory "web-error.log")

    if ($new) {
        Invoke-Step node @((Join-Path $PSScriptRoot "seed.mjs"))
        Invoke-Step dotnet @("run", "--project", "src/backend", "--no-build", "--no-launch-profile", "--", "--setup-sensors")
        Invoke-Step node @((Join-Path $PSScriptRoot "readings.mjs"))
    }

    if ($Test) {
        Set-Location (Join-Path $root "tests/browser")
        Invoke-Step npm.cmd @("ci", "--ignore-scripts", "--no-fund")
        Invoke-Step npx.cmd (@("playwright", "test") + $TestArguments)
        Write-Host "The synthetic data of this run is in $Directory. Delete the folder when it is no longer needed."
        return
    }

    Write-Host ""
    Write-Host "MMS review: https://localhost:5173/"
    Write-Host "Database:   $database"
    Write-Host "Password:   stored in $secretFile"
    Write-Host "Accounts:   admin@mms.example, supervisor@mms.example, technician@mms.example"
    Write-Host "Press Ctrl+C to stop."
    while (-not ($servers | Where-Object HasExited)) { Start-Sleep -Seconds 1 }
    throw "A server stopped. Check the logs in $Directory."
}
finally {
    foreach ($server in $servers) {
        # dotnet run starts the API as a child process.
        if (-not $server.HasExited) { taskkill /PID $server.Id /T /F | Out-Null }
    }
    foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $previous[$name]) }
    Pop-Location
}
