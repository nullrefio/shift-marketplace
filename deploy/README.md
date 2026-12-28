# Deploy to your own server

One script builds everything and runs it on a Linux server with Docker: database, API, website and demo data.

## You need

**On your computer** (Windows PowerShell, or PowerShell 7):

- .NET 10 SDK, Node 22, and `ssh`, `scp`, `tar`

**On the server:**

- Linux with Docker Engine and the compose plugin ([install guide](https://docs.docker.com/engine/install/)), usable by your
  SSH user without `sudo` ([how](https://docs.docker.com/engine/install/linux-postinstall/))
- Ports 80 and 443 free and open

## First time

1. Copy `deploy/settings.example.json` to `deploy/settings.json` and edit it. Git ignores your copy.

   | Setting | Meaning |
   |---|---|
   | `server` | SSH login, such as `ubuntu@203.0.113.10` |
   | `sshKey` | Path to your private key, or `""` to use your SSH defaults |
   | `remoteDir` | Folder to create in that user's home |
   | `domain` | Your domain, already pointing at the server, for automatic HTTPS. `""` serves plain HTTP by IP address (testing only: passwords are not encrypted) |
   | `demoLogin` | `true` shows one-click demo sign-in. Use `false` for anything real |

2. Deploy, then load the demo data. From the project folder:

   ```powershell
   .\deploy\deploy.ps1
   ```

   ```powershell
   .\deploy\deploy.ps1 -Action seed
   ```

## Day to day

| Command | What it does |
|---|---|
| `.\deploy\deploy.ps1` | Build, upload, restart. Keeps your data |
| `.\deploy\deploy.ps1 -Action reset` | **Deletes all data**, then loads fresh demo data. Asks first |
| `.\deploy\deploy.ps1 -Action status` / `logs` | See what is running |
| `.\deploy\deploy.ps1 -Action package` | Build into `deploy/out` without uploading |

If Windows blocks the script, run `powershell -ExecutionPolicy Bypass -File .\deploy\deploy.ps1`.

## Good to know

- The "Watch the demo" page plays the video hosted at shiftmarketplace.cc (`DEMO_VIDEO_URL` in the website's `DemoVideo.tsx`).
- The database password and sign-in signing key are generated on the server in `<remoteDir>/.env`. Back that file up.
- The data is in the `pgdata` volume. Back it up with `pg_dump`.
- The demo accounts share a published password, so keep `demoLogin` and demo data away from real information.
- This is a proof of concept: email, texts, push and payouts are [simulated](../docs/stubs.md).
