# SGX Model Authoring

Source: SGX README, YAML Authoring Reference. Read only the sections needed for the request. For layer-sensitive edits consult the applicable sections of [layer contracts](./layers.md).

## Resolve and edit

- Honor an explicit path. Otherwise look for a unique credible workspace SGX YAML model with the v1 document shape; exclude fixtures, examples, scratch outputs, and OpenSpec configuration by default. Ask if no canonical path or multiple paths qualify. Creation needs one unused path and a known application/module intent; do not overwrite an existing model.
- Identify module, aggregate root, and owned member or property by normalized name and containment. Ask before editing if identity, scope, or intended values are ambiguous. Do not select by plural, fuzzy match, or first match.
- Add only absent targets. Update only specified fields. For rename or delete, inspect inbound and outbound `target` references, indexes, operation/route keys, implicit names (plural, navigation, foreign keys, tables), generated paths and module/host wiring. Enumerate required coordinated changes; stop for unresolved choices instead of cascading, retargeting, or deleting outputs. Do not rewrite references unrelated to the requested target.
- Use a structured YAML reader to resolve nodes where available, then apply localized edits to preserve comments, formatting, ordering and unrelated settings. Do not serialize SGX's default-expanded JSON back to YAML. If aliases or shared nodes make a local edit affect another target, stop and clarify.

## Stage and save

1. Capture the canonical bytes (or absence) and inspect existing local edits. Stage the candidate separately; compare its exact diff, including comments and untouched fields, with the requested change. Do not save an ambiguous diff.
2. Run `sgx validate --model-file <candidate> --format json`; check the exit code and diagnostic paths/codes. Check that the intended metadata is reflected where exposed; unknown ordinary keys can be silently ignored.
3. Dry-run affected layers with explicit `--layer` values and a safe disposable destination. Select the affected roots with separate `--module` and `--model` tokens; split commands when necessary and inspect paths, diagnostics and prerequisites. For route/storage naming changes run the affected layer against the full staged model in clean scratch with no selectors; also compare against host routes or mappings when present. Distinguish prerequisites intentionally absent in scratch from unexpected dependencies in the intended environment; never infer that either plan is build-ready. If the required validation, planning or impact check cannot be completed, leave the canonical model unchanged.
4. A preview, including an edit preview, leaves canonical bytes unchanged. For an authorized edit, recheck the original bytes or absence before saving exactly the reviewed candidate. Save canonical YAML before any separately authorized source generation and use that saved file as the write input. If generation later fails, retain the saved YAML, report it and inspect output drift.

## Document and names

Use a single mapping document. `version` must be the plain or `!!int` value `1`; `name` and a nonempty `modules` sequence are required. Each module has `name`, optional `schema`, and `aggregates` (empty by default). `defaults` optionally defines model-wide `setterMode` (`public` by default, or `private`), `softDelete` (`true`), and `databaseProvider` (`postgresql`). An aggregate requires `name`; supports `plural` (Humanizer default), `softDelete` override, `properties`, `members`, `relationships`, `operations`, `routes`, `table`, and `indexes`. Omitted optional keys get defaults; explicit null is not a substitute. Collections of mappings are YAML sequences, not keyed maps. Keys and grammar tokens are case-sensitive. Boolean scalars are plain `true`/`false` (also title or upper case) or explicitly `!!bool` tagged; not `yes`/`no` or untagged strings.

Symbol names use ASCII letters/digits, start with a letter, allow one space, hyphen or underscore between words, and reject leading/trailing whitespace and portable device names (`CON`, `PRN`, `AUX`, `NUL`, `COM1` through `COM9`, `LPT1` through `LPT9`). Normalization joins words, uppercases their first letters, preserves other casing, and comparisons ignore case. Modules are unique model-wide; roots, owned types, typed IDs and links share module symbol space, and plurals are unique per module. Avoid synthesized member collisions (`Id`, `Guid`, `Set<Property>`, events, and soft-delete members when enabled). SGX supplies IDs; values have no domain ID.

```yaml
version: 1
name: SalesApp
modules: [{name: Sales, aggregates: [{name: Order}]}]
```

## Scalar properties

Each property requires `name`; `type` defaults to `string` and supports `bool`, `byte`, `short`, `int`, `long`, `float`, `double`, `decimal`, `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, or a [declared domain enum](#shared-domain-enums). Use boolean `nullable` (default `false`), never a `?` type suffix. No scalar arrays or arbitrary CLR types. `minLength`/`maxLength` are nonnegative `Int32` values for strings only. `min`/`max` are invariant numeric scalars within the declared numeric type; integers need integral text and floats must be finite. Minimum cannot exceed maximum. `column` changes persistence facets, not CLR type or nullability.

### Shared domain enums

Declare enums under their owning module's `enums`, alongside `aggregates`. Use SGX symbol naming rules for enum and member names. Normalized enum names must be unique across the model, ignoring case, and built-in scalar type names are reserved. The `values` list must be nonempty; after normalization and ignoring case, members must be unique and cannot match the owning enum's name. Members get consecutive `Int32` values in declaration order. The optional signed `startValue` defaults to `1`; the last member must still fit in `Int32`.

Use the declared enum name as the property `type`, without a module prefix, in the owner or another module. When a public Create selection omits a required enum property, use its exact generated member name as the `createDefaults` literal, not a backing integer. See [layer contracts](./layers.md) for cross-module references and generated behavior.

```yaml
version: 1
name: EnumApp
modules:
  - name: Catalog
    enums:
      - name: OrderState
        startValue: 10
        values: [Pending, Approved, Cancelled]
    aggregates:
      - name: Product
  - name: Sales
    aggregates:
      - name: Order
        operations: [Create, Update, Get, List]
        commandFields:
          Create: [Title]
          Update: [Title, State, PreviousState]
        readFields:
          Get: [Title, State, PreviousState]
          List: [State]
        createDefaults:
          State: { value: Approved }
        properties:
          - { name: Title }
          - { name: State, type: OrderState }
          - { name: PreviousState, type: OrderState, nullable: true }
```

## Ownership and relationships

- `members` is a flat sequence on the root. Each member needs `name`, `kind: entity` or `valueObject`; `cardinality` defaults to `one` and also accepts `many`. `navigation` defaults to the name or its plural. `required` defaults to `true` (set `false` for optional singleton); `nonEmpty` defaults to `false` and applies only to `many`. `ownerScoped` defaults to `true` for entities; `false` changes the typed ID, not ownership. Members can declare `properties`, `storage`, `indexes`, and `relationships`; only roots and entities can have nonempty relationships.
- Relationships require `name` and `target`; `Type` resolves within the source module, `Module.Root` or `Root.Entity` must resolve to one identified type across both interpretations, and `Module.Root.Entity` qualifies an owned entity. Forward references work; aliases such as `plural`, `foreignKey`, `navigation`, and `link` are not target identities. Values cannot be targets.
- Relationship `cardinality` defaults to `manyToOne`; `oneToOne` and `manyToMany` are supported. Scalar references use `required` (default `true`) and `foreignKey` (default `<Relationship>Id`); a scoped target also reserves an owner key (remove exact trailing `Id` if present, append `OwnerId`). Links require `link`, optionally use `navigation` (singularized relationship plus `Ids`), and use `nonEmpty`, not `required`, to enforce collection size. `deleteBehavior` defaults to `restrict`; Infrastructure accepts `setNull` only on optional scalar references, and no cascade.

## Operations, routes, and storage

Omitted `operations` enables `[Get, List, Create, Update, Delete]`; an explicit list replaces them and `[]` enables none. Keep existing choices and materialize the five defaults when adding a custom operation to an implicit list unless the user asks otherwise. Use distinct normalized operation names; standard names canonicalize, all others are custom commands with placeholder logic. When changing enabled operations, recheck `routes`, `commandFields`, and `readFields` keys against the resulting operations, and remove or revisit `createDefaults` if Create or its selection changes. Only declared custom operations can receive `routes` entries. Use a resource-relative path with one full `{id}` segment and ASCII letters, digits, `-`, `_`, `.`, `~` in literal segments. No empty, `.` or `..` segments, leading/trailing slash, query, fragment, or other placeholders. Quote a lone `{id}`; SGX emits `{id:int}` itself.

### Operation field selections

- `commandFields` selects top-level input fields for enabled `Create`, `Update`, or custom operations, not `Delete`. `readFields` selects top-level output fields independently for enabled `Get` and `List`. An absent operation entry uses that operation's default fields. An explicit `[]` makes Create or a custom command bodyless, or a read ID-only. Update cannot be empty.
- Select normalized property, relationship key, or navigation names, with no duplicates. For an owner-scoped command reference, select both its owner key and foreign key, or neither. Root IDs are not selectable. Reads always include `Id`; Update, Delete, and custom commands receive the root ID from the route, not JSON. Selecting an owned member or link collection includes its full nested contract; selection does not project individual nested fields.
- For an explicitly selected public Create, `createDefaults` supplies omitted root scalars. Every omitted required scalar needs a valid typed `{ value: ... }` literal or `{ utcNow: true }` for `DateTime` or `DateTimeOffset` only. Literals must satisfy declared bounds and effective storage length, precision, and scale without truncation or rounding. The handler computes `utcNow`; a `DateTimeOffset` literal is normalized to UTC without changing its instant. Defaults are not executable code and do not implement private or custom placeholders.
- Keep required relationships, required owned members, and nonempty collections in the public Create selection; scalar defaults cannot replace them. Omitted optional fields without defaults stay unset and omitted collections stay empty where allowed.

This standalone model uses bodyless public Create (the default setter mode), title-only Update, distinct Get and List shapes, and a bodyless custom command. See the [layer contracts](./layers.md) and [disposable smoke test](./verification.md#operation-field-selections).

```yaml
version: 1
name: SalesApp
modules:
  - name: Sales
    aggregates:
      - name: Order
        operations: [Get, List, Create, Update, Approve]
        commandFields:
          Create: []
          Update: [Title]
          Approve: []
        readFields:
          Get: [Title, State]
          List: [Title]
        createDefaults:
          Title: { value: Untitled }
          State: { value: pending }
          Priority: { value: 3 }
          CreatedAt: { utcNow: true }
          RecordedAt: { value: '2026-01-01T10:00:00+02:00' }
        properties:
          - { name: Title, minLength: 1 }
          - { name: State, minLength: 1, maxLength: 12 }
          - { name: Priority, type: int, min: 1, max: 5 }
          - { name: CreatedAt, type: DateTimeOffset }
          - { name: RecordedAt, type: DateTimeOffset }
          - { name: InternalNote, nullable: true }
```

For `schema`, `table`, member `storage`, `indexes`, and property `column`, see [Infrastructure](./layers.md#infrastructure). Use property names rather than SQL names in index declarations. Route overlap and several storage constraints are checked only during generation planning; see [Web API](./layers.md#web-api) and Infrastructure.