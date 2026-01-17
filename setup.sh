#!/bin/bash
# Financial Agent Setup Script for Linux/macOS
# This script sets up the n8n Financial Automation Agent

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

echo -e "${CYAN}╔════════════════════════════════════════════════════════════════╗${NC}"
echo -e "${CYAN}║  Financial Automation Agent - Setup Script                    ║${NC}"
echo -e "${CYAN}║  imagile-agent-accountant                                      ║${NC}"
echo -e "${CYAN}╚════════════════════════════════════════════════════════════════╝${NC}"
echo ""

# Check prerequisites
echo -e "${YELLOW}[1/6] Checking prerequisites...${NC}"

# Check Docker
if command -v docker &> /dev/null; then
    echo -e "${GREEN}  ✓ Docker installed${NC}"
else
    echo -e "${RED}  ✗ Docker not found! Please install Docker.${NC}"
    exit 1
fi

# Check Docker running
if docker ps &> /dev/null; then
    echo -e "${GREEN}  ✓ Docker is running${NC}"
else
    echo -e "${RED}  ✗ Docker is not running! Please start Docker.${NC}"
    exit 1
fi

# Check .NET SDK
if command -v dotnet &> /dev/null; then
    DOTNET_VERSION=$(dotnet --version)
    echo -e "${GREEN}  ✓ .NET SDK installed (version $DOTNET_VERSION)${NC}"
else
    echo -e "${RED}  ✗ .NET SDK not found! Please install .NET 8.0 SDK.${NC}"
    echo -e "${YELLOW}    Download from: https://dotnet.microsoft.com/download/dotnet/8.0${NC}"
    exit 1
fi

# Check if .env exists
echo ""
echo -e "${YELLOW}[2/6] Configuring environment variables...${NC}"

if [ -f ".env" ]; then
    echo -e "${YELLOW}  ⚠ .env file already exists${NC}"
    read -p "  Overwrite? (y/N): " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        cp .env.example .env
        echo -e "${GREEN}  ✓ Created .env from template${NC}"
        echo -e "${YELLOW}  ⚠ IMPORTANT: Edit .env with your credentials!${NC}"
    else
        echo -e "${YELLOW}  Skipping .env creation${NC}"
    fi
else
    cp .env.example .env
    echo -e "${GREEN}  ✓ Created .env from template${NC}"
    echo -e "${YELLOW}  ⚠ IMPORTANT: Edit .env with your credentials before running!${NC}"
fi

# Create Excel template
echo ""
echo -e "${YELLOW}[3/6] Creating Excel template...${NC}"

cd FinancialAgent
dotnet restore > /dev/null 2>&1
echo -e "${GREEN}  ✓ NuGet packages restored${NC}"

# Run the Excel template creator
if dotnet script CreateExcelTemplate.cs; then
    echo -e "${GREEN}  ✓ Excel template created${NC}"
else
    echo -e "${YELLOW}  ⚠ Failed to create Excel template. You may need to create it manually.${NC}"
fi
cd ..

# Install Playwright browsers
echo ""
echo -e "${YELLOW}[4/6] Installing Playwright browsers...${NC}"

cd FinancialAgent
dotnet build -c Debug > /dev/null 2>&1

PLAYWRIGHT_SCRIPT="bin/Debug/net8.0/playwright.ps1"
if [ -f "$PLAYWRIGHT_SCRIPT" ]; then
    # Try pwsh first, fall back to powershell
    if command -v pwsh &> /dev/null; then
        pwsh "$PLAYWRIGHT_SCRIPT" install chromium
    elif command -v powershell &> /dev/null; then
        powershell "$PLAYWRIGHT_SCRIPT" install chromium
    else
        echo -e "${YELLOW}  ⚠ PowerShell not found. Playwright will install on first Docker run${NC}"
    fi
    echo -e "${GREEN}  ✓ Chromium browser installed${NC}"
else
    echo -e "${YELLOW}  ⚠ Playwright script not found. It will install on first Docker run${NC}"
fi
cd ..

# Build Docker images
echo ""
echo -e "${YELLOW}[5/6] Building Docker images...${NC}"

if docker-compose build; then
    echo -e "${GREEN}  ✓ Docker images built successfully${NC}"
else
    echo -e "${RED}  ✗ Failed to build Docker images${NC}"
    exit 1
fi

# Summary
echo ""
echo -e "${YELLOW}[6/6] Setup complete!${NC}"
echo ""
echo -e "${GREEN}╔════════════════════════════════════════════════════════════════╗${NC}"
echo -e "${GREEN}║  Next Steps:                                                   ║${NC}"
echo -e "${GREEN}╚════════════════════════════════════════════════════════════════╝${NC}"
echo ""
echo -e "${CYAN}1. Edit .env file with your credentials:${NC}"
echo -e "   ${NC}nano .env${NC}  (or your preferred editor)"
echo ""
echo -e "${CYAN}2. Start the services:${NC}"
echo -e "   ${NC}docker-compose up -d${NC}"
echo ""
echo -e "${CYAN}3. Access n8n at:${NC}"
echo -e "   ${NC}http://localhost:5678${NC}"
echo ""
echo -e "${CYAN}4. Import workflow:${NC}"
echo -e "   ${NC}workflows/weekly-financial-sync.json${NC}"
echo ""
echo -e "${CYAN}5. View logs:${NC}"
echo -e "   ${NC}docker-compose logs -f financial-agent${NC}"
echo ""
echo -e "${YELLOW}For detailed instructions, see README.md${NC}"
echo ""
