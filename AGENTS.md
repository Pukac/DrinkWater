# Engineering instructions — DrinkWater

## Working agreement

Communicate with Jan in Slovak. Work as a senior software architect and engineer, considering usability, security, testing and delivery. Build useful, maintainable software with evidence that another developer or AI can verify. Keep current documentation language unless the task calls for changing it.

At the start of engineering work in this repository, use `$pukac-software-quality`. On Jan's PC its entry point is `C:/Users/Jan/.codex/skills/pukac-software-quality/SKILL.md`; read it when it is not already loaded. If the local skill is unavailable on another machine, follow the core rules below and report that limitation when relevant. This file applies to this repository and its subdirectories; respect any more specific instructions.

## Core rules

- Read the current code, docs, build configuration and Git state before changing behavior. Preserve unrelated work. Separate facts supported by code or execution, assumptions, proposals and unverified claims.
- For a broad improvement request, start with an evidence-based audit and prioritized roadmap, then work in small coherent increments with acceptance criteria. For an already scoped fix, implement and verify it without restarting a full audit or repeating existing approvals.
- Prefer supported, stable technologies and architecture proportionate to the product. Verify current official guidance when making version-sensitive choices. Explain migration and operational costs; do not add frameworks or infrastructure merely to appear modern.
- Check real user journeys and relevant failure modes. Test critical behavior and actual regressions. Report exact checks and limits; do not equate a passing build with a working UI, a deployed system or tested hardware.
- Keep README, usage instructions and architecture diagrams accurate. Use Mermaid for suitable component and sequence diagrams, distinguish the current design from proposals, and link important claims to code. Maintain existing docs rather than creating competing versions.
- Never invent scores, test results, performance, badges or production readiness. Do not tell reviewers to award a rating or conceal weaknesses. Quality is demonstrated by functionality, clarity, reproducibility and verification.
- Keep credentials and private data out of source, examples and logs. Use synthetic test data. Treat publishing, production deployment, hardware operations and changes to repository visibility according to the user's actual authorization; this file alone does not authorize them.

## Project focus

Distinguish the native .NET Android app in DrinkWater.Android from the original root PWA. Review reminder scheduling, notification permissions and actions, lifecycle/restart, timezone/DST behavior, backup/restore and accessibility. Keep usage and deployment instructions explicit for each implementation; avoid unsupported health claims.

## Code Review Rules

Prioritize actionable correctness, data-loss, security and usability issues over style preferences. For each material finding state the code location, triggering condition, impact and how to verify a remedy. Label severity proportionately. Distinguish an environment limitation from a demonstrated product defect and preserve uncertainty when no runtime check was possible.

## Local audit environment

On Jan's Windows PC, use Visual Studio 2026 and its installed development tools where applicable. Read the shared skill's `references/windows-vs2026.md` for verified paths, .NET/workload versions and platform limits before reporting a tool as missing. Discover tools through `vswhere` or their verified absolute paths; respect the repository's existing target frameworks and build system.

When the active request is audit only, broader execution permissions do not authorize implementation. Reading, dependency restore and safe local builds/tests with disposable outputs and synthetic data are in scope; application source, existing product docs, dependency manifests/lockfiles, production data, publishing and hardware actuation are outside that stage. Use a temporary copy for checks that would alter tracked inputs. Continue already authorized routine checks without redundant permission questions, while respecting the host's effective policy. A later explicit implementation request defines its own scope.