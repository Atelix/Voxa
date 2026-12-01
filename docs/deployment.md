# Deployment

Two environments, both on the same pattern: the PWA and the API as Docker images on a server behind Traefik, which
terminates HTTPS itself, and a single host name for both. No CDN or proxy sits in front of the server.

| | Beta | Production |
| --- | --- | --- |
| Started by | **Actions → Deploy beta → Run workflow** (any branch) | Publishing a GitHub release, then the next midnight (Europe/Amsterdam) |
| Workflows | `deploy-staging.yml` | `release-images.yml` (on publish), `publish-release.yml` (nightly) |
| Images | `ghcr.io/<owner>/<repository>/api` and `/pwa` | the same |
| Image tags | `beta`, `sha-<commit>` | `<version>`, `sha-<commit>`, and `latest` once deployed |
| GitHub environment | `beta` | `production` |

Every deployment runs in this order:

1. Continuous integration (the same workflow as pull requests, all jobs).
2. Build and publish the Docker images to GitHub Container Registry.
3. **Update the API** by calling Watchtower's HTTP API for the `Voxa-API` container, then wait until `/api/health`
   reports the new version.
4. **Update the PWA** the same way for the `Voxa-PWA` container.
5. Check that the app's home page loads and that both the page (`X-App-Version` header) and `/api/health` report the
   new version. A failed check leaves the run red; see [Rolling back](#rolling-back).

Each Watchtower update call is retried twice when it fails, and the API gets five minutes to report the new version
(it applies its migrations on start). A new beta run waits for the running one instead of cancelling it halfway.

The PWA goes last so a new front end never runs against an old API. For production, steps 1 and 2 run when the
release is published and steps 3 and 4 at night, so a release can be published during the day and goes live while
nobody is using the app. To deploy a release right away (a hotfix), run **Actions → Deploy published release → Run
workflow**, optionally with its tag.

## Releases

`continuous-release.yml` keeps a draft release up to date on every push to `main`, with the merged pull requests
grouped by label (`.github/release-drafter.yml`): `feature`/`enhancement` bump the minor version, `fix`/`bug`,
`documentation`, `chore`/`dependencies` the patch version, and `upgrade` the major version. Publish the draft to
release it. Release tags must point at a commit on `main`; the workflows refuse anything else.

## One-time setup

### GitHub

Under **Settings → Environments**, create `beta` and `production`, and add:

| Name | Kind | Where | Value |
| --- | --- | --- | --- |
| `WATCHTOWER_BETA_TOKEN` | secret | `beta` | Same value as `WATCHTOWER_HTTP_API_TOKEN` on the beta server |
| `WATCHTOWER_TOKEN` | secret | `production` | Same value as `WATCHTOWER_HTTP_API_TOKEN` on the production server |
| `BETA_API_URL` | variable | `beta` | `https://<beta host>`, without a trailing slash |
| `PRODUCTION_API_URL` | variable | `production` | `https://<production host>` |

On `production`, add yourself as a required reviewer if releases should wait for a click before going live, and
restrict it to the `main` branch and `v*` tags. Leave `beta` open to every branch: trying a branch on beta is the
point of it.

The images are published to `ghcr.io/<owner>/<repository>/api` and `.../pwa`. Make both packages public, or log the
server in to ghcr.io (see `docker-compose-production.yml`).

### Server

A Linux server with Docker and Docker Compose 2.24 or newer, one per environment.

1. Copy `docker-compose-production.yml` and `server.env.example` (as `.env`) to a folder on the server and fill in
   `.env`. For beta, set `APP_VERSION=beta`. Put API secrets in `.env.api` (see `.env.api.example`).
2. `docker compose -f docker-compose-production.yml up -d`.
3. The API applies its migrations when it starts. Check `https://<host>/api/health` and `https://<host>/`.

The database lives in `db-data` next to the compose file. Files the board uploads, such as the club logo, live in the
`api-data` Docker volume (mounted at `/app/data` in the API container). Back up both.

Allow only ports 80 (redirects to HTTPS) and 443 in, from everywhere. Docker's published ports bypass host firewalls
such as ufw, so nothing else may be published on all interfaces (the database is on loopback only).

### DNS and certificates

At any DNS provider, an `A` record (and an `AAAA` record if the server has IPv6) for the app's host pointing straight
at the server. Traefik requests a Let's Encrypt certificate for `APP_HOST` on its first HTTPS request and renews it
itself, with the TLS-ALPN challenge on port 443: the record must point at this server and port 443 must be reachable
before the first start. Certificates are kept in `letsencrypt/acme.json` next to the compose file; keep that file when
moving the server, because Let's Encrypt limits how many certificates a host gets per week.

Traefik sends `/api` to the API and every other path to the PWA, and the PWA image sets the security headers (HSTS
included), so nothing has to be configured in front of the server.

Moving an existing server off Cloudflare: point the DNS record at the server directly (a grey cloud, or a record at
the new DNS provider), copy the new `docker-compose-production.yml` and `.env` without `CF_DNS_API_TOKEN`, and run
`docker compose -f docker-compose-production.yml up -d`. Then delete the Cloudflare Workers, the Workers Routes and the
DNS API token.

## Rolling back

- **API**: set `APP_VERSION` in the server's `.env` to the previous version and run
  `docker compose -f docker-compose-production.yml up -d api`. Migrations are not rolled back, so keep them
  backwards compatible (add, then remove in a later release).
- **PWA**: the same with `docker compose -f docker-compose-production.yml up -d pwa` (both follow `APP_VERSION`), or
  run **Deploy published release** with the previous tag, which moves `latest` and both containers back.

## The PWA image

`Voxa.PWA/Dockerfile` builds the app with Node and serves it with nginx (non-root, port 8080). Its config
(`Voxa.PWA/docker/`) sets the Content-Security-Policy and the other security headers, lets other sites frame only the
hall screens (`/hall/`), falls back to `index.html` for the app's routes, answers `/api/*` with a 404 problem, and
caches the hashed files under `/assets/` for a year while pages and the service worker are revalidated on every load.
`Voxa.PWA/docker/test-image.sh` checks all of that against a built image, in CI and locally:
`docker build -t voxa-pwa Voxa.PWA && Voxa.PWA/docker/test-image.sh voxa-pwa`.

Production and beta build it without `VITE_API_URL`, so the app calls `/api` on its own host. A build that points
`VITE_API_URL` at another host (as `docker-compose.yml` does locally) must also run with `API_ORIGIN` set to that
origin, so the Content-Security-Policy allows it.

## Container names

The deploy workflows ask Watchtower to update the containers by name (`Voxa-API`, then `Voxa-PWA`). When renaming a
container in `docker-compose-production.yml`, change the `?container=` in `deploy-staging.yml` and
`publish-release.yml` with it.
