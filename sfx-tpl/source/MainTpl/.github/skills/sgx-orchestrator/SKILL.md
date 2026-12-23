---
name: sgx-orchestrator
description: 'Use SGX to show CLI help or version, validate an SGX YAML model, create or edit models, preview generated C# paths, or generate selected backend layers.'
---

# SGX Orchestrator

Read the [SGX CLI reference](./references/cli.md) first. Use the installed `sgx` on `PATH`; do not substitute a source checkout, build, handwritten C#, or undocumented flags. If the executable or required option is unavailable, report the prerequisite or mismatch and stop the affected operation.

1. **Help or version:** Run the exact requested help or version command. Do not locate a model, load authoring or generation guidance, or modify files.
2. **Validation only:** Use the model path supplied by the user. If omitted, use a unique credible workspace SGX model, excluding fixtures and OpenSpec configuration; if none or several qualify, ask for the path. Run `sgx validate --model-file <path> --format json`, report the exit status and diagnostics, and do not load layer or generation guidance or write files.
3. **Model creation or edit:** Read [model authoring](./references/model.md). Load only relevant [layer sections](./references/layers.md) for affected constraints. Stage, validate, and preflight the candidate before saving the exact reviewed YAML diff. Editing a model alone never writes generated source.
4. **Preview or generation:** Read [scoped regeneration](./references/regeneration.md). Resolve the model, output, roots, and layers explicitly. Use `--overwrite` for the scoped dry run and write by default; omit it when the user asks to preserve existing files. A generation request authorizes replacement within the exact validated scope without a second approval. A preview-only request never writes. For edit-plus-generate, stage and preflight first, then use the saved canonical YAML for the final preview and write.