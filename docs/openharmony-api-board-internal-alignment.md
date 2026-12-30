# OpenHarmony API board — internal alignment (long-term maintenance ownership)

**Date:** 2026-12-24  
**Status:** internal fork/product/workload alignment completed under the long-term maintenance
ownership principle; MAUI API board / upstream maintainer disposition still pending.
**Proposal evidence:** [`openharmony-api-board-proposal-implementation.md`](openharmony-api-board-proposal-implementation.md),
[`openharmony-view-member-classification.md`](openharmony-view-member-classification.md),
[`openharmony-api-decision-packet.md`](openharmony-api-decision-packet.md).  
**Upstream review request:** opened as [`dotnet/maui#42384`](https://github.com/dotnet/maui/issues/42384)
on 2026-12-24 (with the proposal branch links and D1–D4 asks); awaiting API board/maintainer
response. No upstream implementation PR was opened.  
**OpenHarmony community RFC:** [`openharmony/community#1831`](https://gitcode.com/openharmony/community/pull/1831)
submitted 2026-12-29 (DCO passed; companion Issue/sponsor/SIG review pending). See
`runtime-ohos/docs/plans/2026-12-29-ohos-rfc-1831-review-packet.md` for the reviewer summary;
this RFC is the OpenHarmony-side governance/support/ownership umbrella and does not decide
Microsoft.Maui D1–D4 API dispositions.
**Boundary:** this is an internal alignment record only. It does not mark shipped API or merge the
proposal branch into `feature/openharmony`.

## 1. Long-term maintenance ownership principle

Each part of the surface is owned by the layer that has to maintain it after the initial PR:

| Layer / role | Long-term ownership | Decisions it owns |
| --- | --- | --- |
| Upstream .NET MAUI maintainers + MAUI API board | Public API policy, compatibility of `Microsoft.Maui.*`, API review/merge, upstream shipped-API contract | Final D1–D4 public/internal disposition; `PublicAPI.Shipped` compatibility policy |
| OpenHarmony platform / product owner (this fork) | OpenHarmony platform semantics, capability support matrix, product support commitments, device/container validation scope | D3 capability commitment and support boundaries; D4 pre-stable trim requirement; D2 surface ownership intent |
| `maui-ohos` fork maintainers | OpenHarmony slice implementation, handlers/view base, API baseline/analyzer gates, platform tests | D1/D2/D4 implementation and evidence in the fork; D2 media surface lifecycle plumbing |
| `ohos-workload` / harness / packaging maintainers | HAP packaging, templates, device/container test harnesses, feeds/releases, source-pin and caller updates | D2 harness pins; D3 capability integration/docs/templates if moved; D4 trim usage evidence and regression gates |
| Device/container test infrastructure | Physical API 20/23/26 devices, API 26 CI device, DockerHarmony amd64/arm64 matrix | Pass/fail evidence for any accepted change; release gates |

Responsibility split for the platform slice stays the documented Core/Controls boundary
(`docs/openharmony-split-boundary.md`); platform-specific policy (HAP signing, static OpenSSL,
ICU/TZDIR assets, workload feeds) remains in the fork/workload layer, not upstream generic runtime
or MAUI core.

## 2. Internal decisions (executed assumption)

| Decision | Internal position | Ownership / execution | State |
| --- | --- | --- | --- |
| **D1 — handlers + view base** | **Keep public** (43 handler types incl. `OpenHarmonyViewHandler<TVirtualView>` + `OpenHarmonyView`); do not internalize as one group | MAUI API board owns final API pattern; `maui-ohos` maintains handlers; custom-handler compatibility remains an explicit contract (existing `CompatDrawingViewHandler`, `MapHandler` and workload apps rely on it) | Confirmed internally; no code change |
| **D2 — media surface reduction** | **Internalize all 10 handler lifecycle/constructor members**; keep playback/events and `OpenHarmonyMediaElementHandler.Surface` public | `maui-ohos` owns the surface/handler implementation; `ohos-workload` owns harness pins; toolkit adapter is expected to use `handler.Surface` rather than direct `new` construction. If the board/toolkit later requires a public constructor, restore only that one member | Confirmed internally; implemented on proposal branch `bb0b341766` (+ harness `64a441f1f7`); pending board disposition |
| **D3 — capability APIs** | **Keep the 3 entry/platform types + 23 OpenHarmony capability types public for the initial additive, unshipped PR**. Do not internalize them now. Long-term: OpenHarmony platform owner owns capability semantics/support matrix; fork owns code; workload owns integration/docs/templates. If the board prefers a separate extension package, fork + workload split it before the first stable API ship | Platform/product owner owns D3 product commitment; fork/workload execute any later split; no capability API removal in the initial PR | Confirmed internally; no code change |
| **D4 — `OpenHarmonyView` surface** | **Accept the current baseline for the initial PR**; no trim now. Record category classification and complete any trim **before the first stable API ship** (or under explicit preview/breaking policy); trim category C (compositor/input/render internals) first, with usage evidence across slice tests, workload harnesses/apps and docs | Platform owner + fork own pre-stable trim and usage inventory; workload owns harness/test evidence; each trim is a separate no-behavior-change PR with baseline regeneration and `verify-slice.sh --tfm` + interaction/pixel/selftest | Confirmed internally; classification + plan recorded; no visibility change |
| **D5 (support scope, separate from API board)** | Keep API 20/23/26 arm64 as current gate; keep x64 scoped to a new bounded feasibility track after the 2026-12-24 KaihongOS/OpenHarmony x64 assessment; no release/GA claim without validation | Runtime/sdk/platform owner + CI/infra; see `runtime-ohos` `2026-12-24-ohos-x64-kaihongos-api-support-assessment.md` | Assessment recorded; implementation not started by this alignment |

## 3. Internal sign-off (role-based)

- [x] **OpenHarmony platform/product owner:** confirms D2 lifecycle ownership, D3 capability
      commitment/public initial surface, D4 pre-stable trim requirement.
- [x] **`maui-ohos` fork maintainer:** confirms D1 keep-public, D2 implementation on proposal
      branch, D4 baseline acceptance/classification.
- [x] **`ohos-workload` harness/packaging maintainer:** confirms D2 source-pin update, D3
      integration/docs ownership, D4 harness evidence ownership.
- [ ] **MAUI API board / Core and Controls maintainers:** disposition pending; external
      communication/PR requires explicit user confirmation.

## 4. Execution and communication sequence

1. Keep `proposal/openharmony-api-board-disposition` as the reversible reference branch; do not
   merge it into `feature/openharmony` or change `PublicAPI.Shipped.txt` before board disposition.
2. Internal alignment is complete; next external step is to send the decision packet, proposal
   branch evidence, D1/D3 alternative impact tables and D4 classification appendix to the MAUI API
   board / maintainers, asking for an explicit per-decision disposition.
3. After disposition: apply only accepted choices to `feature/openharmony`, regenerate baselines,
   re-run `verify-slice.sh --tfm` + interaction/pixel/selftest, then prepare an upstream PR.
4. No upstream comment/PR/tag and no release/frozen-branch change without explicit user
   confirmation.
