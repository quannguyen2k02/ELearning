<#
  Build giao diện Vue + publish API thành một thư mục duy nhất để copy lên IIS.
  Cách dùng (PowerShell, chạy ở thư mục gốc repo):  .\deploy\publish-iis.ps1 -Output .\publish
  Yêu cầu: .NET 9 SDK và Node 20+ trên máy build.
#>
param([string]$Output = ".\publish")

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Write-Host "1/3 Build giao diện Vue..."
Push-Location "$root\client"
try {
    npm install
    if ($LASTEXITCODE -ne 0) { throw "npm install thất bại" }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build thất bại" }
}
finally { Pop-Location }

Write-Host "2/3 Publish API..."
dotnet publish "$root\src\ELearning.API\ELearning.API.csproj" -c Release -o $Output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish thất bại" }

Write-Host "3/3 Copy giao diện vào wwwroot..."
$www = Join-Path $Output "wwwroot"
if (Test-Path $www) { Remove-Item $www -Recurse -Force }
Copy-Item "$root\client\dist" $www -Recurse

Write-Host "Xong. Copy nội dung thư mục '$Output' lên thư mục website trên IIS."
Write-Host "Nhớ tạo appsettings.Production.json trên server (xem docs/DEPLOY_IIS.md)."
