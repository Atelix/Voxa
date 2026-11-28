#!/usr/bin/env bash
# Checks the headers, cache rules and routing of a built PWA image, as CI does after building it
# (.github/workflows/continuous-integration.yml, "Build Docker"):
#
#   docker build -t voxa-pwa Voxa.PWA && Voxa.PWA/docker/test-image.sh voxa-pwa [expected APP_VERSION]
set -euo pipefail

image="${1:?Usage: test-image.sh <image> [expected APP_VERSION]}"
version="${2:-development}"
failed=0
containers=()
cleanup() { [[ ${#containers[@]} -eq 0 ]] || docker rm --force "${containers[@]}" > /dev/null; }
trap cleanup EXIT

# Starts the image with the given extra docker run arguments and prints its base URL once it answers.
start() {
	local id port
	id="$(docker run --detach --publish 127.0.0.1::8080 "$@" "$image")"
	containers+=("$id")
	port="$(docker port "$id" 8080/tcp | head -n1 | sed 's/.*://')"
	for _ in {1..50}; do
		if curl --silent --output /dev/null "http://127.0.0.1:$port/"; then
			echo "http://127.0.0.1:$port"
			return
		fi
		sleep 0.2
	done
	docker logs "$id" >&2
	echo "The image did not answer on port 8080." >&2
	exit 1
}

# headers <url>: the status line and response headers, lower-cased names.
headers() { curl --silent --show-error --dump-header - --output /dev/null "$1" | tr -d '\r'; }
header() { grep -i "^$2:" <<< "$1" | head -n1 | cut -d' ' -f2- || true; }

expect() {
	local what="$1" actual="$2" expected="$3"
	if [[ "$actual" == "$expected" ]]; then
		echo "ok   $what"
	else
		echo "FAIL $what: expected '$expected', got '$actual'"
		failed=1
	fi
}
expect_contains() {
	local what="$1" actual="$2" part="$3"
	if [[ "$actual" == *"$part"* ]]; then
		echo "ok   $what"
	else
		echo "FAIL $what: '$actual' does not contain '$part'"
		failed=1
	fi
}
status() { head -n1 <<< "$1" | cut -d' ' -f2; }
# The CSP directive with the given name, spaces squeezed.
directive() { header "$1" content-security-policy | tr ';' '\n' | sed 's/^ *//; s/  */ /g; s/ *$//' | grep "^$2 " || true; }

base="$(start)"
guid=0b6f1f1e-6d6c-4f3a-9a52-2c4f3f0e9d11

for path in / /index.html "/admin/meeting/$guid/live" /hallway; do
	h="$(headers "$base$path")"
	expect "$path status" "$(status "$h")" 200
	expect_contains "$path is the app page" "$(header "$h" content-type)" text/html
	expect "$path cache" "$(header "$h" cache-control)" no-cache
	expect "$path script-src" "$(directive "$h" script-src)" "script-src 'self'"
	expect "$path connect-src" "$(directive "$h" connect-src)" "connect-src 'self'"
	expect "$path object-src" "$(directive "$h" object-src)" "object-src 'none'"
	expect "$path frame-ancestors" "$(directive "$h" frame-ancestors)" "frame-ancestors 'self'"
	expect "$path X-Frame-Options" "$(header "$h" x-frame-options)" SAMEORIGIN
	expect "$path nosniff" "$(header "$h" x-content-type-options)" nosniff
	expect "$path Referrer-Policy" "$(header "$h" referrer-policy)" strict-origin-when-cross-origin
	expect "$path Permissions-Policy" "$(header "$h" permissions-policy)" "camera=(), microphone=(), geolocation=(), payment=(), usb=()"
	expect "$path HSTS" "$(header "$h" strict-transport-security)" "max-age=31536000; includeSubDomains"
done

# Other sites may frame only the hall screens, for a live slide in a presentation.
for path in "/hall/$guid" "/hall/$guid/item/5d0c7a52-3f7e-4c43-9b1e-7c1c3f2a8e40"; do
	h="$(headers "$base$path")"
	expect "$path status" "$(status "$h")" 200
	expect_contains "$path is the app page" "$(header "$h" content-type)" text/html
	expect "$path cache" "$(header "$h" cache-control)" no-cache
	expect "$path frame-ancestors" "$(directive "$h" frame-ancestors)" "frame-ancestors 'self' https:"
	expect "$path X-Frame-Options" "$(header "$h" x-frame-options)" ""
	expect "$path script-src" "$(directive "$h" script-src)" "script-src 'self'"
	expect "$path HSTS" "$(header "$h" strict-transport-security)" "max-age=31536000; includeSubDomains"
done

asset="$(curl --silent "$base/" | grep -o '/assets/[^"]*\.js' | head -n1)"
h="$(headers "$base$asset")"
expect "hashed asset $asset status" "$(status "$h")" 200
expect "hashed asset cache" "$(header "$h" cache-control)" "public, max-age=31536000, immutable"
expect "hashed asset script-src" "$(directive "$h" script-src)" "script-src 'self'"
expect "missing asset" "$(status "$(headers "$base/assets/missing-Bx1c2d.js")")" 404

h="$(headers "$base/favicon.svg")"
expect "favicon status" "$(status "$h")" 200
expect "favicon cache" "$(header "$h" cache-control)" "public, max-age=3600"

h="$(headers "$base/service-worker.js")"
expect "service worker status" "$(status "$h")" 200
expect "service worker cache" "$(header "$h" cache-control)" no-cache
expect "service worker policy" "$(header "$h" content-security-policy)" "default-src 'self'; script-src 'self'; object-src 'none'"

# An API address that reaches the app answers 404 like the API, never the app's page.
h="$(headers "$base/api/does-not-exist")"
expect "API address status" "$(status "$h")" 404
expect "API address type" "$(header "$h" content-type)" application/problem+json
expect "API address cache" "$(header "$h" cache-control)" no-store
expect_contains "API address body" "$(curl --silent "$base/api/does-not-exist")" '"status":404'

expect "version header" "$(header "$(headers "$base/")" x-app-version)" "$version"

# A build that calls the API on another host allows that host.
other="$(start --env API_ORIGIN=https://api.example.com)"
h="$(headers "$other/")"
expect "API origin connect-src" "$(directive "$h" connect-src)" "connect-src 'self' https://api.example.com"
expect "API origin img-src" "$(directive "$h" img-src)" "img-src 'self' https://api.example.com data: blob:"
expect "API origin frame-ancestors" "$(directive "$h" frame-ancestors)" "frame-ancestors 'self'"

if [[ "$failed" != 0 ]]; then
	echo "The PWA image does not serve the expected headers." >&2
	exit 1
fi
echo "The PWA image serves the expected headers."
