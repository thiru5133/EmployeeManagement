# Azure Deployment Guide (Phase 6 — IaC & Core Cloud)

Step-by-step guide to deploy **EmployeeManagement.API** to **Azure Container Apps**, **Azure SQL Database**, **Azure Key Vault**, **Azure Container Registry (ACR)**, **Azure Blob Storage**, and **Application Insights** using Bicep IaC.

> **Architecture highlights:**
> - **User-Assigned Managed Identity** (created before the Container App to avoid RBAC ordering errors)
> - **ACR** with admin login disabled (`AcrPull` role)
> - **Key Vault** in RBAC mode (`Key Vault Secrets User` role) holding `Jwt--Key` and `ConnectionStrings--DefaultConnection`
> - **Azure Storage** (`employee-avatars` container) with public blob access disabled (`Storage Blob Data Contributor` role)
> - **Container Apps** scale-to-zero (`minReplicas: 0`) + `/health` & `/health/ready` probes
> - **Azure SQL** Basic SKU (~$5/month) — **delete the resource group when done practicing!**

---

## Step 1 — Install Azure CLI & Sign In

```powershell
# Install Azure CLI on Windows
winget install --exact --id Microsoft.AzureCLI

# Restart your terminal, verify Bicep is bundled, and sign in
az --version
az bicep version
az login
```

---

## Step 2 — Set a Budget Alert First (Safety Net)

In the Azure Portal: **Cost Management + Billing → Budgets → + Add**
- Set a monthly budget (e.g. `$10` or `₹800`) with email alerts at **50%**, **80%**, and **100%**.

---

## Step 3 — Create a Resource Group & Preview Changes (`what-if`)

```powershell
$RG = "rg-employeemanagement-dev"
$LOCATION = "centralindia"   # or eastus, southeastasia, etc.

az group create --name $RG --location $LOCATION

# Set secrets only in your current terminal session (never committed to Git!)
$env:SQL_ADMIN_PASSWORD = "YourStrongSqlPassword@123"
$env:JWT_SIGNING_KEY = "YourProductionJwtKeyAtLeast32CharsLong!"

# Preview everything Bicep will create (safe — makes NO changes)
az deployment group what-if `
  --resource-group $RG `
  --parameters infra/main.bicepparam
```

---

## Step 4 — Deploy the Infrastructure

```powershell
az deployment group create `
  --resource-group $RG `
  --parameters infra/main.bicepparam
```

Save the deployment outputs (shown at the end of the command):
- `acrName` / `acrLoginServer`
- `containerAppName`
- `sqlServerFqdn`
- `keyVaultUri`
- `storageAccountName`
- `apiUrl`

---

## Step 5 — Push Your API Image & Update the Container App

```powershell
$ACR_NAME = "<output acrName>"
$ACR_SERVER = "<output acrLoginServer>"
$APP_NAME = "<output containerAppName>"
$TAG = "v1"

# Build & push directly inside ACR (no local Docker daemon push issues!)
az acr build --registry $ACR_NAME --image "employeemanagement-api:$TAG" --file EmployeeManagement.API/Dockerfile .

# Point the Container App to your real image
az containerapp update `
  --name $APP_NAME `
  --resource-group $RG `
  --image "$ACR_SERVER/employeemanagement-api:$TAG"
```

---

## Step 6 — Run EF Core Migrations Against Azure SQL

```powershell
# 1. Generate an idempotent SQL script from your local migrations
dotnet ef migrations script --idempotent --project EmployeeManagement.API -o migrate.sql

# 2. Temporarily allow your IP on the Azure SQL firewall
$MY_IP = (Invoke-RestMethod https://api.ipify.org)
az sql server firewall-rule create `
  --resource-group $RG `
  --server "<output sqlServerName>" `
  --name "AllowMyDevIp" `
  --start-ip-address $MY_IP `
  --end-ip-address $MY_IP

# 3. Apply migrations using your Azure SQL connection string
dotnet ef database update --project EmployeeManagement.API `
  --connection "Server=tcp:<output sqlServerFqdn>,1433;Database=EmployeeManagementDB;User ID=sqladminuser;Password=YourStrongSqlPassword@123;Encrypt=True;TrustServerCertificate=False;"

# 4. Remove your temporary firewall rule afterward
az sql server firewall-rule delete `
  --resource-group $RG `
  --server "<output sqlServerName>" `
  --name "AllowMyDevIp"
```

---

## Step 7 — Verify Live in Azure

```powershell
$API_URL = "<output apiUrl>"

curl "$API_URL/health"
curl "$API_URL/health/ready"
```

---

## Step 8 — Connect GitHub Actions CD ([cd-azure.yml](.github/workflows/cd-azure.yml))

Create a Microsoft Entra App Registration with a **Federated Credential** for your GitHub repo (`thiru5133/EmployeeManagement`, branch `main`), grant it `Contributor` on `$RG`, then add:

| GitHub Secrets | GitHub Variables |
|---|---|
| `AZURE_CLIENT_ID` | `ACR_NAME` |
| `AZURE_TENANT_ID` | `AZURE_RESOURCE_GROUP` |
| `AZURE_SUBSCRIPTION_ID` | `CONTAINER_APP_NAME` |

Then trigger **Actions → CD (Azure Container Apps) → Run workflow**.

---

## Step 9 — Clean Up (Stop All Charges)

When you're done practicing, delete the entire Resource Group in one command:

```powershell
az group delete --name $RG --yes --no-wait
```

> Everything inside `$RG` (SQL, ACR, Key Vault, Storage, Container App, Logs) is deleted cleanly.
