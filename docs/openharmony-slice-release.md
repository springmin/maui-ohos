# OpenHarmony MAUI slice — fork publication notes

This file records how the OpenHarmony slice is published from the `springmin/maui-ohos` fork.
It is intentionally separate from `README-openharmony-slice.md`, which describes the upstream
platform code and must not depend on a fork's branch/tag/release layout.

## Branch and source drop

| Item | Value |
|---|---|
| Branch | `slice/11.0.10` (MAUI 11.0.10 re-base), `feature/openharmony` (older public slice line) |
| Tag / asset (planned) | `ohos-slice-11.0.10` → `ohos-slice-11.0.10.tar.gz` + `.sha256` |
| Directory | `src/Core/src/Platform/OpenHarmony/` |

The `slice/11.0.10` branch is the current source drop: it carries the same platform slice as
`feature/openharmony` on top of the MAUI 11.0.10 upstream tree and adds the OpenHarmony port
commits, host tests and port notes. `feature/openharmony` remains the older public slice line
for the 11.0.1-era drop.

Clone the slice branch (the default branch does not carry the slice):

```sh
git clone --depth 1 --branch slice/11.0.10 https://github.com/springmin/maui-ohos.git maui-ohos
test -f maui-ohos/src/Core/src/Platform/OpenHarmony/OpenHarmonyMauiAppHost.cs && echo "slice present"
```

Or take the tarball (same tree, prefixed `ohos-slice-11.0.10/`; the release asset is created
when the 11.0.10 line is cut):

```sh
curl -LO https://github.com/springmin/maui-ohos/releases/download/ohos-slice-11.0.10/ohos-slice-11.0.10.tar.gz
tar xzf ohos-slice-11.0.10.tar.gz
test -f ohos-slice-11.0.10/src/Core/src/Platform/OpenHarmony/OpenHarmonyMauiAppHost.cs && echo "slice present"
```

## Why the fork's `main` is not fast-forwarded to the slice

The fork's `main` mirrors `dotnet/maui` at its upstream tip, while the slice branches descend
from a specific upstream baseline. The branch's first slice commit removes the rest of the
upstream tree, so fast-forwarding `main` would delete thousands of upstream files. The slice is
therefore published as a branch + tag + tarball, with a pointer from the fork's default branch.
