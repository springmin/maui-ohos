#!/bin/sh
# Build and run the lightweight PlatformImage host tests without SkiaSharp or platform TFMs.
#
# Unlike Graphics.Tests, src/Graphics/tests/PlatformImage.Tests references only Graphics.csproj
# and xunit, so it runs on an OpenHarmony / minimal .NET 12 host that lacks libSkiaSharp native
# dependencies. It covers PlatformImage validation, the resampler/decode-size helpers, EXIF
# extraction/injection/orientation and the 8 orientation mappings.
#
# Env:
#   DOTNET                      dotnet host (default: dotnet)
#   PLATFORMIMAGE_NUGET_CONFIG  optional NuGet.config passed to restore (CI normally omits it)
#   PLATFORMIMAGE_RESTORE_ARGS  optional extra restore switches (word-split)
#   PLATFORMIMAGE_BUILD_ARGS    optional extra build switches (word-split)
set -eu

W="$(cd "$(dirname "$0")/../.." && pwd)"
DOTNET="${DOTNET:-dotnet}"
PROJECT="$W/src/Graphics/tests/PlatformImage.Tests/PlatformImage.Tests.csproj"
RESTORE_ARGS="${PLATFORMIMAGE_RESTORE_ARGS:-}"
BUILD_ARGS="${PLATFORMIMAGE_BUILD_ARGS:-}"
TARGET_ARGS="-p:IncludeOpenHarmonyTargetFrameworks=false -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeMacOSTargetFrameworks=false"

# shellcheck disable=SC2086
"$DOTNET" restore "$PROJECT" -v:q --nologo \
    ${PLATFORMIMAGE_NUGET_CONFIG:+--configfile "$PLATFORMIMAGE_NUGET_CONFIG"} \
    $TARGET_ARGS $RESTORE_ARGS

# shellcheck disable=SC2086
"$DOTNET" build "$PROJECT" -c Release --no-restore -v:q --nologo \
    $TARGET_ARGS $BUILD_ARGS

RUNNER="$(find "$W/artifacts/bin/PlatformImage.Tests/Release" -type f -name Graphics.Tests -perm -u+x 2>/dev/null | head -1)"
if [ -z "$RUNNER" ]; then
    printf 'run-platformimage-tests: Graphics.Tests executable not found under artifacts/bin/PlatformImage.Tests/Release\n' >&2
    exit 1
fi

"$RUNNER" --no-ansi --progress off
