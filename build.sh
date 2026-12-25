#!/bin/sh
# Builds dist/ with the .NET SDK in Docker.
set -e
cd "$(dirname "$0")"
docker run --rm -v "$PWD:/src" -w /src -e HOME=/tmp -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
	--user "$(id -u):$(id -g)" mcr.microsoft.com/dotnet/sdk:10.0 \
	dotnet publish PosterPilot -c Release -o dist --nologo
