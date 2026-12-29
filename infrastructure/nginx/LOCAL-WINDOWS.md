# EduQuest on Windows through Nginx

Open [EduQuest](http://localhost/) on this PC. Use the same address throughout sign-in.
The Google web client must allow the JavaScript origin `http://localhost`.
The login form uses a Google popup and sends the resulting credential to EduQuest.

Google Chat can use a separate OAuth web client. From the repository root, run
`dotenvx get NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID -f .env` to identify its public ID.
In [Google Auth Platform](https://console.cloud.google.com/auth/clients), open the
matching web client and add `http://localhost` under **Authorized JavaScript origins**.
Keep `http://localhost:3000` for direct development. Add `http://127.0.0.1:3000`
only if using that address too. Save and retry **Reconnect Google Chat**.
An `origin_mismatch` concerns the page origin, so leave redirect paths unchanged.

| Request | Local route |
| --- | --- |
| Pages, assets, live updates | Nginx on port 80 to Next.js on 3000 |
| Browser API calls | Nginx to Next.js to the .NET API on 8085 |
| /health/live and /health/ready | Nginx directly to the .NET API |
| Database queries | .NET API to the existing PostgreSQL 17 instance on 5432 |

Next.js sets and clears the HttpOnly session cookie. Keep the browser API routes
behind Next.js. PostgreSQL has no HTTP route.

## Start after reboot

Use Windows PowerShell. Start each terminal in `E:\AdminInfrastructure`.
Keep the two application terminals running. Skip steps for services already running.
Use the existing root `.env` and `.env.keys`. This setup expects
`ASPNETCORE_URLS` and `EDUQUEST_API_BASE_URL` to both be `http://127.0.0.1:8085`.

1. Check PostgreSQL. If stopped, run the second command from an elevated PowerShell.

   ```powershell
   Get-Service postgresql-x64-17
   Start-Service postgresql-x64-17
   ```

2. In terminal one, start the API and wait for the listening message.

   ```powershell
   Set-Location E:\AdminInfrastructure
   dotenvx run -f .env '--' dotnet run --project apps/api/src/EduQuest.Api/EduQuest.Api.csproj
   ```

3. In terminal two, start the frontend and wait for Next.js to be ready.

   ```powershell
   Set-Location E:\AdminInfrastructure
   dotenvx run -f .env '--' pnpm --dir apps/web dev
   ```

4. In terminal three, start Nginx and verify the stack.

   ```powershell
   Set-Location E:\AdminInfrastructure
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\local-nginx.ps1 Start
   ```

   The execution policy flag applies to this PowerShell process only. The script
   downloads a pinned Windows Nginx archive from nginx.org if missing, verifies
   its SHA-256 digest, and runs it under `bin\eduquest-nginx`. It leaves other
   Nginx installations and the Docker configuration unchanged.

## Check from Git Bash (MINGW64)

From `/e/AdminInfrastructure/apps/web`, use forward slashes and run the script with PowerShell.

```bash
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ../../scripts/local-nginx.ps1 Check
```

From the repository root, use `./scripts/local-nginx.ps1` after `-File`.
Replace `Check` with `Start`, `Reload`, or `Stop` to manage Nginx.
If Bash shows a lone `>` after an unmatched quote, press Ctrl+C before retrying.

## Check and stop

Replace `Start` in step 4 with `Check` to verify the login page, API liveness,
and PostgreSQL readiness. [Readiness](http://localhost/health/ready) returns
`Ready` after the API executes `SELECT 1`. This check does not sign in a user.
Use `Reload` after editing `local.windows.conf`. Use `Stop` to gracefully stop
only this Nginx instance. Press Ctrl+C in each application terminal to stop
Next.js and the API. Leave the shared PostgreSQL service running.

| Symptom | Check |
| --- | --- |
| Port 80 unavailable | Run `Get-NetTCPConnection -LocalPort 80 -State Listen` and identify the owner before making changes. |
| Login returns 502 | Check terminal two and port 3000. |
| Health returns 502 | Check terminal one and port 8085. |
| Readiness returns 503 | Check PostgreSQL 17 and the API connection settings in the encrypted environment. |
| Login API returns HTML 404 | Confirm the web API address uses 8085. Apache occupies 8080 on this PC. Restart Next.js after changing the environment. |

This is a development setup. Nginx listens only on IPv4 and IPv6 loopback.
The existing Next.js and PostgreSQL listeners can still bind to other interfaces.
This setup does not change firewall rules or provide public HTTPS.
