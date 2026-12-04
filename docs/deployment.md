# Deployment

Two environments, both on the same pattern: the PWA and the API as Docker images on a server behind Traefik, which
terminates HTTPS itself, and a single host name for both. No CDN or proxy sits in front of the server.

CI only builds and publishes the images. It never connects to a server: Watchtower on each server checks for a new
image of the tag that server follows and updates it every night at 04:00 (Europe/Amsterdam).

| | Beta | Production |
| --- | --- | --- |
| Published by | **Actions → Publish beta → Run workflow** (any branch), or publishing a pre-release | Publishing a full release |
| Workflows | `publish-beta.yml`, or `release.yml` for a pre-release | `release.yml` |
| Images | `ghcr.io/<owner>/<repository>/api` and `/pwa` | the same |
| Image tags | `beta`, `sha-<commit>`, and `<version>` for a pre-release | `<version>`, `sha-<commit>`, `latest` |
| Server follows (`APP_VERSION`) | `beta` | `latest` |

The `beta` tag always points at the newest image built for beta (a branch or a pre-release such as `1.0.0-beta.2`),
and `latest` at the newest full release. Run **Actions → Release → Run workflow** with a release tag to publish it
again.

Publishing runs continuous integration first (the same workflow as pull requests, all jobs) and then builds and
publishes the Docker images to GitHub Container Registry. The server picks them up the next night:

1. Watchtower compares the image digests of the API and the PWA with ghcr.io and pulls the ones that changed.
2. It recreates the API before the PWA (the PWA's `depends-on` label), so a new front end never runs against an old
   API. The API applies its migrations when it starts.
3. It removes the replaced images.

Watchtower only touches containers labelled `com.centurylinklabs.watchtower.enable=true` and
`com.centurylinklabs.watchtower.scope=voxa` (the API and the PWA). It has no HTTP API, publishes no port and is not
routed by Traefik. The database, Traefik, the socket proxy and Watchtower itself are pinned in
`docker-compose-production.yml` and change through Dependabot pull requests; copy the file to the server after such a
change (see [Server](#server)).

To check a night's update, open `https://<host>/api/health` (its `version`) or look at the `X-App-Version` header of
`https://<host>/`, or run `docker logs watchtower` on the server. To update right away instead of waiting for the
night, run `docker compose -f docker-compose-production.yml pull api pwa` and then
`docker compose -f docker-compose-production.yml up -d api pwa` on the server.

## Releases

`continuous-release.yml` keeps a draft release up to date on every push to `main`, with the merged pull requests
grouped by label (`.github/release-drafter.yml`): `feature`/`enhancement` bump the minor version, `fix`/`bug`,
`documentation`, `chore`/`dependencies` the patch version, and `upgrade` the major version. Publish the draft to
release it. Release tags must point at a commit on `main`; the workflows refuse anything else.

## One-time setup

### GitHub

No deploy secrets or environments are needed: the workflows only push images with the built-in `GITHUB_TOKEN`.

The images are published to `ghcr.io/<owner>/<repository>/api` and `.../pwa`. Make both packages public, or log the
server in to ghcr.io (see `docker-compose-production.yml`).

### Server

A Linux server with Docker and Docker Compose 2.24 or newer, one per environment.

1. Copy `docker-compose-production.yml` and `server.env.example` (as `.env`) to a folder on the server and fill in
   `.env`, with `APP_VERSION=latest` on production and `APP_VERSION=beta` on beta. Put API secrets in `.env.api`
   (see `.env.api.example`).
2. `docker compose -f docker-compose-production.yml up -d --remove-orphans`. Run the same command after copying a
   changed compose file.
3. The API applies its migrations when it starts. Check `https://<host>/api/health` and `https://<host>/`.

The database lives in `db-data` next to the compose file. Files the board uploads, such as the club logo, live in the
`api-data` Docker volume (mounted at `/app/data` in the API container). Back up both.

Allow ports 80 (redirects to HTTPS) and 443 in, from everywhere. Keep SSH for your own maintenance with key login
only (`PasswordAuthentication no`); nothing from CI logs in. Docker's published ports bypass host firewalls such as ufw, so nothing else may be
published on all interfaces (the database is on loopback only).

### DNS and certificates

At any DNS provider, an `A` record (and an `AAAA` record if the server has IPv6) for the app's host pointing straight
at the server. Traefik requests a Let's Encrypt certificate for `APP_HOST` on its first HTTPS request and renews it
itself, with the TLS-ALPN challenge on port 443: the record must point at this server and port 443 must be reachable
before the first start. Certificates are kept in `letsencrypt/acme.json` next to the compose file; keep that file when
moving the server, because Let's Encrypt limits how many certificates a host gets per week.

Traefik sends `/api` to the API and every other path to the PWA, and the PWA image sets the security headers (HSTS
included), so nothing has to be configured in front of the server.

## Rolling back

Set `APP_VERSION` in the server's `.env` to the previous version (for example `1.3.0`) and run
`docker compose -f docker-compose-production.yml up -d api pwa`. Both follow `APP_VERSION`, and Watchtower leaves a
fixed version alone, because its image does not change. Set `latest` (or `beta`) again once a fixed release is
published. Migrations are not rolled back, so keep them backwards compatible (add, then remove in a later release).

## The PWA image

`Voxa.PWA/Dockerfile` builds the app with Node and serves it with nginx (non-root, port 8080). Its config
(`Voxa.PWA/docker/`) sets the Content-Security-Policy and the other security headers, lets other sites frame only the
hall screens (`/hall/`), falls back to `index.html` for the app's routes, answers `/api/*` with a 404 problem, and
caches the hashed files under `/assets/` for a year while pages and the service worker file are revalidated on every load.
`Voxa.PWA/docker/test-image.sh` checks all of that against a built image, in CI and locally:
`docker build -t voxa-pwa Voxa.PWA && Voxa.PWA/docker/test-image.sh voxa-pwa`.

Production and beta build it without `VITE_API_URL`, so the app calls `/api` on its own host. A build that points
`VITE_API_URL` at another host (as `docker-compose.yml` does locally) must also run with `API_ORIGIN` set to that
origin, so the Content-Security-Policy allows it.
