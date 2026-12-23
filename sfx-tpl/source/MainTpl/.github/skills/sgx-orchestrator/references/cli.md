# SGX CLI Contract

Source: SGX README, sections Run SGX, Command Reference, and Diagnostics And Exit Status. The installed SGX executable must be on `PATH` with its required .NET runtime. If the installed help differs from this reference, stop before using the incompatible option.

| Entry point | Arguments | Result |
| --- | --- | --- |
| `sgx --help` | None | Both command usages. |
| `sgx validate --help` | None | Validation usage. |
| `sgx generate --help` | None | Generation usage and aggregate-only guidance. |
| `sgx --version` | None | Assembly version. |
| `sgx validate` | `--model-file <path>`; optional `--format <text or json>` | Load and validate YAML without generating files. |
| `sgx generate` | `--model-file <path>` and optional flags below | Load YAML, plan selected files, then check or write the destination. |

Help and version print plain text to stdout and exit `0`; do not combine them with any other option.

| Option | Commands | Argument and repetition | Default and effect |
| --- | --- | --- | --- |
| `--model-file` | Both | One path, exactly once | Required; resolve relative paths from the current directory. |
| `--format` | Both | `text` or `json`, at most once | `text`; formats results and diagnostics, not generated files. |
| `--layer` | Generate | `domain`, `application`, `infrastructure`, or `webapi` per occurrence; repeatable | Domain only if omitted; explicit values select exactly those layers, deduplicated. |
| `--module` | Generate | One module name per occurrence; repeatable | All modules if omitted; otherwise the union of named modules. |
| `--model` | Generate | One aggregate root name per occurrence; repeatable | All eligible roots if omitted; otherwise the union of named roots within eligible modules. |
| `--aggregate-only` | Generate | No value, at most once | Off. Requires explicit `--model` and `--layer`; omits shared Infrastructure and Web API module wiring. |
| `--output` | Generate | One directory, at most once | Current directory (`.`); supply explicitly for scoped work. |
| `--dry-run` | Generate | No value, at most once | Off. Plans and checks destinations without creating directories or writing files. |
| `--overwrite` | Generate | No value, at most once | Off. Permits replacing selected existing regular files without bypassing path safety. With `--dry-run` it only permits previewing those paths. |

Pass each option and value as separate argument tokens. Quote names or paths with spaces, and repeat flags rather than using comma lists or `--option=value`. Options can appear in any order after the command. Commands, flags, format values, and layer values are case-sensitive. There are no short aliases or positional model/output arguments.

Module selection restricts eligible roots before model selection. Use normalized names, not wildcards. Without `--aggregate-only`, one name can select matching roots in multiple modules. With it, that match is ambiguous; use `--module` to narrow the selection. Explicit layers do not add prerequisite layers.

| Exit | Meaning | Examples and next step |
| --- | --- | --- |
| `0` | Command succeeded | Review generation paths and prerequisites; success does not prove a build passes or a preview can be written. |
| `1` | Usage or selection error | `invalid-arguments` for unsupported or missing arguments, duplicate single-use options, or generation flags on validation; `unknown-module`, `unknown-model`, or `ambiguous-model` for selectors. Correct the arguments. |
| `2` | Model load, validation, or planning diagnostics | `invalid-yaml` includes location details. Correct the reported issue before proceeding. |
| `3` | Generation output check or write failed | `output-exists`, `unsafe-output`, or `output-error`. Check existing files, destination types, and permissions. A dry run can also exit `3`. |

Text success goes to stdout. Generation uses `Planned:`, `Generated:`, and `Requires:` for preview paths, written paths, and prerequisites respectively. Text errors go to stderr as `<path>: <message> [<code>]`.

JSON mode writes one result to stdout, including for errors. Check the process exit code separately. Each diagnostic has `code`, `path` (model location, option, or output path), and `message`.

- **Validate:** `model` is public parsed metadata with defaults on success and `null` on failure; `diagnostics` is empty on success. The result excludes `Graph`, `StorageDiagnostics`, and resolved output paths.
- **Generate:** `dryRun` is a boolean; `paths` contains relative output file paths (already prefixed with `backend/src/`); `diagnostics` contains diagnostic records; `prerequisites` contains relative required paths not included in the plan. On failure, both path arrays are empty even if an interrupted write changed files. Planning and preflight precede writes, but writes are not transactional. On argument errors, `dryRun` reflects whether the parser processed that flag before failing.