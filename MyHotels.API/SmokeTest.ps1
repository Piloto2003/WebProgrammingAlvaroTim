param([string]$BaseUrl = "https://localhost:7215")
$ErrorActionPreference = 'Stop'
function Test-ApiStatus([string]$Path, [int[]]$Expected) {
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri "$BaseUrl$Path"
        $status = [int]$response.StatusCode
    } catch {
        if (-not $_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
    }
    if ($Expected -notcontains $status) { throw "$Path returned $status. Expected $Expected." }
    Write-Output "PASS $status $Path"
}
Test-ApiStatus '/health' 200
Test-ApiStatus '/swagger/v1/swagger.json' 200
Test-ApiStatus '/api/auth/me' 401
Test-ApiStatus '/api/accommodations?page=0' 400
Test-ApiStatus '/api/hotels' 200
Test-ApiStatus '/api/categories' 200
Test-ApiStatus '/api/accommodations' 200
Test-ApiStatus '/api/accommodations/featured' @(200,404)
