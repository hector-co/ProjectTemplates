# Harness routing

Use the delegation tool exposed by the active runtime. No specific client or executable is required.

| Runtime | Profile key | Worker capability to use |
| --- | --- | --- |
| GitHub Copilot in VS Code | `github-copilot` | Fresh writable subagent, not a read-only exploration role. |
| Codex | `codex` | New writable subagent without copying the conversation. |
| Claude Code | `claude` | Native Agent tool with a fresh writable agent. |
| OpenCode | `opencode` | Fresh writable subagent child session. |

Verify that workers share the current worktree and approval boundaries. For other clients, use their equivalent native delegation only when these guarantees can be established. Apply a model override only through a native field or a preconfigured matching role, never as an instruction in the worker prompt. Do not change global settings or add model-specific roles during a run. If no suitable worker is available, follow the canonical skill's manual handoff or authorized in-session fallback.