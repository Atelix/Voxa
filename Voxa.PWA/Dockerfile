# The PWA: Node builds the static app, nginx serves it with the security headers and cache rules
# (docker/default.conf.template). From the repository root: docker build -t voxa-pwa Voxa.PWA

# Keep the same Node version as .node-version.
FROM node:26.13.1-alpine AS build
WORKDIR /src
# Node 26 ships without Corepack, so install the pnpm version from the packageManager field.
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN npm install --global --no-fund --no-audit "$(node -p "require('./package.json').packageManager")" \
    && pnpm install --frozen-lockfile
COPY . .
# VITE_* values are baked in at build time. Production and beta leave VITE_API_URL empty: the app calls /api on its
# own host, which Traefik sends to the API. The PWA compares VITE_APP_VERSION with the API's version.
ARG VITE_APP_VERSION=development
ARG VITE_API_URL=
ENV VITE_APP_VERSION=$VITE_APP_VERSION VITE_API_URL=$VITE_API_URL
RUN pnpm run build

# Runs as a non-root user and listens on 8080, like the API image.
FROM nginxinc/nginx-unprivileged:1.30-alpine AS final
ARG APP_VERSION=development
# API_ORIGIN: the API's origin (for example http://localhost:5000) when the image was built with a VITE_API_URL on
# another host, so the Content-Security-Policy allows it. Only those two variables are filled into the config.
ENV APP_VERSION=$APP_VERSION \
    API_ORIGIN="" \
    NGINX_ENVSUBST_FILTER="^(APP_VERSION|API_ORIGIN)$"
COPY docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY docker/app-headers.conf.template /etc/nginx/templates/snippets/app-headers.conf.template
COPY --from=build /src/dist /usr/share/nginx/html
EXPOSE 8080
