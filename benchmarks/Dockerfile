# One image with pinned versions of everything. Build it from the root of the repository: run.sh does.
FROM node:24-bookworm-slim@sha256:57701ab7c5e907b8a28c043c4ae5dad66156fc2016bc05602f07d688cf2c0202 AS node
FROM golang:1.27.5-bookworm@sha256:d545147393d9f53226bb60624f0f53a6173493c9d3eb456ec800e15b9152036e AS go
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:75e4e163eab3277548a21815b44d3ac4aef3ecfd86150ab7543ba9074555dc2e AS dotnet

FROM postgres:18-bookworm@sha256:d010eedf02d9fddccef1645e12d6ea4154b2b412606e130bc2149740613fcbc0
ARG PACKAGES=""
COPY --from=node /usr/local/ /usr/local/
COPY --from=go /usr/local/go/ /usr/local/go/
COPY --from=dotnet /usr/share/dotnet/ /usr/share/dotnet/
ENV PATH="/usr/lib/postgresql/18/bin:/usr/local/go/bin:/usr/share/dotnet:${PATH}" \
    HOME=/work NEXT_TELEMETRY_DISABLED=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates libatomic1 libicu72 && rm -rf /var/lib/apt/lists/*
RUN mkdir /work /opt/api && chown postgres /work /opt/api
RUN dotnet --list-runtimes | awk '/^Microsoft.AspNetCore.App/{print $2}' > /opt/dotnet-runtime-version
WORKDIR /work
# PostgreSQL refuses to run as root.
USER postgres
COPY --chown=postgres . .

RUN dotnet publish benchmarks/api -c Release -o /opt/api ${PACKAGES:+-p:PublishedVersion=$PACKAGES}
RUN if [ -n "$PACKAGES" ]; then \
      npm pack --pack-destination /tmp "@hardkoded/nextjs-dotnet-server-actions@$PACKAGES"; \
    else \
      npm ci && npm pack -w @hardkoded/nextjs-dotnet-server-actions --pack-destination /tmp; \
    fi && mv /tmp/hardkoded-nextjs-dotnet-server-actions-*.tgz benchmarks/runtime.tgz
RUN cd benchmarks/web && npm ci --no-audit --no-fund && npm install --no-save --no-package-lock --no-audit --no-fund ../runtime.tgz && npm run build && cp ../node-server/server.ts .
# The tests of the load generator and of the simulated waits.
RUN cd benchmarks/web && node --test tests/workflow.mjs && go test ./src/app/api/go/workflow
RUN cd benchmarks/load && go test ./... && go build -o /tmp/load . && cd /work
USER root
RUN mv /tmp/load /usr/local/bin/load
USER postgres
ENTRYPOINT ["node", "benchmarks/run.mjs"]
