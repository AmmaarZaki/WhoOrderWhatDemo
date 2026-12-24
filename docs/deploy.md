# Putting the demo online

The demo runs as one container on Azure Container Apps. It sleeps when nobody is using it, so the first visit after a
quiet spell takes longer. Everything is in the resource group `rg-whoorderwhat-demo`, except two DNS records, which
have to be in the zone for `ammaarzaki.com`.

## 1. Create three accounts

Collect these values. Only the Turnstile site key is public.

| Service | What to do | What you need |
|---|---|---|
| [Neon](https://neon.com) | Create a free project in **Singapore**, the same region as Azure. Click **Connect** and turn **connection pooling off** | Connection string starting with `postgresql://` |
| [OpenRouter](https://openrouter.ai) | Buy a small amount of credit and leave **auto top-up off**. Create a key and give it a credit limit | API key |
| [Cloudflare Turnstile](https://dash.cloudflare.com/?to=/:account/turnstile) | Add a **Managed** widget for the hostname `whoorderwhatdemo.ammaarzaki.com` | Site key and secret key |

Prepaid credit without auto top-up is the hard limit on what the public demo can ever cost.

## 2. Test the hosted AI

The hosted model is not the one used in development, so check that it reads messages correctly. In PowerShell, from the
project folder:

```powershell
$env:OPENROUTER_API_KEY = [Net.NetworkCredential]::new('', (Read-Host 'OpenRouter key' -AsSecureString)).Password
```

```powershell
dotnet test tests/WhoOrderWhat.OllamaEvalTests
```

```powershell
Remove-Item Env:OPENROUTER_API_KEY
```

## 3. Set up Azure

Sign in with `az login` and `gh auth login`, then run the script. It asks for the values from step 1, creates the app,
connects the web address, and lets GitHub deploy without a stored password.

```powershell
./infra/setup.ps1
```

It is safe to run again, for example to replace a key. If it stops partway after saying `Container app ready`, add
`-KeepKeys` to continue without typing the keys again.

## 4. Deploy

```powershell
gh workflow run ci.yml --repo AmmaarZaki/WhoOrderWhatDemo
```

**The first deployment may fail** while GitHub creates the container package. If the image upload says `denied`, run the
command again. If Azure cannot download the image, open the package on GitHub, go to **Package settings**, change its
visibility to **Public**, and run it again.

After that, every push to `main` is tested and deployed.

## 5. Check the live site

- Extract one of the example messages, save the order, and download its invoice.
- Open the site in a private window, and check that your order is not there.
