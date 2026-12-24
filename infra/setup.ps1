# One-time Azure setup for the WhoOrderWhat demo. Safe to run again, for example to change a key.
# Keys are typed at hidden prompts. They go straight to Azure and are never printed or committed.
# Before running: az login, gh auth login, and push the repository. See docs/deploy.md.
param(
    [string]$ResourceGroup = 'rg-whoorderwhat-demo',
    [string]$Location = 'southeastasia',
    [string]$Environment = 'cae-whoorderwhat-demo',
    [string]$App = 'ca-whoorderwhat-demo',
    [string]$Identity = 'id-whoorderwhat-demo-github',
    # The domain's DNS zone is shared with the portfolio; only the demo's own two records are touched.
    [string]$DnsResourceGroup = 'rg-ammaarzaki-dns',
    [string]$DnsZone = 'ammaarzaki.com',
    [string]$Subdomain = 'whoorderwhatdemo',
    [string]$Repo = 'AmmaarZaki/WhoOrderWhatDemo',
    # What a new app runs until the first deployment.
    [string]$Image = 'mcr.microsoft.com/k8se/quickstart:latest',
    # Continue an earlier run without typing the keys again. The app must already exist.
    [switch]$KeepKeys
)
$ErrorActionPreference = 'Stop'

function Invoke-Checked([scriptblock]$Command, [string]$Doing) {
    $output = & $Command
    if ($LASTEXITCODE -ne 0) { throw "Failed while $Doing." }
    $output
}

function Read-Secret([string]$Prompt) {
    $value = [Net.NetworkCredential]::new('', (Read-Host $Prompt -AsSecureString)).Password.Trim()
    if (-not $value) { throw "$Prompt is required." }
    $value
}

# Neon shows a postgresql:// address by default; the app needs the .NET form. Accepts either.
function ConvertTo-DotNetConnectionString([string]$Value) {
    if ($Value -match '^Host=') { return $Value }
    if ($Value -notmatch '^postgres(ql)?://') { throw 'That is not a Neon connection string. It starts with postgresql:// or Host=' }
    $uri = [Uri]$Value
    $user, $password = $uri.UserInfo -split ':', 2 | ForEach-Object { [Uri]::UnescapeDataString($_) }
    if (-not $password) { throw 'The connection string has no password in it. Show the password in Neon, then copy it again.' }
    $builder = New-Object System.Data.Common.DbConnectionStringBuilder
    $builder.Add('Host', $uri.Host)
    $builder.Add('Database', $uri.AbsolutePath.Trim('/'))
    $builder.Add('Username', $user)
    $builder.Add('Password', $password)
    $builder.Add('SSL Mode', 'Require')
    $builder.ConnectionString
}

$hostname = "$Subdomain.$DnsZone"
$account = Invoke-Checked { az account show -o json } 'reading your Azure account' | Out-String | ConvertFrom-Json
Write-Host "This sets up https://$hostname in the '$($account.name)' subscription."

if (-not $KeepKeys) {
    # ---- Keys ----
    $database = ConvertTo-DotNetConnectionString (Read-Secret 'Neon connection string')
    $openRouterKey = Read-Secret 'OpenRouter API key'
    $turnstileSiteKey = (Read-Host 'Turnstile site key (public)').Trim()
    $turnstileSecret = Read-Secret 'Turnstile secret key'

    $random = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($random)
    $ipHashKey = [Convert]::ToBase64String($random)

    # ---- Resource group and environment ----
    Invoke-Checked { az group create -n $ResourceGroup -l $Location -o none } 'creating the resource group' | Out-Null
    $environments = Invoke-Checked { az containerapp env list -g $ResourceGroup --query '[].name' -o tsv } 'looking for the environment'
    if ($environments -notcontains $Environment) {
        Write-Host 'Creating the environment. This can take a few minutes.'
        Invoke-Checked { az containerapp env create -g $ResourceGroup -n $Environment -l $Location --logs-destination none -o none } 'creating the environment' | Out-Null
    }

    # ---- Container app ----
    $existing = Invoke-Checked { az containerapp list -g $ResourceGroup --query "[?name=='$App'].properties.template.containers[0].image" -o tsv } 'looking for the app'
    $currentImage = if ($existing) { $existing } else { $Image }
    # Kept as they are, or updating the app would disconnect its web address.
    $domains = @()
    if ($existing) {
        $domains = @(Invoke-Checked { az containerapp hostname list -g $ResourceGroup -n $App -o json } 'reading the web address' | Out-String | ConvertFrom-Json | ForEach-Object { $_ })
    }
    $managedEnvironment = Invoke-Checked { az containerapp env show -g $ResourceGroup -n $Environment --query '{id:id,location:location}' -o json } 'finding the environment' | Out-String | ConvertFrom-Json

    $definition = @{
        location   = $managedEnvironment.location
        properties = @{
            managedEnvironmentId = $managedEnvironment.id
            configuration        = @{
                ingress = @{ external = $true; targetPort = 8080; allowInsecure = $false; customDomains = $domains }
                secrets = @(
                    @{ name = 'database'; value = $database }
                    @{ name = 'openrouter-key'; value = $openRouterKey }
                    @{ name = 'turnstile-secret'; value = $turnstileSecret }
                    @{ name = 'ip-hash-key'; value = $ipHashKey }
                )
            }
            template             = @{
                containers = @(@{
                        name      = 'app'
                        image     = $currentImage
                        resources = @{ cpu = 0.25; memory = '0.5Gi' }
                        env       = @(
                            @{ name = 'ConnectionStrings__DefaultConnection'; secretRef = 'database' }
                            @{ name = 'OpenRouter__ApiKey'; secretRef = 'openrouter-key' }
                            @{ name = 'Turnstile__SiteKey'; value = $turnstileSiteKey }
                            @{ name = 'Turnstile__SecretKey'; secretRef = 'turnstile-secret' }
                            @{ name = 'Usage__IpHashKey'; secretRef = 'ip-hash-key' }
                        )
                    })
                # Sleeps when idle, so it costs nothing. One copy at most: the short-term rate limits are kept in memory.
                scale      = @{ minReplicas = 0; maxReplicas = 1 }
            }
        }
    }

    # A file, because keys on a command line can be seen by other programs.
    $file = Join-Path ([IO.Path]::GetTempPath()) "$([Guid]::NewGuid()).yaml"
    try {
        [IO.File]::WriteAllText($file, ($definition | ConvertTo-Json -Depth 10))
        $verb = if ($existing) { 'update' } else { 'create' }
        Invoke-Checked { az containerapp $verb -g $ResourceGroup -n $App --yaml $file -o none } 'saving the container app' | Out-Null
    }
    finally {
        Remove-Item $file -Force -ErrorAction SilentlyContinue
    }
    Write-Host 'Container app ready.'
}

# ---- Web address ----
$details = Invoke-Checked { az containerapp show -g $ResourceGroup -n $App --query '{fqdn:properties.configuration.ingress.fqdn,code:properties.customDomainVerificationId,id:id}' -o json } 'reading the app' | Out-String | ConvertFrom-Json
Invoke-Checked { az network dns record-set cname set-record -g $DnsResourceGroup -z $DnsZone -n $Subdomain -c $details.fqdn -o none } 'pointing the subdomain at the app' | Out-Null
$codes = Invoke-Checked { az network dns record-set txt list -g $DnsResourceGroup -z $DnsZone --query "[?name=='asuid.$Subdomain'].TXTRecords[].value[]" -o tsv } 'reading the ownership record'
if ($codes -notcontains $details.code) {
    Invoke-Checked { az network dns record-set txt add-record -g $DnsResourceGroup -z $DnsZone -n "asuid.$Subdomain" -v $details.code -o none } 'proving you own the subdomain' | Out-Null
}
$bound = Invoke-Checked { az containerapp hostname list -g $ResourceGroup -n $App --query "[?name=='$hostname' && bindingType=='SniEnabled'].name" -o tsv } 'checking the certificate'
if (-not $bound) {
    $added = Invoke-Checked { az containerapp hostname list -g $ResourceGroup -n $App --query "[?name=='$hostname'].name" -o tsv } 'checking the web address'
    if (-not $added) {
        Invoke-Checked { az containerapp hostname add -g $ResourceGroup -n $App --hostname $hostname -o none } 'adding the web address' | Out-Null
    }
    Write-Host 'Requesting the certificate. This can take up to 20 minutes.'
    Invoke-Checked { az containerapp hostname bind -g $ResourceGroup -n $App --hostname $hostname --environment $Environment --validation-method CNAME -o none } 'requesting the certificate' | Out-Null
}
Write-Host "https://$hostname is connected."

# ---- Deploying from GitHub, without a stored password ----
$client = Invoke-Checked { az identity create -g $ResourceGroup -n $Identity --query '{clientId:clientId,principalId:principalId}' -o json } 'creating the deployment identity' | Out-String | ConvertFrom-Json
$repository = Invoke-Checked { gh api "repos/$Repo" } 'reading the GitHub repository' | Out-String | ConvertFrom-Json
$owner = $repository.owner
$subject = "repo:$($owner.login)@$($owner.id)/$($repository.name)@$($repository.id):environment:production"
Invoke-Checked { az identity federated-credential create -g $ResourceGroup --identity-name $Identity -n github-production --issuer https://token.actions.githubusercontent.com --subject $subject --audiences api://AzureADTokenExchange -o none } 'trusting the GitHub repository' | Out-Null
# May change this one app and nothing else.
Invoke-Checked { az role assignment create --assignee-object-id $client.principalId --assignee-principal-type ServicePrincipal --role 'Container Apps Contributor' --scope $details.id -o none } 'allowing deployments' | Out-Null

$variables = @{
    AZURE_CLIENT_ID       = $client.clientId
    AZURE_TENANT_ID       = $account.tenantId
    AZURE_SUBSCRIPTION_ID = $account.id
    RESOURCE_GROUP        = $ResourceGroup
    CONTAINER_APP         = $App
    APP_URL               = "https://$hostname"
}
foreach ($name in $variables.Keys) {
    Invoke-Checked { gh variable set $name --repo $Repo --body $variables[$name] } "saving $name on GitHub" | Out-Null
}

Write-Host ''
Write-Host "Setup finished. Deploy with: gh workflow run ci.yml --repo $Repo"
