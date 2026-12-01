# Agent development skills

Six pinned agent skills are installed under `.agents/skills` (exact revisions, blob hashes and SHA-256 checksums in [.agents/skills/sources.lock.json](../.agents/skills/sources.lock.json)). Repository rules in [AGENTS.md](../AGENTS.md) — `.NET 11`, shared Avalonia UI, F# domain/scripting preference, lean validation and the macOS build-only policy — always take precedence over generic skill examples.

| Skill | Source | Purpose |
| --- | --- | --- |
| [Ponytail](../.agents/skills/ponytail/SKILL.md) | Pinned local snapshot | Default coding style (full mode): minimal diffs, no unnecessary abstractions, concise human-readable replies |
| [Avalonia](../.agents/skills/avalonia/SKILL.md) | `linuxdevel/Avalonia-skills` | Avalonia 12.1.4 UI, styling, input, rendering, performance and Android guidance |
| [.NET Performance Engineering](../.agents/skills/dotnet-performance/SKILL.md) | `wieslawsoltes/Performance-Skill` | Measure startup, browser, preview, allocation or rendering costs before optimizing |
| [GitHub Actions Efficiency](../.agents/skills/github-actions-efficiency/SKILL.md) | `github/awesome-copilot` | Workflow triggers, caches, duplicate work elimination and lean release pipelines |
| [.NET Test Audit](../.agents/skills/dotnet-test-audit/SKILL.md) | `TheAngryByrd/dotnet-reliability-skills` | Audit C#/F# test value and remove redundant checks while preserving safety and compatibility contracts |
| [Variant Analysis](../.agents/skills/variant-analysis/SKILL.md) | `trailofbits/skills` | Hunt for other occurrences of a confirmed bug using narrow, direct searches |

These skills are agent reference files, not GARbro runtime dependencies. Load only the skill and reference files relevant to the current task.
