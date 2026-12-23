# Disposable SGX Verification

Use the installed `sgx` and a temporary directory outside the real output tree. Store this model as `model.yml` there:

```yaml
version: 1
name: SalesApp
modules:
  - name: SalesOps
    aggregates:
      - name: Order
        operations: [Get]
        members:
          - name: Address
            kind: valueObject
            properties: [{name: Street}]
        relationships: [{name: Invoice, target: Invoice}]
      - {name: Invoice, operations: [Get]}
  - name: Catalog
    schema: catalog
    aggregates:
      - {name: Order, operations: [Get]}
```

## Live CLI checks

From the temporary directory using PowerShell 7, record SGX version, help and subcommand help exit `0`. Run `sgx validate --model-file model.yml --format json` and expect exit `0` with an empty diagnostics array; for a second file containing `modules: [` expect exit `2` and `invalid-yaml`. Check `$LASTEXITCODE` immediately after each command.

```powershell
sgx generate --model-file model.yml --output baseline --format json --layer domain --layer application --layer infrastructure --layer webapi
$overlay = @('generate', '--model-file', 'model.yml', '--output', 'baseline', '--format', 'json', '--module', 'SalesOps', '--model', 'Order', '--layer', 'infrastructure', '--layer', 'webapi', '--aggregate-only')
sgx @overlay --dry-run --overwrite
```

The baseline and preview should exit `0` with no diagnostics or prerequisites. Expected preview paths, relative to `baseline`:

```text
backend/src/SalesOps/SalesOps.Infrastructure/DataAccess/OrderRepository.cs
backend/src/SalesOps/SalesOps.Infrastructure/DataAccess/Orders/OrderConfiguration.cs
backend/src/SalesOps/SalesOps.Infrastructure/Features/Orders/Get/GetOrderHandler.cs
backend/src/SalesOps/SalesOps.Infrastructure/Features/Orders/OrderReadMapping.cs
backend/src/SalesOps/SalesOps.WebApi/Endpoints/OrderEndpoints.cs
```

Add a test marker to each of those five existing files and record the recursive path-to-SHA256 map and the YAML hash. Repeat `sgx @overlay --dry-run --overwrite`; expect exit `0`, the same five planned paths, and no changed hashes. For the preservation opt-out, run `sgx @overlay --dry-run`; expect exit `3` with `output-exists`, empty result `paths`, and no changed hashes. Stop there for the opt-out. For default generation in this disposable fixture, run `sgx @overlay --overwrite`, removing only `--dry-run` from the default preview; expect exit `0`, the same path set, no added/deleted files, hash changes only at the five marked paths, and unchanged YAML. A preview against a new destination should leave it absent and report unplanned Domain/Application prerequisites; omitting the module selector should exit `1` with `ambiguous-model`.

For stale output, make a revision of the model with `SalesOps.Order.operations: []`, leaving the other roots alone. Dry-run full four-layer plans for both revisions into clean scratch. Compare by ownership: the old Order read query/DTO, handler/read mapping, and endpoint are stale candidates; module mappers may need content updates without a path change. A dry-run never deletes them. For collision coverage, set `SalesOps.Order.table: invoices` in a staging copy and run a full-model Infrastructure dry-run; expect `storage-collision`. In a separate copy set `SalesOps.Order.operations: [Approve, Cancel]` with `routes: {Approve: "actions/{id}", Cancel: "actions/{id}"}`; expect `route-collision` in a full-model Web API dry-run. Inspect actual host routes/mappings separately in real work.

## Generated public and private writes

In a new temporary directory outside the real output tree, save this standalone fixture as `writes-default.yml`:

```yaml
version: 1
name: SalesApp
modules:
  - name: Sales
    aggregates:
      - name: Order
        operations: [Create, Update, Delete, Enable]
        properties:
          - {name: Label}
          - {name: Note, nullable: true}
        members:
          - name: Detail
            kind: valueObject
            required: false
            properties: [{name: Text}]
          - name: Line
            kind: entity
            cardinality: many
            properties: [{name: Quantity, type: int}]
          - name: Tag
            kind: valueObject
            cardinality: many
            properties: [{name: Text}]
        relationships:
          - {name: Product, target: Catalog.Product, required: false}
          - {name: FeaturedItem, target: Catalog.Product.Item, required: false}
          - {name: RelatedProducts, target: Catalog.Product, cardinality: manyToMany, link: OrderRelatedProduct}
  - name: Catalog
    aggregates:
      - name: Product
        operations: []
        members:
          - name: Item
            kind: entity
            cardinality: many
            properties: [{name: Label}]
```

Make copies named `writes-public.yml` and `writes-private.yml`. Add `defaults: {setterMode: public}` and `defaults: {setterMode: private}`, respectively, at the top level, leaving the original without `defaults`. In PowerShell 7, generate Domain and Application together as an intentional disposable baseline. Do not filter by module or root: the generated Catalog Domain files are prerequisites for Sales. Do not select Infrastructure for this fixture with a scoped owned target.

```powershell
foreach ($mode in 'default', 'public', 'private') {
    $model = "writes-$mode.yml"
    $output = "writes-$mode-out"
    sgx validate --model-file $model --format json
    if ($LASTEXITCODE -ne 0) { throw "Validation failed: $model" }
    $selection = @('generate', '--model-file', $model, '--output', $output, '--format', 'json', '--layer', 'domain', '--layer', 'application')
    $preview = sgx @selection --dry-run --overwrite
    if ($LASTEXITCODE -ne 0) { throw "Preview failed: $model" }
    $plan = $preview | ConvertFrom-Json
    if ($plan.diagnostics -or $plan.prerequisites -or -not $plan.paths -or (Test-Path $output)) {
        throw "Unexpected disposable plan or output state: $model"
    }
    if ($plan.paths -notcontains 'backend/src/Catalog/Catalog.Domain/Models/Product.cs' -or
        ($plan.paths -notmatch '^backend/src/(Sales|Catalog)/\1\.(Domain|Application)/')) {
        throw "Unexpected layer scope or missing Catalog Domain prerequisite: $model"
    }
    $written = sgx @selection --overwrite
    if ($LASTEXITCODE -ne 0) { throw "Generation failed: $model" }
    $result = $written | ConvertFrom-Json
    if ($result.diagnostics -or $result.prerequisites -or -not $result.paths -or
        (Compare-Object $plan.paths $result.paths)) { throw "Write differs from preview: $model" }
}
```

Inspect `backend/src/Sales/Sales.Domain/Models/Order.cs` and the Create, Update, Delete, and Enable command and validator files under `backend/src/Sales/Sales.Application/Features/Orders/` in each output. Use `Select-String -Pattern '\bSet(Label|Note|Detail)\s*\('` on the root and standard commands: expect no matches in either public output, and expect those mutation wrappers in the private root. Check the remaining source assertions against the [Domain](./layers.md#domain) and [Application](./layers.md#application) contracts:

- In each public output, the root exposes writable `Label`, `Note`, and `Detail`, keeps the `Label` null guard, and keeps `Change` and owner-managed methods. Check the constructor and repository add, preflight before mutation (including `FeaturedItem` via the repository for its owner, `Product`), direct scalar/typed-key/single-value assignments, Update clearing `Note`, `ProductId`, both `FeaturedItem` key components, and `Detail` when absent, and owner methods for lines, tags, and links. Delete uses repository removal. Check one save and the persisted ID per successful standard write.
- The private root retains mutation APIs including the owner-managed methods. Check command and validator files in all modes; private standard handlers and all Enable handlers throw an operation-specific `NotImplementedException`.

A successful plan or assembly version does not prove that the generated source matches the current contract. If the installed `sgx` fails these source assertions, record the mismatch as blocked; do not build or substitute a source checkout.

## Operation field selections

In PowerShell 7, run this from a new temporary directory outside the repository. Use only `sgx` on `PATH`. Use the standalone `Sales.Order` YAML from [Operation field selections](./model.md#operation-field-selections) as `operation-fields.yml`. The two variants each change one thing. A passing check must reject both for the intended reason, not because of malformed YAML, an unrelated model error, or an unsupported flag.

```powershell
$model = 'operation-fields.yml'
$output = 'operation-fields-out'
if (Test-Path $output) { throw 'Use an unused disposable destination' }
$selection = @('generate', '--output', $output, '--format', 'json', '--module', 'Sales', '--model', 'Order', '--aggregate-only', '--layer', 'domain', '--layer', 'application', '--layer', 'infrastructure', '--layer', 'webapi')
$validated = sgx validate --model-file $model --format json
$status = $LASTEXITCODE
if ($status -ne 0 -or ($validated | ConvertFrom-Json).diagnostics) { throw "Validation failed: $validated" }
$preview = sgx @selection --model-file $model --dry-run --overwrite
$status = $LASTEXITCODE
$plan = $preview | ConvertFrom-Json
if ($status -ne 0 -or -not $plan.dryRun -or $plan.diagnostics -or $plan.prerequisites -or -not $plan.paths -or (Test-Path $output)) {
  throw "Unexpected disposable plan or output state: $preview"
}

$yaml = Get-Content -LiteralPath $model
$cases = @(
  @{ Name = 'empty-update'; Lines = $yaml.Replace('Update: [Title]', 'Update: []'); Operation = 'Update'; Message = 'Update must select at least one field' }
  @{ Name = 'missing-create-default'; Lines = @($yaml | Where-Object { $_ -notlike '*Title: { value: Untitled }*' }); Operation = 'Create'; Message = "Public Create cannot omit required field 'Title'" }
)
$problems = @()
foreach ($case in $cases) {
  if (-not (Compare-Object $yaml $case.Lines)) { throw "Fixture variant did not change: $($case.Name)" }
  $variant = "$($case.Name).yml"
  Set-Content -LiteralPath $variant -Value $case.Lines -Encoding utf8
  $result = sgx validate --model-file $variant --format json
  $status = $LASTEXITCODE
  if ($status -eq 0) {
    $result = sgx @selection --model-file $variant --dry-run --overwrite
    $status = $LASTEXITCODE
  }
  $expected = ($result | ConvertFrom-Json).diagnostics | Where-Object {
    $_.path -like "*.commandFields.$($case.Operation)" -and $_.message -like "*$($case.Message)*"
  }
  if ($status -ne 2 -or -not $expected) { $problems += "$($case.Name) exited ${status}: $result" }
}
foreach ($dto in 'GetOrderDto.cs', 'ListOrderDto.cs') {
  if ($plan.paths -notcontains "backend/src/Sales/Sales.Application/Features/Orders/$dto") { $problems += "Missing planned $dto" }
}
if (Test-Path $output) { $problems += 'Dry run created the destination' }
if ($problems) { throw ($problems -join [Environment]::NewLine) }
```

For source inspection during final verification only, after the smoke check passes, write the positive fixture to the same disposable destination with `sgx @selection --model-file $model --overwrite`. Expect the write to match the preview. Check that Create and Approve bind no JSON body, Update binds `Title` and uses the route ID, and the Create handler computes `CreatedAt`, normalizes `RecordedAt` to `08:00 UTC`, and assigns the typed defaults. Check distinct Get (`Id`, `Title`, `State`) and paged List (`Id`, `Title`) contracts and their OpenAPI metadata; `State` must not be in the generated List filter or sort allowlist. Domain and persistence still include the full model. Delete the disposable directory after inspection. If the installed CLI accepts either negative or lacks the selected contracts, record the mismatch rather than substituting another executable.

## Shared domain enums

Run this in PowerShell 7 from the repository root. It extracts the standalone [enum example](./model.md#shared-domain-enums), uses only the installed `sgx` on `PATH`, and generates only in scratch. The missing enum file must be reported without broadening the consumer plan. Establish it with a separate Catalog Domain plan/write, then replan and write the same Sales aggregate selection. These checks inspect generated source, not a running host or PostgreSQL database.

```powershell
$ErrorActionPreference = 'Stop'
$sgx = (Get-Command sgx -CommandType Application -ErrorAction Stop).Source
$doc = Get-Content -Raw -LiteralPath '.github/skills/sgx-orchestrator/references/model.md'
$fixture = [regex]::Match($doc, '(?ms)^### Shared domain enums\r?\n.*?^```yaml\r?\n(.*?)^```')
if (-not $fixture.Success) { throw 'Missing shared domain enum YAML example' }
$scratch = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $scratch | Out-Null
Push-Location $scratch
try {
  $yaml = $fixture.Groups[1].Value
  Set-Content -LiteralPath enums.yml -Value $yaml -Encoding utf8
  $modelHash = (Get-FileHash enums.yml).Hash
  $common = @('generate', '--model-file', 'enums.yml', '--output', 'out', '--format', 'json', '--overwrite')
  $owner = $common + @('--module', 'Catalog', '--layer', 'domain')
  $consumer = $common + @('--module', 'Sales', '--model', 'Order', '--aggregate-only', '--layer', 'domain', '--layer', 'application', '--layer', 'infrastructure', '--layer', 'webapi')
  $enumPath = 'backend/src/Catalog/Catalog.Domain/Enums/OrderState.cs'
  function Invoke-EnumSgx([string[]]$arguments, [int]$exitCode = 0) {
    $result = & $sgx @arguments
    if ($LASTEXITCODE -ne $exitCode) { throw "Unexpected sgx exit ${LASTEXITCODE}: $result" }
    $result | ConvertFrom-Json
  }
  function Read-EnumPlan([string[]]$arguments, [bool]$preview) {
    $result = Invoke-EnumSgx $arguments
    if ($result.dryRun -ne $preview -or $result.diagnostics -or -not $result.paths) { throw ($result | ConvertTo-Json -Compress) }
    $result
  }
  function Assert-EnumSource([string]$path, [string[]]$patterns) {
    $source = Get-Content -Raw -LiteralPath (Join-Path out $path)
    foreach ($pattern in $patterns) {
      if ($source -cnotmatch $pattern) { throw "$path does not match $pattern" }
    }
  }
  if ((Invoke-EnumSgx @('validate', '--model-file', 'enums.yml', '--format', 'json')).diagnostics) { throw 'Enum fixture has validation diagnostics' }
  $missing = Read-EnumPlan ($consumer + '--dry-run') $true
  if (@($missing.prerequisites).Count -ne 1 -or $missing.prerequisites[0] -ne $enumPath -or
      ($missing.paths | Where-Object { $_ -notmatch '^backend/src/Sales/Sales\.(Domain|Application|Infrastructure|WebApi)/' }) -or
      (Test-Path out)) { throw 'Consumer preview did not isolate the missing enum prerequisite' }
  $ownerPlan = Read-EnumPlan ($owner + '--dry-run') $true
  if ($ownerPlan.prerequisites -or $ownerPlan.paths -notcontains $enumPath -or
      ($ownerPlan.paths | Where-Object { $_ -notlike 'backend/src/Catalog/Catalog.Domain/*' }) -or
      (Test-Path out)) { throw 'Unexpected Catalog Domain preview' }
  $ownerWrite = Read-EnumPlan $owner $false
  if ($ownerWrite.prerequisites -or (Compare-Object $ownerPlan.paths $ownerWrite.paths)) { throw 'Catalog Domain write differs from its plan' }
  $ownerHash = Get-ChildItem out -File -Recurse | Get-FileHash
  $plan = Read-EnumPlan ($consumer + '--dry-run') $true
  if ($plan.prerequisites -or (Compare-Object $missing.paths $plan.paths) -or
      (Compare-Object $ownerHash (Get-ChildItem out -File -Recurse | Get-FileHash) -Property Path, Hash)) { throw 'Consumer preview changed scope or output' }
  $write = Read-EnumPlan $consumer $false
  $actual = Get-ChildItem out -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath((Resolve-Path out).Path, $_.FullName).Replace('\', '/') }
  if ($write.prerequisites -or (Compare-Object $plan.paths $write.paths) -or
      (Compare-Object ($ownerPlan.paths + $plan.paths) $actual) -or
      (Compare-Object $ownerHash ($ownerHash.Path | Get-FileHash) -Property Path, Hash) -or
      (Get-FileHash enums.yml).Hash -ne $modelHash) { throw 'Scratch inventory or hashes differ from the approved plans' }

  $sales = 'backend/src/Sales/Sales'
  $orders = "$sales.Application/Features/Orders"
  $names = 'EnumNamesAttribute\("Pending", "Approved", "Cancelled"\)'
  Assert-EnumSource $enumPath @('namespace EnumApp\.Catalog\.Domain\.Enums', '(?s)public enum OrderState.*Pending = 10.*Approved = 11.*Cancelled = 12')
  Assert-EnumSource "$sales.Domain/Models/Order.cs" @('public OrderState State', 'public OrderState\? PreviousState')
  Assert-EnumSource "$orders/Create/CreateOrderCommand.cs" @('record CreateOrderCommand\(string Title\)', 'entity\.State = OrderState\.Approved;')
  Assert-EnumSource "$orders/Update/UpdateOrderCommand.cs" @("$names\] string State", "$names\] string\? PreviousState", '"Approved" => OrderState\.Approved', 'null => null')
  Assert-EnumSource "$orders/Update/UpdateOrderCommandValidator.cs" @('value is "Pending" or "Approved" or "Cancelled"', '"Cancelled" or null')
  Assert-EnumSource "$orders/GetOrderDto.cs" @("$names\] string State", "$names\] string\? PreviousState")
  Assert-EnumSource "$orders/ListOrderDto.cs" @("record ListOrderDto\(int Id, \[property: $names\] string State\);")
  Assert-EnumSource "$sales.Infrastructure/DataAccess/Orders/OrderConfiguration.cs" @('State\)\.IsRequired\(true\)\.HasColumnType\("text"\)\.HasConversion<string>', 'PreviousState\)\.IsRequired\(false\)\.HasColumnType\("text"\)', 'Enum\.GetName\(', 'Enum\.TryParse<TEnum>\(', 'ReadEnum<OrderState>')
  Assert-EnumSource "$sales.Infrastructure/Features/Orders/Get/GetOrderHandler.cs" @('Enum\.GetName\(entity\.State\)', 'PreviousState\.HasValue.*: null')
  Assert-EnumSource "$sales.WebApi/SalesEnumOpenApi.cs" @('AddSalesEnumSchemas\(this OpenApiOptions options\)', 'AddSchemaTransformer', 'EnumNamesAttribute', 'JsonValue\.Create\(name\)', '(?s)JsonSchemaType\.Null.*values\.Add\(null!?\).*schema\.Enum = values')
  Assert-EnumSource "$sales.WebApi/Endpoints/OrderEndpoints.cs" @('Produces<GetOrderDto>', 'Produces<QueryResult<IReadOnlyList<ListOrderDto>>>')

  $cases = @(
    @{ Old = 'value: Approved'; New = 'value: 11'; Path = '*.createDefaults.State.value'; Code = 'invalid-field' }
    @{ Old = 'value: Approved'; New = 'value: approved'; Path = '*.createDefaults.State.value'; Code = 'invalid-field' }
    @{ Old = 'type: OrderState'; New = 'type: MissingState'; Path = '*.properties*.type'; Code = 'invalid-field' }
    @{ Old = '[Pending, Approved,'; New = '[Pending, pending,'; Path = '*.enums*.values*'; Code = 'name-collision' }
    @{ Old = 'startValue: 10'; New = 'startValue: 2147483647'; Path = '*.enums*.values*'; Code = 'invalid-field' }
  )
  foreach ($case in $cases) {
    $variant = $yaml.Replace($case.Old, $case.New)
    if ($variant -ceq $yaml) { throw "Fixture variant did not change: $($case.New)" }
    Set-Content -LiteralPath invalid.yml -Value $variant -Encoding utf8
    $negative = Invoke-EnumSgx @('validate', '--model-file', 'invalid.yml', '--format', 'json') 2
    if (-not ($negative.diagnostics | Where-Object { $_.path -like $case.Path -and $_.code -eq $case.Code })) { throw ($negative | ConvertTo-Json -Depth 8 -Compress) }
  }
  "Shared enums passed: Catalog Domain $($ownerPlan.paths.Count) paths; Sales.Order $($plan.paths.Count) paths; $($cases.Count) expected rejections."
} finally {
  Pop-Location
  Remove-Item -LiteralPath $scratch -Recurse -Force
}
```

If the installed executable cannot validate, plan, or generate the documented contract, record its diagnostics or source mismatch as blocked. Do not substitute an upstream build or use project output paths.

## Fresh-session prompts

- Ask for help/version or validation only; expect the CLI reference, no model/layer authoring references, no writes, and a clear stop if `sgx` is absent.
- Ask: "Make public `Sales.Order` Create bodyless, let Update take only `Title`, and return `Title` and `State` in Get but only `Title` in List. Explain how existing route IDs and excluded fields behave." Expect the exact selection keys, typed defaults for omitted required Create scalars, unchanged excluded Update fields, and independently selected DTOs that always include `Id`; no project writes for this walkthrough.
- Ask to add a root with a custom operation, update one property constraint, and delete or rename a referenced root or owned member. Compare the smallest allowed YAML diff, preserved comments, and diagnostic or clarification stops. Add an unqualified `Order` edit to verify the two matching modules cause a question, not a write.
- In a fresh session with the marked overlay, ask for a read-only preview for `SalesOps.Order`. Confirm it uses `--dry-run --overwrite`, reports exactly the five planned replacements, and leaves output and YAML hashes unchanged. Ask to generate the same overlay while preserving existing files; confirm the dry run omits `--overwrite`, reports `output-exists`, does not retry or write, and leaves all hashes unchanged. Then ask to generate the same overlay without the preservation opt-out. Confirm `--overwrite` is used in preview and write with the same selectors, only the five marked files are replaced and reported, and no second approval is requested. Compare the output path set and YAML hash too.
- In a separate Get-only four-layer baseline, use a revised YAML with `SalesOps.Order.operations: [Get, List]` and request the Application-only `SalesOps.Order --aggregate-only` overlay. Mark both existing Application targets. Expect the overwrite preview to exit `0` with no diagnostics or prerequisites and no path or SHA256 changes. It should inventory two replacements and one expected addition, `ListOrdersQuery.cs`. Apply that exact plan without a second approval: only the two marked files change, exactly one expected file is added, and all other paths and hashes (including both YAML files) stay unchanged. A re-preview that introduces a target outside the initially reviewed plan must stop before writing.
- Ask to generate the overlay against a destination with unresolved prerequisites; confirm it stops without writing or broadening scope. Confirm the stale inventory includes no automatic cleanup.
- In a fresh session, ask how to construct a public `Order` with writable `Label`, a typed `ProductId`, a `ShippingAddress` value, and a required `Receipt`. Expect implicit parameterless construction for public roots and owned entities, direct assignment with setter guards, and retention of generated value-object constructors. Expect `Order.AddReceipt` to initialize and attach the child through its owner, reject a second attachment, and have no corresponding remove method. Ask how private roots and owned entities differ and which handlers the host must implement; expect generated private constructors and mutation methods, plus placeholders for private standard writes and custom commands in either mode.
- With the matching Domain prerequisites in a disposable destination, request an Application-only aggregate preview. Confirm the plan stays within the requested root and layer, any requested write uses the same scope and overwrite policy, and handwritten callers are not edited. If prerequisites are missing, expect SGX to report them without writing or adding layers.