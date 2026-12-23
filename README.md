# ButterMorph

[![Build](https://github.com/mape1402/buttermorph/actions/workflows/library-verification.yml/badge.svg)](https://github.com/mape1402/buttermorph/actions/workflows/library-verification.yml)
[![NuGet](https://img.shields.io/nuget/v/ButterMorph.svg?label=NuGet)](https://www.nuget.org/packages/ButterMorph)
[![Downloads](https://img.shields.io/nuget/dt/ButterMorph.svg?label=Downloads)](https://www.nuget.org/packages/ButterMorph)
[![Coverage](https://img.shields.io/badge/Coverage-checked_in_CI-blue)](https://github.com/mape1402/buttermorph/actions/workflows/library-verification.yml)
[![License](https://img.shields.io/github/license/mape1402/buttermorph.svg)](LICENSE)

![ButterMorph data transformation flow](assets/buttermorph-hero-v2.png)

ButterMorph is a modular .NET toolkit for designing, storing, validating, and executing shape-neutral data transformations.

It provides the core transformation and validation models, schema definition services, JSON adapters, textual DSLs, and reusable Razor designers that can be embedded into any host application. The host owns persistence and business rules; ButterMorph owns the modeling, schema/mapping/validation designers, rehydration, DSL import/export, and runtime execution.

## Big Picture

ButterMorph is built around a clear host integration boundary.

A host application, such as an internal platform, admin portal, or business system, is responsible for:

- storing custom types, custom fields, schemas, mappings, and source samples;
- deciding which custom types and custom fields are available in each schema designer session;
- deciding which schemas are available as mapping sources and targets;
- deciding which schemas and sources are available to validation sessions;
- launching ButterMorph designers;
- saving returned definitions or mappings;
- providing authentication, authorization, navigation, and business workflows.

ButterMorph is responsible for:

- creating clean custom type definitions;
- creating versioned custom field definitions;
- creating payload schemas with `key`, `name`, `description`, `version`, metadata, properties, `$defs`, and `$metadataDefs`;
- rehydrating designers from saved ButterMorph definitions;
- building transformation documents;
- building validation documents;
- importing/exporting DSL;
- analyzing mappings before execution;
- executing mappings over typed structure graphs;
- validating payloads against schemas and explicit validation documents;
- exposing reusable Razor UI for mapping and schema tooling.

The intended flow is:

```text
Host -> opens ButterMorph designer -> user edits -> ButterMorph returns definition/document -> Host saves it
```

ButterMorph does not persist host data. That is intentional: the same NuGet packages can be embedded into different products with different database models and rules.

## Packages

| Package | Purpose |
| --- | --- |
| `ButterMorph.Contracts` | Shared attributes and contracts used by generated code, host services, and shared business type assemblies. |
| `ButterMorph` | Core runtime, typed model, expressions, native functions, mapping and validation documents, semantics, DSL, modeling builders, and dependency injection. |
| `ButterMorph.Json` | JSON graph reader/writer adapters for runtime input/output. |
| `ButterMorph.Json.Schema` | JSON Schema import/export compatibility for ButterMorph schemas. |
| `ButterMorph.SchemaDesign` | Headless schema design services, custom type definitions, custom field definitions, payload schema definitions, and hydrators. |
| `ButterMorph.Design` | Headless mapping design sessions, schema exploration, capability exploration, diagnostics, and DSL integration. |
| `ButterMorph.Language` | Language adapter contracts, host-owned type mapping documents, type bundle metadata, and neutral code generation models. |
| `ButterMorph.Language.CSharp` | Official C# language adapter for schema code generation and C# primitive/custom type mappings. |
| `ButterMorph.Web.Razor` | Reusable Razor Pages UI for mapping, custom types, custom fields, and schema designers. |

## Install / Reference

Reference only the packages your host needs.

Runtime-only mapping execution:

```xml
<PackageReference Include="ButterMorph" Version="2.1.6" />
<PackageReference Include="ButterMorph.Json" Version="2.1.6" />
```

JSON Schema import/export:

```xml
<PackageReference Include="ButterMorph.Json.Schema" Version="2.1.6" />
```

Language adapters and code generation:

```xml
<PackageReference Include="ButterMorph.Language" Version="2.1.6" />
<PackageReference Include="ButterMorph.Language.CSharp" Version="2.1.6" />
```

Full reusable Razor designer experience:

```xml
<PackageReference Include="ButterMorph.Web.Razor" Version="2.1.6" />
```

`ButterMorph.Web.Razor` depends on the design packages it needs.

## Getting Started: Razor Host

Register ButterMorph services in your host application:

```csharp
using ButterMorph.DependencyInjection;
using ButterMorph.Language.CSharp;
using ButterMorph.Web.Razor;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services
    .AddButterMorph()
    .AddRazorDesigner()
    .AddCSharpLanguageAdapter();

var app = builder.Build();

app.MapRazorPages();
app.MapButterMorphDesigner("/buttermorph");

app.Run();
```

Then implement the host interfaces you need:

- `IButterMorphSchemaTypeDesignerHost` for custom data types.
- `IButterMorphFieldMetadataDesignerHost` for custom metadata fields.
- `IButterMorphPayloadSchemaDesignerHost` for schemas.
- `IButterMorphDesignerHost` for mappings.
- `IButterMorphValidationDesignerHost` for validations.

The host interfaces are the persistence boundary. ButterMorph calls `Load(...)` when a designer opens and `Save(...)` when the user saves.

`AddRazorDesigner()` registers the reusable Razor UI plus the design-time schema, mapping, validation, and JSON Schema services it needs. `AddCSharpLanguageAdapter()` is optional and enables C# code generation in the schema viewer.

### Designer Theme

Hosts can configure both light and dark palettes once during service registration. The same palettes are applied to mapping, custom type, custom field, and payload schema designers.

```csharp
builder.Services.AddButterMorphRazorDesigner(options =>
{
    options.Theme.DefaultMode = ButterMorphDesignerThemeMode.Light;

    options.Theme.Light.PrimaryColor = "#2563eb";
    options.Theme.Light.PrimaryHoverColor = "#1d4ed8";
    options.Theme.Light.PrimaryDarkColor = "#1e40af";
    options.Theme.Light.BackgroundColor = "#f8fafc";
    options.Theme.Light.SurfaceColor = "#ffffff";
    options.Theme.Light.SurfaceSoftColor = "#f1f5f9";
    options.Theme.Light.TextColor = "#0f172a";
    options.Theme.Light.MutedTextColor = "#64748b";
    options.Theme.Light.BorderColor = "#e2e8f0";
    options.Theme.Light.StrongBorderColor = "#cbd5e1";
    options.Theme.Light.DangerColor = "#dc2626";
    options.Theme.Light.SidebarBackgroundColor = "#0f172a";
    options.Theme.Light.SidebarBrandBackgroundColor = "#020617";
    options.Theme.Light.SidebarBorderColor = "#1e293b";
    options.Theme.Light.SidebarTextColor = "#cbd5e1";
    options.Theme.Light.SidebarMutedTextColor = "#94a3b8";
    options.Theme.Light.SidebarActiveTextColor = "#bfdbfe";

    options.Theme.Dark.PrimaryColor = "#38bdf8";
    options.Theme.Dark.PrimaryHoverColor = "#0ea5e9";
    options.Theme.Dark.PrimaryDarkColor = "#7dd3fc";
    options.Theme.Dark.BackgroundColor = "#020617";
    options.Theme.Dark.SurfaceColor = "#0f172a";
    options.Theme.Dark.SurfaceSoftColor = "#1e293b";
    options.Theme.Dark.TextColor = "#f8fafc";
    options.Theme.Dark.MutedTextColor = "#cbd5e1";
    options.Theme.Dark.BorderColor = "#334155";
    options.Theme.Dark.StrongBorderColor = "#475569";
    options.Theme.Dark.DangerColor = "#f87171";
    options.Theme.Dark.SidebarBackgroundColor = "#020617";
    options.Theme.Dark.SidebarBrandBackgroundColor = "#020617";
    options.Theme.Dark.SidebarBorderColor = "#1e293b";
    options.Theme.Dark.SidebarTextColor = "#e2e8f0";
    options.Theme.Dark.SidebarMutedTextColor = "#94a3b8";
    options.Theme.Dark.SidebarActiveTextColor = "#bae6fd";
});
```

If the host changes theme mode while a ButterMorph iframe or popup is open, notify ButterMorph with only the mode name:

```javascript
window.ButterMorphHost.setThemeMode("dark");
window.ButterMorphHost.setThemeMode("light");
```

The helper posts a `ButterMorphThemeChanged` message to the active iframe/popup, and the designer applies the already-configured palette without reloading or requiring the host to resend colors.

## Designer Routes

After calling `app.MapButterMorphDesigner("/buttermorph")`, the reusable UI is mounted under the configured prefix.

| Route | Purpose |
| --- | --- |
| `/buttermorph/designer` | Mapping designer. |
| `/buttermorph/validations/designer` | Validation designer. |
| `/buttermorph/schema-types/designer` | Custom data type designer. |
| `/buttermorph/metadata-fields/designer` | Custom metadata field designer. |
| `/buttermorph/payload-schema/designer` | Payload schema designer. |
| `/buttermorph/payload-schema/viewer` | Schema viewer with friendly schema navigation, raw JSON, and optional generated code. |
| `/buttermorph/mappings/viewer` | Mapping viewer with friendly summary and raw ButterMorph DSL. |
| `/buttermorph/validations/viewer` | Validation viewer with friendly summary and raw ButterMorph DSL. |
| `/buttermorph/language-type-bundles/designer` | Language type bundle discovery surface for host-owned shared type metadata. |
| `/buttermorph/language-type-mappings/designer` | Language type mapping document designer. |

Each designer receives a technical `context` query parameter from the host. The `context` value is only a correlation key for the host session. It is not part of the ButterMorph schema or mapping payload.

Example:

```text
/buttermorph/payload-schema/designer?context=schema-123&mode=edit&popup=true
```

## Interactive Designer Session Lifecycle

The mapping, validation, and generic schema designers keep an isolated in-memory workspace for each browser editor. `context` remains the stable, host-owned document identity; ButterMorph adds an opaque `session` value to the initial designer URL so two tabs editing the same context never share mutable state. The payload schema designer has a separate lifecycle and is intentionally not covered by this policy.

On every open or reopen, ButterMorph calls the host `Load(...)` integration again. Hosts should return the current schemas, persisted document, and optional revisions:

- `SchemaRevision` identifies the input/output schemas supplied by the host.
- `DesignRevision` identifies the saved mapping or validation document. The generic schema designer uses `SchemaRevision` for its document revision.
- `SessionId` is provided for diagnostics and correlation only; it is never a host persistence key.
- Mapping hosts set `HasSchemaSnapshot = true` when their source and target schemas are a complete catalog. This replaces both sides of the catalog: an intentionally empty source list removes stale sources, and a `null` target removes the prior output schema. Persisted or unsaved mappings are retained and reported as diagnostics when they reference fields that no longer exist.

For a clean workspace, a changed host revision reloads the host document and schemas. For synchronized unsaved changes, ButterMorph preserves the local document, replaces only the current schema catalog, and presents diagnostics for now-incompatible mapping or validation references. Generic schema edits are likewise preserved rather than overwritten. A host save receives `ExpectedSchemaRevision` and `ExpectedDesignRevision`; reject a stale write with `IsConflict = true` and diagnostics. ButterMorph retains the local work on a conflict.

The host can explicitly invalidate already-open workspaces without minting a new context key:

```csharp
using ButterMorph.Web.Razor;

public sealed class CustomerSchemaChangedHandler
{
    private readonly IButterMorphDesignerSessionManager sessions;

    public CustomerSchemaChangedHandler(IButterMorphDesignerSessionManager sessions)
    {
        this.sessions = sessions;
    }

    public void Handle(string contextKey)
    {
        sessions.InvalidateContext(contextKey, ButterMorphDesignerSessionKind.Mapping);
        sessions.InvalidateContext(contextKey, ButterMorphDesignerSessionKind.Validation);
    }
}
```

`Close(...)` immediately releases a workspace and its associated designer state. The hosted editor registers its close endpoint with the supplied `buttermorph-host.js` helper: closing an iframe through `closeFrame()` or a popup opened through `openPopup()` sends that explicit close request. It deliberately does not use `beforeunload`, so form posts, internal navigation, and reloads do not discard work. If a browser disappears without notifying ButterMorph, the heartbeat lease expires first, then the normal inactive retention policy can remove the session. Configure the policy during registration:

```csharp
builder.Services.AddButterMorphRazorDesigner(options =>
{
    options.Sessions.InactiveTimeout = TimeSpan.FromMinutes(20);
    options.Sessions.ActiveTimeout = TimeSpan.FromHours(8);
    options.Sessions.HeartbeatTimeout = TimeSpan.FromMinutes(3);
    options.Sessions.SweepInterval = TimeSpan.FromMinutes(2);
    options.Sessions.MaximumSessions = 256;
    options.Sessions.MaximumSessionsPerContext = 16;
});
```

When every candidate is still active, ButterMorph rejects another open with HTTP `429 Too Many Requests` and a clear message instead of evicting an active editor or returning an unhandled server error.

The default coordinator is intentionally process-local. In a multi-replica deployment, use sticky affinity for active designer requests. ButterMorph does not silently distribute mutable in-memory workspaces or require a particular database; hosts that need cross-replica workspace coordination must provide it at their application boundary and continue to enforce the optimistic host revisions above.

## Host Save Flow

A typical save flow looks like this:

1. The host opens a ButterMorph designer in an iframe/modal or popup.
2. ButterMorph loads initial state from the host using the matching host interface.
3. The user edits the definition or mapping.
4. ButterMorph validates the input.
5. On success, ButterMorph calls the host `Save(...)` method with a clean payload.
6. The host persists the payload in its own store.
7. ButterMorph notifies the opener and closes the designer surface.

Operational values such as `Succeeded`, diagnostics, browser popup context, and host IDs are not part of the clean payloads.

## Document Import, Export, and Viewers

Capture views include local import actions for drafts:

- payload schemas import JSON schema documents;
- mappings import ButterMorph DSL files with the `.bmh` extension;
- validations import ButterMorph validation DSL files with the `.bmh` extension.

Importing replaces only the open designer draft. ButterMorph still calls the host only when the user saves.

The schema, mapping, and validation viewers provide a user-friendly view and a raw document view. Raw schema JSON and `.bmh` DSL can be copied or exported. Schema viewers can also show generated code when the host provides one type mapping document per language.

## Language Type Mapping and Code Generation

Language adapters are regular NuGet packages. `ButterMorph.Language` defines the adapter contracts and document models; `ButterMorph.Language.CSharp` provides the official C# adapter.

Shared business type assemblies expose bundle metadata through attributes from `ButterMorph.Contracts`. ButterMorph scans uploaded DLLs with metadata-only inspection; it does not load the assembly into the host process and does not instantiate provider classes.

```csharp
using ButterMorph.Contracts;

[assembly: ButterMorphLanguageTypeBundle(
    "sample-shared-types",
    "csharp",
    Version = "1.0.0",
    Description = "Sample C# shared business types.")]

namespace Company.SharedTypes;

[ButterMorphLanguageType("RFC", Name = "RFC", Version = "1.0.0", Description = "Mexican RFC business identifier.")]
public readonly record struct Rfc(string Value);
```

`ButterMorphLanguageTypeBundleAttribute` is required for bundle discovery. Runtime bundle provider classes are not supported for uploaded DLLs. `ButterMorphLanguageTypeAttribute.Version` defaults to `1.0.0` when omitted.

Use `[ButterMorphIgnore]` on properties or fields that should be excluded when a model is inspected for ButterMorph schema discovery:

```csharp
public sealed class CustomerContract
{
    public string Name { get; init; } = string.Empty;

    [ButterMorphIgnore]
    public string InternalTraceId { get; init; } = string.Empty;
}
```

Hosts own language type mapping documents. A type mapping document selects one language, references the language type bundles used by the mapping, and maps ButterMorph data types to language-native types:

```json
{
  "key": "csharp-type-mappings",
  "name": "C# Type Mappings",
  "description": "Maps ButterMorph types to C# types.",
  "language": "csharp",
  "bundles": [
    { "key": "sample-shared-types" }
  ],
  "mappings": [
    {
      "buttermorph": {
        "key": "RFC",
        "version": "1.0.0",
        "reference": "#/$defs/RFC@1.0.0"
      },
      "targetLanguage": {
        "key": "ButterMorph.SampleSharedTypes.Rfc",
        "version": "1.0.0"
      }
    }
  ]
}
```

The host decides which bundle documents and which type mapping document are available to a designer or viewer. The schema viewer intentionally receives at most one type mapping document per language so the code tab can show a simple language selector such as C#, TypeScript, or Java.

## Schema Design Model

ButterMorph schema design has three reusable concepts.

### Custom Data Types

Custom data types define reusable type constraints and structures. For example, a `CustomerCode` type can define string length and pattern constraints. An `Address` type can define an object structure.

An `object` type may intentionally have no declared properties. ButterMorph treats it as an open, generic object suitable for polymorphic or extension data. The same rule applies to object custom fields and object array items; when properties are declared, their validations still apply.

The designer returns a clean `SchemaTypeDefinition`:

```json
{
  "key": "customer-code",
  "name": "Customer Code",
  "description": "Canonical customer code.",
  "version": "1.0.0",
  "baseType": "string",
  "comment": "Initial version.",
  "schema": {
    "type": "string",
    "minLength": 5,
    "maxLength": 20
  }
}
```

The host stores this definition and later decides where it is available.

### Custom Fields

Custom fields define metadata fields that can be captured at schema level or field level. They are versioned so saved schemas can keep a stable reference to the custom field definition that was used.

The designer returns a clean `CustomFieldDefinition`:

```json
{
  "key": "security-classification",
  "name": "Security Classification",
  "description": "Data classification for governance.",
  "version": "1.0.0",
  "versionComment": "Initial version.",
  "dataType": "string",
  "appliesTo": ["Schema", "Field"],
  "isRequired": true,
  "isActive": true,
  "validation": {
    "allowedValues": ["Public", "Private", "Confidential"]
  }
}
```

The host injects selected custom fields into the schema designer.

### Payload Schemas

Payload schemas are the schemas used by business payloads and mapping sessions. They contain identity, versioning, metadata values, properties, custom type definitions, and metadata field definitions.

The schema designer returns a clean `PayloadSchemaDefinition`:

```json
{
  "key": "customer-profile",
  "name": "Customer Profile",
  "description": "Customer profile payload.",
  "version": "1.0.0",
  "versionComment": "Initial version.",
  "metadata": {
    "security-classification": {
      "type": "string",
      "value": "Private",
      "definition": "security-classification@1.0.0"
    }
  },
  "type": "object",
  "properties": {
    "Name": {
      "type": "string",
      "required": true
    }
  },
  "$defs": {},
  "$metadataDefs": {
    "security-classification@1.0.0": {
      "key": "security-classification",
      "name": "Security Classification",
      "version": "1.0.0",
      "dataType": "string",
      "allowedValues": ["Public", "Private", "Confidential"]
    }
  }
}
```

The schema is not stored as a wrapper. The host may keep its own database ID, but the visible ButterMorph payload stays clean.

## Injecting Catalogs Into the Schema Designer

The host controls what is available in each schema session.

When implementing `IButterMorphPayloadSchemaDesignerHost.Load(...)`, return the selected catalog items:

```csharp
public Task<ButterMorphPayloadSchemaDesignerLoadResult> Load(ButterMorphPayloadSchemaDesignerLoadRequest request)
{
    return Task.FromResult(new ButterMorphPayloadSchemaDesignerLoadResult
    {
        Definition = savedSchemaDefinition,
        SchemaTypes = selectedCustomTypes,
        MetadataFields = selectedCustomFields,
        ShowManualActions = false
    });
}
```

This allows the host to enforce business rules. For example, a sales schema can receive a `customer-code` custom type while a support schema does not.

## Mapping Design

The mapping designer builds an `ITransformationDocument` and exports a DSL representation that can be stored by the host.

The host provides:

- source schemas keyed by source alias;
- a target schema;
- an optional initial transformation document;
- or an optional initial DSL string.

Example host load:

```csharp
public Task<ButterMorphDesignerLoadResult> Load(ButterMorphDesignerLoadRequest request)
{
    return Task.FromResult(new ButterMorphDesignerLoadResult
    {
        SourceSchemas = new Dictionary<string, IStructureSchema>
        {
            ["invoice"] = invoiceSchema,
            ["vendor"] = vendorSchema
        },
        TargetSchema = accountingSchema,
        InitialDslContent = savedDsl,
        ShowSchemaActions = false
    });
}
```

Example save:

```csharp
public Task<ButterMorphDesignerSaveResult> Save(ButterMorphDesignerSaveRequest request)
{
    SaveDsl(request.ContextKey, request.DslContent);

    return Task.FromResult(new ButterMorphDesignerSaveResult
    {
        Succeeded = true,
        Message = "Mapping saved."
    });
}
```

The host should store the DSL for portability. ButterMorph can parse it back into a transformation document when the designer is reopened.

Source aliases are DSL identifiers. Use letters, digits, and underscores only, starting with a letter or underscore. For example, use `customer_source` instead of `customer-source`; hyphens are rejected because they make field references ambiguous in expressions.

The visual mapping designer supports basic field mappings and conditional mappings. Conditional mappings are stored as regular DSL expressions such as `when(condition, thenExpression, elseExpression)`, including nested `when(...)` expressions and conditional fields inside array projections. Existing mapping documents continue to load through the same DSL model.

## Validation Design

Validation is explicit. Transforming data does not automatically run validation; hosts decide when to validate a payload against a schema, a validation document, or both.

The validation designer builds an `IValidationDocument`. Validation documents are separate from mapping documents and can express rules across one or more sources, including simple field assertions, logical groups, conditional `when(...)` assertions, and `foreach` validations over arrays.

Example validation DSL:

```text
validate {
  assert gt($source.quantity, 10): "Quantity must be greater than 10"

  assert and(
    eq($source.a, 1),
    eq($source.b, 2)
  ): "A and B must match"

  assert when(
    eq($source.x, 100),
    eq($source.y, 2),
    eq($source.y, 3)
  ): "Y must match X"

  foreach $source.lines as item {
    assert gt($item.quantity, 0): "Line quantity must be greater than zero"
  }
}
```

Schema validation checks real payloads against schema structure and restrictions, including required fields, scalar types, string length, numeric ranges, arrays, enum/allowed values, and temporal constraints for `Date`, `DateTime`, `Time`, and `TimeSpan`.

## DSL Example

```text
metadata {
  owner: "finance"
}

target {
  Invoice {
    Number: $invoice.Header.InvoiceNumber
    Date: formatDate($invoice.Header.IssuedOn, "yyyy-MM-dd")
    VendorName: $vendor.Name
    Lines: project $invoice.Lines as line => {
      Code: line.Sku,
      Quantity: line.Quantity,
      Amount: line.Amount
    }
  }
}
```

## Programmatic Modeling

You can build transformation documents without using the UI:

```csharp
using ButterMorph.Modeling;

var expressions = ButterMorphModel.Expressions;

var document = ButterMorphModel.CreateDocument()
    .Map(expressions.Path("$source.Customer.Name"), "Customer.Name")
    .Map(expressions.Function("ToUpper", [expressions.Path("$source.Customer.Email")]), "Customer.Email")
    .Build();
```

Programmatic modeling is useful for tests, generators, importers, or a future custom DSL parser.

## Executing a Mapping

Use `ButterMorph.Json` to convert JSON into ButterMorph structure graphs, execute the engine, and write JSON output.

```csharp
using ButterMorph.Abstractions;
using ButterMorph.Core;
using ButterMorph.Json;

var reader = new JsonReader();
var writer = new JsonWriter();

var sourceGraph = reader.Read(new StructureInput
{
    Format = "json",
    Content = """
    {
      "Customer": {
        "Name": "Ada Lovelace"
      }
    }
    """
});

var result = engine.Transform(new TransformationRequest
{
    Definition = transformationDocument,
    Sources = new Dictionary<string, IStructureGraph>
    {
        ["source"] = sourceGraph
    }
});

if (!result.Succeeded)
{
    foreach (var diagnostic in result.Diagnostics)
    {
        Console.WriteLine($"{diagnostic.Code}: {diagnostic.Message}");
    }

    return;
}

var output = writer.Write(result.ResultGraph);
Console.WriteLine(output.Content);
```

## JSON Schema Compatibility

`ButterMorph.Json.Schema` converts between JSON Schema text and `IStructureSchema` for mapping/runtime workflows.

Use it when a host already stores schemas as JSON Schema but wants ButterMorph to read, display, map, or export them.

```csharp
builder.Services.AddButterMorphJsonSchema();
```

The schema designer itself returns ButterMorph schema definitions. JSON Schema compatibility is an adapter layer, not the owner of host persistence.

## Reusable Host Modal

`ButterMorph.Web.Razor` includes a browser helper for opening designers in a reusable iframe/modal host flow. This is the recommended approach for applications that want a modal designer without exposing a separate browser popup UX.

The host opens the designer URL, listens for the save message, refreshes its own state, and stores the returned definition through its backend.

## Samples

| Sample | Description |
| --- | --- |
| `samples/ButterMorph.Playground` | Small host-flow playground. |
| `samples/ButterMorph.StudioPlayground` | Full host simulation with custom types, custom fields, schemas, mappings, catalog injection, local browser persistence, and execution. |

Run the Studio Playground:

```bash
dotnet run --project samples/ButterMorph.StudioPlayground/ButterMorph.StudioPlayground.csproj --urls http://127.0.0.1:5080
```

Open:

```text
http://127.0.0.1:5080/
```

## Build and Test

```bash
dotnet restore ButterMorph.sln
dotnet build ButterMorph.sln
dotnet test ButterMorph.sln --no-build
```

Create all packages locally:

```bash
dotnet pack ButterMorph.sln --configuration Release --output ./nupkgs
```

The read-only GitHub Actions workflows use `.github/workflows/library-verification.yml` and `release-verification.yml`. Pull requests and main build all shipping frameworks, run existing tests/analyzers and require measured coverage plus complete dependency-audit evidence; they cannot publish. The authorized private controller handles immutable private builds and accepted stable release promotion. Public publishing requires complete-delivery human UAT acceptance, exact final package/dependency qualification and the existing release branch/marker contract.

## Design Principles

- Keep ButterMorph modular and NuGet-friendly.
- Keep hosts responsible for persistence and business rules.
- Keep playgrounds as examples, not hidden core implementations.
- Keep clean definitions separate from operational validation results.
- Store host IDs outside ButterMorph payloads.
- Prefer DSL for mapping portability.
- Preserve schema history through versioned custom types and custom fields.
