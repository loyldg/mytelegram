variable "VERSION" {
    default = "latest"
}

variable "BUILD_CONFIGURATION" {
    default = "Release"
}

variable "REGISTRY_URLS" {
    default = "localhost:8500"
}

# Default to multi-arch (linux/amd64 + linux/arm64); override via PLATFORMS env var if needed
variable "PLATFORMS" {
    default = "linux/amd64,linux/arm64"
}

# Optional: set to e.g. "localhost:8500/buildcache" to enable remote registry layer cache
variable "CACHE_REGISTRY" {
    default = ""
}

variable "SERVICES" {
    default = [
        "mytelegram-auth-server",
        "mytelegram-gateway-server",
        "mytelegram-messenger-command-server",
        "mytelegram-messenger-query-server",
        "mytelegram-sms-sender",
        "mytelegram-data-seeder"
    ]
}

function "image_tags" {
    params = [service]

    result = REGISTRY_URLS == "" ? [
        "${service}:${VERSION}",
        "${service}:latest"
    ] : flatten([
        for registry in split(",", REGISTRY_URLS) : [
            "${trimspace(registry)}/${service}:${VERSION}",
            "${trimspace(registry)}/${service}:latest"
        ]
    ])
}

target "_common" {
    context    = "../../source"
    dockerfile = "../build/docker/Dockerfile.fast"

    args = {
        BUILD_CONFIGURATION = BUILD_CONFIGURATION
    }

    platforms = PLATFORMS == "" ? [] : [for p in split(",", PLATFORMS) : trimspace(p)]

    cache-from = CACHE_REGISTRY == "" ? [] : [
        "type=registry,ref=${CACHE_REGISTRY}:buildcache"
    ]
    cache-to = CACHE_REGISTRY == "" ? [] : [
        "type=registry,ref=${CACHE_REGISTRY}:buildcache,mode=max"
    ]
}

target "mytelegram" {
    inherits = ["_common"]

    matrix = {
        service = SERVICES
    }

    name   = service
    target = service
    tags   = image_tags(service)
}

group "default" {
    targets = ["mytelegram"]
}
