# Financial Agent Setup Script for Windows (PowerShell)
# This script sets up the n8n Financial Automation Agent

Write-Host "╔════════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  Financial Automation Agent - Setup Script                    ║" -ForegroundColor Cyan
Write-Host "║  imagile-agent-accountant                                      ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check prerequisites
Write-Host "[1/6] Checking prerequisites..." -ForegroundColor Yellow

# Check Docker
try {
    docker --version | Out-Null
    Write-Host "  ✓ Docker installed" -ForegroundColor Green
} catch {
    Write-Host "  ✗ Docker not found! Please install Docker Desktop." -ForegroundColor Red
    exit 1
}

# Check Docker running
try {
    docker ps | Out-Null
    Write-Host "  ✓ Docker is running" -ForegroundColor Green
} catch {
    Write-Host "  ✗ Docker is not running! Please start Docker Desktop." -ForegroundColor Red
    exit 1
}

# Check .NET SDK
try {
    $dotnetVersion = dotnet --version
    Write-Host "  ✓ .NET SDK installed (version $dotnetVersion)" -ForegroundColor Green
} catch {
    Write-Host "  ✗ .NET SDK not found! Please install .NET 8.0 SDK." -ForegroundColor Red
    Write-Host "    Download from: https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Yellow
    exit 1
}

# Check if .env exists
Write-Host ""
Write-Host "[2/6] Configuring environment variables..." -ForegroundColor Yellow

if (Test-Path ".env") {
    Write-Host "  ⚠ .env file already exists" -ForegroundColor Yellow
    $overwrite = Read-Host "  Overwrite? (y/N)"
    if ($overwrite -ne "y") {
        Write-Host "  Skipping .env creation" -ForegroundColor Yellow
    } else {
        Copy-Item ".env.example" ".env"
        Write-Host "  ✓ Created .env from template" -ForegroundColor Green
        Write-Host "  ⚠ IMPORTANT: Edit .env with your credentials!" -ForegroundColor Yellow
    }
} else {
    Copy-Item ".env.example" ".env"
    Write-Host "  ✓ Created .env from template" -ForegroundColor Green
    Write-Host "  ⚠ IMPORTANT: Edit .env with your credentials before running!" -ForegroundColor Yellow
}

# Create Excel template
Write-Host ""
Write-Host "[3/6] Creating Excel template..." -ForegroundColor Yellow

Push-Location FinancialAgent
try {
    dotnet restore | Out-Null
    Write-Host "  ✓ NuGet packages restored" -ForegroundColor Green

    # Run the Excel template creator
    dotnet script CreateExcelTemplate.cs
    Write-Host "  ✓ Excel template created" -ForegroundColor Green
} catch {
    Write-Host "  ✗ Failed to create Excel template: $_" -ForegroundColor Red
    Write-Host "  You may need to create it manually later" -ForegroundColor Yellow
} finally {
    Pop-Location
}

# Install Playwright browsers
Write-Host ""
Write-Host "[4/6] Installing Playwright browsers..." -ForegroundColor Yellow

Push-Location FinancialAgent
try {
    # Build the project first
    dotnet build -c Debug | Out-Null

    # Install Chromium
    $playwrightScript = "bin\Debug\net8.0\playwright.ps1"
    if (Test-Path $playwrightScript) {
        & $playwrightScript install chromium
        Write-Host "  ✓ Chromium browser installed" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ Playwright script not found. Run manually after first build:" -ForegroundColor Yellow
        Write-Host "    cd FinancialAgent && pwsh bin/Debug/net8.0/playwright.ps1 install chromium" -ForegroundColor Yellow
    }
} catch {
    Write-Host "  ⚠ Playwright installation will complete on first Docker run" -ForegroundColor Yellow
} finally {
    Pop-Location
}

# Build Docker images
Write-Host ""
Write-Host "[5/6] Building Docker images..." -ForegroundColor Yellow

try {
    docker-compose build
    Write-Host "  ✓ Docker images built successfully" -ForegroundColor Green
} catch {
    Write-Host "  ✗ Failed to build Docker images: $_" -ForegroundColor Red
    exit 1
}

# Summary
Write-Host ""
Write-Host "[6/6] Setup complete!" -ForegroundColor Yellow
Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║  Next Steps:                                                   ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""
Write-Host "1. Edit .env file with your credentials:" -ForegroundColor Cyan
Write-Host "   notepad .env" -ForegroundColor White
Write-Host ""
Write-Host "2. Start the services:" -ForegroundColor Cyan
Write-Host "   docker-compose up -d" -ForegroundColor White
Write-Host ""
Write-Host "3. Access n8n at:" -ForegroundColor Cyan
Write-Host "   http://localhost:5678" -ForegroundColor White
Write-Host ""
Write-Host "4. Import workflow:" -ForegroundColor Cyan
Write-Host "   workflows/weekly-financial-sync.json" -ForegroundColor White
Write-Host ""
Write-Host "5. View logs:" -ForegroundColor Cyan
Write-Host "   docker-compose logs -f financial-agent" -ForegroundColor White
Write-Host ""
Write-Host "For detailed instructions, see README.md" -ForegroundColor Yellow
Write-Host ""
