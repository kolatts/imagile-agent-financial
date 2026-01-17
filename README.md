# Financial Automation Agent with n8n

Automated weekly financial reconciliation system that retrieves bank statements, invoices from multiple sources, and performs expense matching using Claude AI and .NET.

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                     Docker Compose Stack                         │
├─────────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌──────────────────────────────────────────┐  │
│  │   n8n       │  │  .NET Financial Agent Service            │  │
│  │ (port 5678) │  │  - ASP.NET Core Web API (port 5000)      │  │
│  │  Scheduler  │──│  - Claude API (tool use pattern)         │  │
│  │             │  │  - Playwright .NET (headed browser)      │  │
│  └─────────────┘  │  - ClosedXML (Excel manipulation)        │  │
│                   │  - Azure Cost Management API             │  │
│                   └──────────────────────────────────────────┘  │
│                                                                  │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │  Shared Volume: /accounting                               │   │
│  │  Host: C:/Users/kolat/OneDrive - Imagile/Accounting       │   │
│  └──────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
```

## How It Works

1. **n8n** runs weekly schedule (Sunday 6 PM), triggers POST to .NET agent service
2. **.NET Agent Service** receives request, starts agentic loop with Claude API
3. **Claude** decides which actions to take, returns tool_use blocks
4. **.NET executes tools** via Playwright (browser), ClosedXML (Excel), or Azure API
5. **Tool results** sent back to Claude for next decision
6. **MFA handling**: Visible browser window opens, console displays banner when MFA needed
7. **Final output**: Excel file updated with reconciliation report

## Features

- **Automated Bank Statement Retrieval**: Logs into US Bank and downloads recent transactions
- **Invoice Collection**: Retrieves invoices from Claude.ai and Azure
- **Interactive MFA Support**: Visible browser window with console prompts for manual MFA entry
- **Excel-Based Storage**: Single workbook with Transactions, Invoices, Unmatched, and Summary sheets
- **Intelligent Reconciliation**: Matches bank transactions to invoices, flags unmatched expenses
- **Scheduled Execution**: Weekly automation via n8n (Sunday evenings at 6 PM)
- **Secure Webhook**: Bearer token authentication between n8n and agent

## Prerequisites

- **Docker Desktop** (installed and running)
- **.NET 8.0 SDK** (for local development/testing)
- **Anthropic API Key** (Claude account with API access)
- **Credentials**: US Bank login, Claude.ai account, Azure subscription
- **OneDrive**: Accounting folder at `C:\Users\kolat\OneDrive - Imagile\Accounting`

## Quick Start

### Automated Setup (Recommended)

Run the setup script for your platform:

**Windows (PowerShell)**:
```powershell
.\setup.ps1
```

**Linux/macOS (Bash)**:
```bash
chmod +x setup.sh
./setup.sh
```

The setup script will:
1. Check prerequisites (Docker, .NET SDK)
2. Create `.env` from template
3. Generate Excel template
4. Install Playwright browsers
5. Build Docker images

After running the setup script, edit `.env` with your credentials, then start the services:

```bash
docker-compose up -d
```

### Manual Setup Instructions

If you prefer manual setup or the automated script fails:

#### 1. Clone and Configure Environment

```bash
cd C:\Code\n8n-experiment

# Copy environment template
copy .env.example .env

# Edit .env with your credentials
notepad .env
```

Required environment variables in `.env`:
```env
# Claude API
ANTHROPIC_API_KEY=sk-ant-api03-...

# Bank Credentials (for US Bank login)
USBANK_USERNAME=your_username
USBANK_PASSWORD=your_password

# Claude.ai Credentials
CLAUDE_AI_EMAIL=your_email@example.com
CLAUDE_AI_PASSWORD=your_password

# Azure Authentication
AZURE_TENANT_ID=your-tenant-id
AZURE_CLIENT_ID=your-client-id
AZURE_CLIENT_SECRET=your-client-secret

# File Paths
ACCOUNTING_FOLDER_PATH=C:\Users\kolat\OneDrive - Imagile\Accounting
EXCEL_FILE=expense-tracker.xlsx

# Security
AGENT_WEBHOOK_TOKEN=your-secure-random-token-here
```

#### 2. Create Excel Template

Run the template creation console app:

```bash
cd ExcelTemplateCreator
dotnet run
```

This creates `expense-tracker.xlsx` with 4 sheets:
- **Transactions**: Bank transactions (Date, Description, Amount, Category, Source)
- **Invoices**: Invoice records (Date, Vendor, Amount, InvoiceNumber, FilePath)
- **Unmatched**: Transactions without matching invoices
- **Summary**: Weekly/monthly statistics

#### 3. Install Playwright Browsers

Playwright requires Chromium browser installation:

```bash
cd FinancialAgent
dotnet restore

# Install Chromium browser
pwsh bin/Debug/net8.0/playwright.ps1 install chromium
```

#### 4. Start Docker Services

```bash
# Start n8n and financial-agent services
docker-compose up -d

# Check logs
docker-compose logs -f financial-agent
```

Services will be available at:
- **n8n UI**: http://localhost:5678
- **Financial Agent API**: http://localhost:5000
- **Health Check**: http://localhost:5000/api/agent/health

#### 5. Import n8n Workflow

1. Open n8n UI at http://localhost:5678
2. Create account (first-time setup)
3. Click "+" → Import from File
4. Select `workflows/weekly-financial-sync.json`
5. Configure credentials:
   - In "Call Financial Agent" node, verify URL: `http://financial-agent:8080/api/agent/run`
   - Add Authorization header: `Bearer {AGENT_WEBHOOK_TOKEN from .env}`
6. Configure email notification nodes with your SMTP settings
7. Activate the workflow

## Usage

### Manual Trigger (Testing)

Test the workflow manually before scheduling:

1. Open n8n workflow
2. Click "Execute Workflow" button
3. Watch console output from Docker:
   ```bash
   docker-compose logs -f financial-agent
   ```
4. When you see the MFA banner in console output, switch to the visible browser window
5. Complete MFA authentication manually
6. Press ENTER in the console when done
7. Agent continues automation

### Scheduled Execution

The workflow runs automatically every Sunday at 6:00 PM (cron: `0 18 * * 0`).

**Important**: You must be available during scheduled runs to handle MFA prompts.

### MFA Handling Process

When the agent encounters MFA:

1. **Visible browser window** opens (not hidden)
2. **Console displays banner**:
   ```
   ╔══════════════════════════════════════════════════════════════╗
   ║  MFA REQUIRED - Please complete the following:              ║
   ║  Enter your US Bank MFA code in the browser                ║
   ║  Press ENTER in this console when done (timeout: 120s)     ║
   ╚══════════════════════════════════════════════════════════════╝
   ```
3. **You complete MFA** in the visible browser
4. **Press ENTER** in console to continue
5. Agent resumes automation

### API Endpoints

#### POST /api/agent/run
Triggers the financial automation workflow.

**Headers**:
```
Authorization: Bearer {your-webhook-token}
```

**Request Body**:
```json
{
  "taskDescription": "Custom task description (optional)"
}
```

**Response**:
```json
{
  "status": "completed",
  "timestamp": "2025-01-17T18:30:00Z",
  "result": "Summary of findings..."
}
```

#### GET /api/agent/health
Health check endpoint.

**Response**:
```json
{
  "status": "healthy",
  "timestamp": "2025-01-17T18:00:00Z",
  "version": "1.0.0"
}
```

## Project Structure

```
C:\Code\n8n-experiment\
├── docker-compose.yml              # Orchestrates n8n + agent
├── .env                            # Environment variables (gitignored)
├── .env.example                    # Template for credentials
├── .gitignore                      # Git ignore patterns
├── setup.ps1                       # Automated setup script (Windows)
├── setup.sh                        # Automated setup script (Linux/macOS)
├── README.md                       # This file
├── workflows/
│   └── weekly-financial-sync.json # n8n workflow configuration
├── ExcelTemplateCreator/
│   ├── ExcelTemplateCreator.csproj # Console app project
│   └── Program.cs                 # Excel template generator
└── FinancialAgent/
    ├── FinancialAgent.csproj      # .NET project file
    ├── Program.cs                 # Application entry point
    ├── Dockerfile                 # Container build
    ├── Controllers/
    │   └── AgentController.cs     # REST API endpoints
    ├── Services/
    │   ├── ClaudeApiClient.cs     # Claude Messages API client
    │   ├── AgentOrchestrator.cs   # Agentic loop coordinator
    │   └── ToolExecutor.cs        # Tool routing and dispatch
    ├── Tools/
    │   ├── BrowserTools.cs        # Playwright automation (headed)
    │   ├── ExcelTools.cs          # ClosedXML operations
    │   └── AzureTools.cs          # Azure Cost Management API
    └── Models/
        ├── ClaudeModels.cs        # Claude API DTOs
        └── ToolDefinitions.cs     # Tool schemas for Claude
```

## Tool Catalog

The agent has access to these tools via Claude:

### Browser Tools (Playwright - Headed Mode)
- `navigate_to_url`: Navigate to URL in visible browser
- `click_element`: Click element by CSS selector
- `type_text`: Type text into input field
- `get_page_content`: Extract page text content
- `take_screenshot`: Capture screenshot for analysis
- `wait_for_user_input`: Pause for manual MFA entry

### Azure Tools
- `get_azure_invoices`: Retrieve invoices via Azure Cost Management API

### Excel Tools (ClosedXML)
- `read_excel_sheet`: Read data from Excel sheet
- `write_excel_row`: Append row to Excel sheet
- `find_unmatched_transactions`: Run reconciliation, find unmatched expenses

## Troubleshooting

### Playwright Browser Not Found

If you see "Chromium browser not installed":

```bash
cd FinancialAgent
pwsh bin/Debug/net8.0/playwright.ps1 install chromium

# Or in Docker:
docker-compose exec financial-agent dotnet /app/FinancialAgent.dll playwright install chromium
```

### Excel File Permissions

If Excel file is locked (open in Microsoft Excel):

1. Close Excel application
2. Retry the workflow
3. Consider enabling Excel auto-save to OneDrive for backup

### MFA Timeout

Default timeout is 120 seconds. If you need more time:

1. Edit `BrowserTools.cs` line with timeout parameter
2. Rebuild Docker image: `docker-compose build financial-agent`

### n8n Workflow Fails

Check webhook token matches:
```bash
# In .env
AGENT_WEBHOOK_TOKEN=abc123

# In n8n HTTP Request node Authorization header
Bearer abc123
```

### Azure Authentication Fails

Ensure Azure credentials are set in `.env`:
```env
AZURE_TENANT_ID=...
AZURE_CLIENT_ID=...
AZURE_CLIENT_SECRET=...
```

Or login via Azure CLI (for DefaultAzureCredential):
```bash
az login
```

### Docker Volume Mount Issues (Windows)

Ensure Docker Desktop has access to C: drive:
1. Docker Desktop → Settings → Resources → File Sharing
2. Add `C:\Users\kolat\OneDrive - Imagile\Accounting`
3. Apply & Restart

## Security Considerations

1. **Credentials**: Never commit `.env` to version control
2. **MFA**: Always handled interactively (never automated or bypassed)
3. **Network**: Agent service not exposed to internet (localhost only)
4. **Webhook Token**: Use strong random token for n8n → agent authentication
5. **Logging**: Sensitive data (passwords, tokens) excluded from logs
6. **Browser**: Headed mode means visible window - run on secure workstation

## Development

### Local Development (Without Docker)

```bash
cd FinancialAgent

# Restore packages
dotnet restore

# Run locally
dotnet run

# API available at http://localhost:5000
```

### Testing Individual Tools

```bash
# Test health endpoint
curl http://localhost:5000/api/agent/health

# Test agent run (manual trigger)
curl -X POST http://localhost:5000/api/agent/run \
  -H "Authorization: Bearer your-token" \
  -H "Content-Type: application/json" \
  -d '{"taskDescription": "Test task"}'
```

### Viewing Logs

```bash
# All services
docker-compose logs -f

# Just the agent
docker-compose logs -f financial-agent

# Just n8n
docker-compose logs -f n8n
```

## Future Enhancements

- [ ] Support additional banks via configurable selectors
- [ ] OCR for PDF invoice parsing
- [ ] Machine learning for transaction categorization
- [ ] Slack/Teams notifications instead of email
- [ ] Web dashboard for viewing reconciliation results
- [ ] Historical trend analysis and reporting
- [ ] Multi-currency support
- [ ] Receipt image attachment storage

## License

MIT

## Support

For issues or questions, create an issue in the repository or contact the development team.
