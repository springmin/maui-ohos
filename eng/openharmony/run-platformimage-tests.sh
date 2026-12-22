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
#   PLATFORMIMAGE_TEST_TFM      optional host TFM override (e.g. net11.0) to build/run the
#                               lightweight tests on a public SDK where the repo default is net12.0
#   PLATFORMIMAGE_NUGET_CONFIG  optional NuGet.config passed to restore (CI normally omits it)
#   PLATFORMIMAGE_RESTORE_ARGS  optional extra restore switches (word-split)
#   PLATFORMIMAGE_BUILD_ARGS    optional extra build switches (word-split)
set -eu

W="$(cd "$(dirname "$0")/../.." && pwd)"
DOTNET="${DOTNET:-dotnet}"
PROJECT="$W/src/Graphics/tests/PlatformImage.Tests/PlatformImage.Tests.csproj"
TEST_TFM="${PLATFORMIMAGE_TEST_TFM:-}"
RESTORE_ARGS="${PLATFORMIMAGE_RESTORE_ARGS:-}"
BUILD_ARGS="${PLATFORMIMAGE_BUILD_ARGS:-}"
TARGET_ARGS="-p:IncludeOpenHarmonyTargetFrameworks=false -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeMacOSTargetFrameworks=false"
HOST_TFM_ARGS=""
if [ -n "$TEST_TFM" ]; then
    case "$TEST_TFM" in
        net[0-9]*.[0-9]*) ;;
        *) printf 'run-platformimage-tests: invalid PLATFORMIMAGE_TEST_TFM %s (expected e.g. net11.0)\n' "$TEST_TFM" >&2; exit 1 ;;
    esac
    DOTNET_MAJOR="${TEST_TFM#net}"
    DOTNET_MAJOR="${DOTNET_MAJOR%%.*}"
    DOTNET_MINOR="${TEST_TFM#net${DOTNET_MAJOR}.}"
    case "$DOTNET_MINOR" in
        *[!0-9]*|'') printf 'run-platformimage-tests: invalid PLATFORMIMAGE_TEST_TFM %s\n' "$TEST_TFM" >&2; exit 1 ;;
    esac
    HOST_TFM_ARGS="-p:_MauiDotNetVersionMajor=${DOTNET_MAJOR} -p:_MauiDotNetVersionMinor=${DOTNET_MINOR}"
fi

# shellcheck disable=SC2086
"$DOTNET" restore "$PROJECT" -v:q --nologo \
    ${PLATFORMIMAGE_NUGET_CONFIG:+--configfile "$PLATFORMIMAGE_NUGET_CONFIG"} \
    $TARGET_ARGS $HOST_TFM_ARGS $RESTORE_ARGS

# shellcheck disable=SC2086
"$DOTNET" build "$PROJECT" -c Release --no-restore -v:q --nologo \
    $TARGET_ARGS $HOST_TFM_ARGS $BUILD_ARGS

if [ -n "$TEST_TFM" ]; then
    RUNNER="$W/artifacts/bin/PlatformImage.Tests/Release/$TEST_TFM/Graphics.Tests"
    [ -x "$RUNNER" ] || RUNNER=""
else
    RUNNER="$(find "$W/artifacts/bin/PlatformImage.Tests/Release" -type f -name Graphics.Tests -perm -u+x 2>/dev/null | head -1)"
fi
if [ -z "$RUNNER" ]; then
    printf 'run-platformimage-tests: Graphics.Tests executable not found under artifacts/bin/PlatformImage.Tests/Release%s\n' "${TEST_TFM:+/$TEST_TFM}" >&2
    exit 1
fi

"$RUNNER" --no-ansi --progress off
