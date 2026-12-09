#!/bin/sh

set -e

SCRIPT_DIR="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

v=$(head -n 1 "$PROJECT_ROOT/build/version.txt" | tr -d '\r')
currentDate=$(date +%-m%d)

version="$v.$currentDate"
imageVersion="$version"

export VERSION="${VERSION:-$imageVersion}"

echo "version: $version"
echo "image version: $VERSION"

cd "$SCRIPT_DIR"

docker buildx bake \
    --push \
    --file ./docker-bake.fast.hcl \
    --allow=fs.read=../../source \
    "$@"
