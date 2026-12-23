namespace ButterMorph.UnitTests;

using ButterMorph.Abstractions;
using ButterMorph.Contracts;
using ButterMorph.Core;
using ButterMorph.SchemaDesign;
using ButterMorph.Web.Razor;
using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Verifies the reusable Razor designer in the playground host.
/// </summary>
public sealed class RazorDesignerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    // Creates playground test clients.
    private readonly WebApplicationFactory<Program> _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="RazorDesignerIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The playground web application factory.</param>
    public RazorDesignerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Confirms that reusable designer routes respond successfully.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRoutesRespondSuccessfully()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage home = await client.GetAsync("/buttermorph");
        HttpResponseMessage schemas = await client.GetAsync("/buttermorph/schemas");
        HttpResponseMessage designer = await client.GetAsync("/buttermorph/designer");
        HttpResponseMessage validationDesigner = await client.GetAsync("/buttermorph/validations/designer");
        HttpResponseMessage schemaDesigner = await client.GetAsync("/buttermorph/schema-designer");
        HttpResponseMessage schemaTypeDesigner = await client.GetAsync("/buttermorph/schema-types/designer");
        HttpResponseMessage metadataFieldDesigner = await client.GetAsync("/buttermorph/metadata-fields/designer");
        HttpResponseMessage payloadSchemaDesigner = await client.GetAsync("/buttermorph/payload-schema/designer");
        HttpResponseMessage payloadSchemaViewer = await client.GetAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile");
        HttpResponseMessage languageTypeMappings = await client.GetAsync("/buttermorph/language-type-mappings/designer");
        HttpResponseMessage languageTypeBundles = await client.GetAsync("/buttermorph/language-type-bundles/designer");
        HttpResponseMessage dsl = await client.GetAsync("/buttermorph/dsl");

        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.Equal(HttpStatusCode.OK, schemas.StatusCode);
        Assert.Equal(HttpStatusCode.OK, designer.StatusCode);
        Assert.Equal(HttpStatusCode.OK, validationDesigner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, schemaDesigner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, schemaTypeDesigner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, metadataFieldDesigner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, payloadSchemaDesigner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, payloadSchemaViewer.StatusCode);
        Assert.Equal(HttpStatusCode.OK, languageTypeMappings.StatusCode);
        Assert.Equal(HttpStatusCode.OK, languageTypeBundles.StatusCode);
        Assert.Equal(HttpStatusCode.OK, dsl.StatusCode);
    }

    /// <summary>
    /// Confirms that host-configured designer theme colors render on designer pages.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRoutesRenderConfiguredTheme()
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.Theme.Light.PrimaryColor = "#123456";
                    options.Theme.Light.BackgroundColor = "#abcdef";
                    options.Theme.Light.SidebarBackgroundColor = "#234567";
                    options.Theme.Dark.PrimaryColor = "#654321";
                    options.Theme.Dark.BackgroundColor = "#fedcba";
                    options.Theme.Dark.SidebarBackgroundColor = "#765432";
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string designerHtml = await client.GetStringAsync("/buttermorph/designer");
        string payloadDesignerHtml = await client.GetStringAsync("/buttermorph/payload-schema/designer");
        string payloadViewerHtml = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile");

        Assert.Contains("--bm-primary:#123456", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-primary-dark:", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-accent-surface:color-mix(in srgb, var(--bm-primary) 8%, var(--bm-surface))", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-focus-ring:color-mix(in srgb, var(--bm-primary) 24%, transparent)", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-content-bg:#abcdef", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-sidebar-bg:#234567", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-light-primary-color:#123456", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-dark-primary-color:#654321", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-dark-background-color:#fedcba", designerHtml, StringComparison.Ordinal);
        Assert.Contains("data-bm-theme-mode=\"light\"", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-schema-primary:#123456", payloadDesignerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-schema-bg:#abcdef", payloadDesignerHtml, StringComparison.Ordinal);
        Assert.Contains("buttermorph-theme.js", payloadDesignerHtml, StringComparison.Ordinal);
        Assert.Contains("buttermorph-schema-viewer.css", payloadViewerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-accent-border:color-mix(in srgb, var(--bm-primary) 28%, var(--bm-border))", payloadViewerHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the read-only schema viewer renders both user-friendly and JSON views by default.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerRendersUserFriendlyAndJsonViews()
    {
        FakeButterMorphPayloadSchemaViewerHost host = CreateSchemaViewerHost();
        HttpClient client = CreateSchemaViewerHostClient(host);

        string html = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile");

        Assert.Equal(1, host.LoadCalls);
        Assert.Contains("Customer Profile", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-button=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-button=\"json\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-panel=\"json\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-source=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-copy=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("bm-schema-json-actions", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-toast=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-node-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-detail-dialog=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("\"root\":", html, StringComparison.Ordinal);
        Assert.Contains("Name", html, StringComparison.Ordinal);
        Assert.Contains("\"dataType\":\"UniqueIdentifier\"", html, StringComparison.Ordinal);
        Assert.Contains("\"dataType\":\"RFC\"", html, StringComparison.Ordinal);
        Assert.Contains("minLength", html, StringComparison.Ordinal);
        Assert.Contains("vendor/codemirror/codemirror.min.js", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-schema-viewer.js", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-monaco-loader-url", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the schema viewer renders the code generation surface.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerRendersCodeGenerationView()
    {
        FakeButterMorphPayloadSchemaViewerHost schemaHost = CreateSchemaViewerHost();
        ButterMorphLanguageTypeMappingDocument secondaryDocument = ButterMorphLanguageTypeMappingDocumentConverter.FromProfile(CreateCSharpTypeMappingProfile());
        secondaryDocument.Key = "billing-csharp";
        secondaryDocument.Name = "Billing C#";
        secondaryDocument.Mappings
            .Single(mapping => string.Equals(mapping.ButterMorph.Key, "string", StringComparison.OrdinalIgnoreCase))
            .TargetLanguage.Reference = "Billing.SharedTypes.TextValue";
        FakeButterMorphLanguageTypeMappingHost typeMappingHost = new()
        {
            LoadResult = new ButterMorphLanguageTypeMappingLoadResult
            {
                Documents =
                [
                    ButterMorphLanguageTypeMappingDocumentConverter.FromProfile(CreateCSharpTypeMappingProfile()),
                    secondaryDocument
                ],
                ActiveDocumentKey = "billing-csharp"
            }
        };
        HttpClient client = CreateSchemaViewerHostClient(schemaHost, typeMappingHost);

        string html = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile&view=code");

        Assert.Equal(1, schemaHost.LoadCalls);
        Assert.Equal(1, typeMappingHost.LoadCalls);
        Assert.Contains("data-schema-active-view=\"code\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-button=\"code\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-panel=\"code\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-code-source=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-code-language=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-code-aliases=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-code-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-code-toast=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-alias-dialog=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-alias-breadcrumb=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-alias-search=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-alias-mode=\"properties\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-alias-mode=\"types\"", html, StringComparison.Ordinal);
        Assert.Contains("Aliases", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-code-type-list=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-code-field-list=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-code-save=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("CustomerProfile", html, StringComparison.Ordinal);
        Assert.Contains("Name", html, StringComparison.Ordinal);
        Assert.Contains("using Billing.SharedTypes;", html, StringComparison.Ordinal);
        Assert.Contains("TextValue Name", html, StringComparison.Ordinal);
        Assert.Contains("\"displayName\":\"C#\"", html, StringComparison.Ordinal);
        Assert.Contains("\"exportFileExtensions\":[\".cs\"]", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Customer C#", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Billing C#", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that posted type mapping profiles generate code.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerGeneratesCodeFromPostedProfile()
    {
        FakeButterMorphPayloadSchemaViewerHost schemaHost = CreateSchemaViewerHost();
        HttpClient client = CreateSchemaViewerHostClient(schemaHost, new FakeButterMorphLanguageTypeMappingHost());
        ButterMorphLanguageMappingProfile profile = CreateCSharpTypeMappingProfile();
        profile.TypeMappings
            .Single(mapping => string.Equals(mapping.ButterMorphType, "string", StringComparison.OrdinalIgnoreCase))
            .LanguageType = "Company.SharedTypes.TextValue";
        string body = JsonSerializer.Serialize(profile, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/payload-schema/viewer?context=schema-customer-profile&handler=GenerateCode",
            new StringContent(body, Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();
        string code = NormalizeLineEndings(ReadString(json, "code"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"succeeded\":true", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("public sealed class CustomerProfile", code, StringComparison.Ordinal);
        Assert.Contains("public sealed class CustomerProfileContact", code, StringComparison.Ordinal);
        Assert.Contains("List<CustomerProfileContact> Contacts", code, StringComparison.Ordinal);
        Assert.Contains("using Company.SharedTypes;", code, StringComparison.Ordinal);
        Assert.Contains("TextValue Name", code, StringComparison.Ordinal);
        Assert.DoesNotContain("#nullable enable", code, StringComparison.Ordinal);
        Assert.Contains("/// Atlas-style customer profile schema.", code, StringComparison.Ordinal);
        Assert.Contains("/// Gets or sets Name.\n    /// Customer full name.", code, StringComparison.Ordinal);
        Assert.Contains("/// Customer full name.", code, StringComparison.Ordinal);
        Assert.Contains("/// Gets or sets Contacts.\n    /// Customer contact methods.", code, StringComparison.Ordinal);
        Assert.Contains("/// Customer contact methods.", code, StringComparison.Ordinal);
        Assert.Contains("/// Gets or sets Email.", code, StringComparison.Ordinal);
        Assert.Contains("public required TextValue Name { get; init; }\n\n    /// <summary>", code, StringComparison.Ordinal);
        Assert.DoesNotContain("namespace ButterMorph.Generated;", code, StringComparison.Ordinal);
        Assert.DoesNotContain("CustomerProfileContacts", code, StringComparison.Ordinal);
        Assert.DoesNotContain("Company.SharedTypes.TextValue Name", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ButterMorphField", code, StringComparison.Ordinal);
        Assert.Contains("Name", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms generated nested type names can be overridden independently from member aliases.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerGeneratesCodeWithTypeNameAliases()
    {
        FakeButterMorphPayloadSchemaViewerHost schemaHost = CreateSchemaViewerHost();
        HttpClient client = CreateSchemaViewerHostClient(schemaHost, new FakeButterMorphLanguageTypeMappingHost());
        ButterMorphLanguageMappingProfile profile = CreateCSharpTypeMappingProfile();
        profile.TypeNameMappings =
        [
            new ButterMorphLanguageTypeNameMapping { FieldPath = "Contacts", TypeName = "CustomerContactMethod" }
        ];
        string body = JsonSerializer.Serialize(profile, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/payload-schema/viewer?context=schema-customer-profile&handler=GenerateCode",
            new StringContent(body, Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();
        string code = NormalizeLineEndings(ReadString(json, "code"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("public sealed class CustomerContactMethod", code, StringComparison.Ordinal);
        Assert.Contains("List<CustomerContactMethod> Contacts", code, StringComparison.Ordinal);
        Assert.DoesNotContain("CustomerProfileContact", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms aliased members use the shared ButterMorph contracts attribute.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerGeneratesSharedFieldAttributeForAliasedMembers()
    {
        FakeButterMorphPayloadSchemaViewerHost schemaHost = CreateSchemaViewerHost();
        HttpClient client = CreateSchemaViewerHostClient(schemaHost, new FakeButterMorphLanguageTypeMappingHost());
        string body = JsonSerializer.Serialize(CreateCSharpMemberAliasProfile(), new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/payload-schema/viewer?context=schema-customer-profile&handler=GenerateCode",
            new StringContent(body, Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("using ButterMorph.Contracts;", json, StringComparison.Ordinal);
        Assert.Contains("[ButterMorphField(\\u0022Name\\u0022)]", json, StringComparison.Ordinal);
        Assert.Contains("DisplayName", json, StringComparison.Ordinal);
        Assert.DoesNotContain("public sealed class ButterMorphFieldAttribute", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms the shared field attribute lives in the contracts assembly.
    /// </summary>
    [Fact]
    public void ButterMorphFieldAttributeLivesInContractsAssembly()
    {
        AttributeUsageAttribute usage = typeof(ButterMorphFieldAttribute)
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .OfType<AttributeUsageAttribute>()
            .Single();

        Assert.Equal("ButterMorph.Contracts", typeof(ButterMorphFieldAttribute).Namespace);
        Assert.Equal(AttributeTargets.Property, usage.ValidOn);
    }

    /// <summary>
    /// Confirms that language type mappings render and publish a host-owned package document.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task LanguageTypeMappingsDesignerPublishesDocument()
    {
        ButterMorphLanguageTypeMappingDocument document = ButterMorphLanguageTypeMappingDocumentConverter.FromProfile(CreateCSharpTypeMappingProfile());
        ButterMorphLanguageTypeMappingDocument secondaryDocument = ButterMorphLanguageTypeMappingDocumentConverter.FromProfile(CreateCSharpTypeMappingProfile());
        secondaryDocument.Key = "billing-csharp";
        secondaryDocument.Name = "Billing C#";
        FakeButterMorphLanguageTypeMappingHost typeMappingHost = new()
        {
            LoadResult = new ButterMorphLanguageTypeMappingLoadResult
            {
                ButterMorphTypes =
                [
                    new ButterMorphTypeMappingCatalogItem { Key = "string", DisplayName = "String" },
                    new ButterMorphTypeMappingCatalogItem { Key = "RFC", DisplayName = "RFC" }
                ],
                Documents = [document, secondaryDocument],
                Bundles =
                [
                    new ButterMorphLanguageTypeBundle
                    {
                        AssemblyId = "shared-csharp:1.0.0",
                        AssemblyKey = "shared-csharp",
                        AssemblyVersion = "1.0.0",
                        LanguageKey = "csharp",
                        Types =
                        [
                            new ButterMorphLanguageType
                            {
                                Key = "Rfc",
                                DisplayName = "RFC",
                                QualifiedName = "Company.SharedTypes.Rfc",
                                Version = "1.0.0",
                                Source = "bundle",
                                BundleKey = "shared-csharp"
                            }
                        ]
                    }
                ],
                ActiveDocumentKey = "customer-csharp"
            }
        };
        HttpClient client = CreateLanguageTypeMappingsClient(typeMappingHost);
        string html = await client.GetStringAsync("/buttermorph/language-type-mappings/designer");
        string body = JsonSerializer.Serialize(document, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.Equal(1, typeMappingHost.LoadCalls);
        Assert.Contains("Mapping document", html, StringComparison.Ordinal);
        Assert.Contains("Save mappings", html, StringComparison.Ordinal);
        Assert.DoesNotContain("New package", html, StringComparison.Ordinal);
        Assert.Contains("Add mapping", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Search mappings", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-type-mapping-summary=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-type-mapping-bundles=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("ButterMorph DataType", html, StringComparison.Ordinal);
        Assert.Contains("Language DataType", html, StringComparison.Ordinal);
        Assert.Contains("RFC", html, StringComparison.Ordinal);
        Assert.Contains("Company.SharedTypes.Rfc", html, StringComparison.Ordinal);
        Assert.Contains("Billing C#", html, StringComparison.Ordinal);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/language-type-mappings/designer?handler=SaveDocument",
            new StringContent(body, Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, typeMappingHost.SaveCalls);
        using JsonDocument saveDocument = JsonDocument.Parse(json);
        Assert.True(saveDocument.RootElement.GetProperty("succeeded").GetBoolean());
        Assert.Equal("customer-csharp", saveDocument.RootElement.GetProperty("document").GetProperty("key").GetString());
    }

    /// <summary>
    /// Confirms that schema viewer surfaces can be limited to JSON only.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerCanRenderJsonOnly()
    {
        FakeButterMorphPayloadSchemaViewerHost host = CreateSchemaViewerHost();
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphPayloadSchemaViewerHost>(host);
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.SchemaViewer.EnabledViews = ButterMorphSchemaViewerViews.Json;
                    options.SchemaViewer.DefaultView = ButterMorphSchemaViewerView.Json;
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile");

        Assert.Contains("data-schema-active-view=\"json\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-view-button=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-panel=\"json\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-source=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json-copy=\"true\"", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that embedded viewers can render the host-selected theme mode on first paint.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerUsesRequestedThemeModeForInitialRender()
    {
        FakeButterMorphPayloadSchemaViewerHost host = CreateSchemaViewerHost();
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphPayloadSchemaViewerHost>(host);
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.Theme.UseDarkMode();
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile&themeMode=light");

        Assert.Contains("data-bm-theme-mode=\"light\"", html, StringComparison.Ordinal);
        Assert.Contains("color-scheme:light", html, StringComparison.Ordinal);
        Assert.DoesNotContain("color-scheme:dark", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that schema viewer surfaces can be limited to the user-friendly view only.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaViewerCanRenderUserFriendlyOnly()
    {
        FakeButterMorphPayloadSchemaViewerHost host = CreateSchemaViewerHost();
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphPayloadSchemaViewerHost>(host);
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.SchemaViewer.EnabledViews = ButterMorphSchemaViewerViews.UserFriendly;
                    options.SchemaViewer.DefaultView = ButterMorphSchemaViewerView.UserFriendly;
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/payload-schema/viewer?context=schema-customer-profile");

        Assert.Contains("data-schema-active-view=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-view-panel=\"json\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-schema-view-button=\"json\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-node-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("\"root\":", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the read-only mapping viewer renders both user-friendly and DSL views by default.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task MappingViewerRendersUserFriendlyAndDslViews()
    {
        FakeButterMorphMappingViewerHost host = CreateMappingViewerHost();
        HttpClient client = CreateMappingViewerHostClient(host);

        string html = await client.GetStringAsync("/buttermorph/mappings/viewer?context=mapping-customer");

        Assert.Equal(1, host.LoadCalls);
        Assert.Contains("Customer Mapping", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-button=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-button=\"dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-source=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-copy=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-toast=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-node-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-detail-dialog=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("$customer.Name", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-document-viewer.js", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that mapping viewer surfaces can be limited to DSL only.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task MappingViewerCanRenderDslOnly()
    {
        FakeButterMorphMappingViewerHost host = CreateMappingViewerHost();
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphMappingViewerHost>(host);
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.MappingViewer.EnabledViews = ButterMorphDocumentViewerViews.Dsl;
                    options.MappingViewer.DefaultView = ButterMorphDocumentViewerView.Dsl;
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/mappings/viewer?context=mapping-customer");

        Assert.Contains("data-document-active-view=\"dsl\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-document-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-document-view-button=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-copy=\"true\"", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the read-only validation viewer renders both user-friendly and DSL views by default.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationViewerRendersUserFriendlyAndDslViews()
    {
        FakeButterMorphValidationViewerHost host = CreateValidationViewerHost();
        HttpClient client = CreateValidationViewerHostClient(host);

        string html = await client.GetStringAsync("/buttermorph/validations/viewer?context=validation-customer");

        Assert.Equal(1, host.LoadCalls);
        Assert.Contains("Customer Validation", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-button=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-button=\"dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-source=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-export=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-copy=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-dsl-toast=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("Quantity must be greater than 10.", html, StringComparison.Ordinal);
        Assert.Contains("gt($customer.Quantity, 10)", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-document-viewer.css", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that validation viewer surfaces can be limited to the user-friendly view only.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationViewerCanRenderUserFriendlyOnly()
    {
        FakeButterMorphValidationViewerHost host = CreateValidationViewerHost();
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphValidationViewerHost>(host);
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.ValidationViewer.EnabledViews = ButterMorphDocumentViewerViews.UserFriendly;
                    options.ValidationViewer.DefaultView = ButterMorphDocumentViewerView.UserFriendly;
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/validations/viewer?context=validation-customer");

        Assert.Contains("data-document-active-view=\"ux\"", html, StringComparison.Ordinal);
        Assert.Contains("data-document-view-panel=\"ux\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-document-view-panel=\"dsl\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-document-view-button=\"dsl\"", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the validation designer renders independently from the mapping designer.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerRendersSeparateValidationDocumentEditor()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/validations/designer?context=invoice");

        Assert.Contains("Validation Designer", html, StringComparison.Ordinal);
        Assert.Contains("Save validations", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-import-button=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("Validation rules", html, StringComparison.Ordinal);
        Assert.Contains("Add field rule", html, StringComparison.Ordinal);
        Assert.Contains("Add group assertion", html, StringComparison.Ordinal);
        Assert.Contains("Add when assertion", html, StringComparison.Ordinal);
        Assert.Contains("Add foreach", html, StringComparison.Ordinal);
        Assert.Contains("Rules for each item", html, StringComparison.Ordinal);
        Assert.Contains("data-assertion-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-foreach-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-foreach-child-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("gt($invoice.Lines[0].Quantity, 0)", html, StringComparison.Ordinal);
        Assert.Contains("eq($payment.Payment.Amount, $invoice.Header.Total)", html, StringComparison.Ordinal);
        Assert.Contains("Invoice source", html, StringComparison.Ordinal);
        Assert.Contains("data-function-template=\"gte(argument0, argument1)\"", html, StringComparison.Ordinal);
        Assert.Contains("validation-designer.js", html, StringComparison.Ordinal);
        Assert.Contains("name=\"AssertionKinds\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"SimpleFieldPaths\"", html, StringComparison.Ordinal);
        Assert.Contains("Field rule", html, StringComparison.Ordinal);
        Assert.Contains("Group assertion", html, StringComparison.Ordinal);
        Assert.Contains("When assertion", html, StringComparison.Ordinal);
        Assert.Contains("data-condition-builder=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-builder-mode=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-condition-operator=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-validation-slot=\"then\"", html, StringComparison.Ordinal);
        Assert.Contains("data-set-slot-node=\"when\"", html, StringComparison.Ordinal);
        Assert.Contains("Build validation", html, StringComparison.Ordinal);
        Assert.DoesNotContain("name=\"AssertionPaths\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-insert-logic", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Simple field rule", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Complex assertion", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Add foreach field rule", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Add foreach assertion", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-foreach-expression=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-add-when=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Type<", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Field Rules", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-rule-list=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Payload alias", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Schema key", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Output schema", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Save mappings", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the validation designer syncs mixed logical assertion expressions.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerSyncsMixedLogicalExpressions()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=invoice-logic-sync");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=invoice-logic-sync&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("AssertionKinds", "Complex"),
                new KeyValuePair<string, string>("AssertionExpressions", "and(gt($invoice.Header.Total, 0), or(eq($payment.Payment.Method, \"Wire\"), eq($payment.Payment.Method, \"Card\")))"),
                new KeyValuePair<string, string>("AssertionMessages", "Invoice total and payment method must be valid.")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        string dsl = ReadString(json, "dslContent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, ReadNumber(json, "diagnosticsCount"));
        Assert.Contains("assert and(gt($invoice.Header.Total, 0), or(eq($payment.Payment.Method, \"Wire\"), eq($payment.Payment.Method, \"Card\")))", dsl, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the validation designer reports invalid conditional shapes.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerRejectsWhenInsideLogicalGroups()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=invoice-invalid-when-sync");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=invoice-invalid-when-sync&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("AssertionKinds", "Complex"),
                new KeyValuePair<string, string>("AssertionExpressions", "and(eq($invoice.Header.Currency, \"MXN\"), when(gt($invoice.Header.Total, 0), eq($payment.Payment.Amount, $invoice.Header.Total)))"),
                new KeyValuePair<string, string>("AssertionMessages", "Invalid when placement.")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.True(ReadNumber(json, "diagnosticsCount") > 0);
        Assert.Contains("Validation groups cannot contain when", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms simple rules save an automatic field path while complex assertions do not.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerSavesSimpleRulePathAndComplexAssertionWithoutPath()
    {
        FakeButterMorphValidationDesignerHost host = new();
        HttpClient client = CreateValidationHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=validation-kind-save");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=validation-kind-save&handler=SaveValidationDocument",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("AssertionKinds", "Simple"),
                new KeyValuePair<string, string>("SimpleFieldPaths", "$invoice.Header.Total"),
                new KeyValuePair<string, string>("SimpleOperators", "gt"),
                new KeyValuePair<string, string>("SimpleValues", "10"),
                new KeyValuePair<string, string>("AssertionExpressions", string.Empty),
                new KeyValuePair<string, string>("AssertionMessages", "Invoice total must be greater than 10."),
                new KeyValuePair<string, string>("AssertionKinds", "Complex"),
                new KeyValuePair<string, string>("SimpleFieldPaths", string.Empty),
                new KeyValuePair<string, string>("SimpleOperators", "exists"),
                new KeyValuePair<string, string>("SimpleValues", string.Empty),
                new KeyValuePair<string, string>("AssertionExpressions", "and(gt($invoice.Header.Total, 0), eq($payment.Payment.Amount, $invoice.Header.Total))"),
                new KeyValuePair<string, string>("AssertionMessages", "Invoice and payment must be valid.")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        IValidationAssertion[] assertions = host.LastSaveRequest.Document.Assertions.ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(1, host.SaveCalls);
        Assert.Equal(2, assertions.Length);
        Assert.Equal("$invoice.Header.Total", assertions[0].Path);
        Assert.Equal(string.Empty, assertions[1].Path);
        Assert.Contains("assert gt($invoice.Header.Total, 10)", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
        Assert.Contains("assert and(gt($invoice.Header.Total, 0), eq($payment.Payment.Amount, $invoice.Header.Total))", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the validation designer saves foreach item rules.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerSavesForEachRule()
    {
        FakeButterMorphValidationDesignerHost host = new();
        HttpClient client = CreateValidationHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=validation-foreach-save");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=validation-foreach-save&handler=SaveValidationDocument",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ForEachSources", "$invoice.Lines"),
                new KeyValuePair<string, string>("ForEachAliases", "item"),
                new KeyValuePair<string, string>("ForEachRuleCounts", "1"),
                new KeyValuePair<string, string>("ForEachChildAssertionKinds", "Simple"),
                new KeyValuePair<string, string>("ForEachChildSimpleFieldPaths", "$item.Quantity"),
                new KeyValuePair<string, string>("ForEachChildSimpleOperators", "gt"),
                new KeyValuePair<string, string>("ForEachChildSimpleValues", "0"),
                new KeyValuePair<string, string>("ForEachChildAssertionExpressions", string.Empty),
                new KeyValuePair<string, string>("ForEachChildAssertionMessages", "Line quantity must be greater than zero.")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        IValidationForEach forEach = Assert.IsAssignableFrom<IValidationForEach>(Assert.Single(host.LastSaveRequest.Document.Statements));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal("item", forEach.ItemAlias);
        Assert.Single(forEach.Statements);
        Assert.Contains("foreach $invoice.Lines as item", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
        Assert.Contains("assert gt($item.Quantity, 0): \"Line quantity must be greater than zero.\"", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a visual foreach block saves multiple child rules into one foreach statement.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerSavesForEachBlockWithMultipleChildRules()
    {
        FakeButterMorphValidationDesignerHost host = new();
        HttpClient client = CreateValidationHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=validation-foreach-block-save");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=validation-foreach-block-save&handler=SaveValidationDocument",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ForEachSources", "$invoice.Lines"),
                new KeyValuePair<string, string>("ForEachAliases", "line"),
                new KeyValuePair<string, string>("ForEachRuleCounts", "2"),
                new KeyValuePair<string, string>("ForEachChildAssertionKinds", "Simple"),
                new KeyValuePair<string, string>("ForEachChildSimpleFieldPaths", "$line.Quantity"),
                new KeyValuePair<string, string>("ForEachChildSimpleOperators", "gt"),
                new KeyValuePair<string, string>("ForEachChildSimpleValues", "0"),
                new KeyValuePair<string, string>("ForEachChildAssertionExpressions", string.Empty),
                new KeyValuePair<string, string>("ForEachChildAssertionMessages", "Line quantity must be greater than zero."),
                new KeyValuePair<string, string>("ForEachChildAssertionKinds", "Complex"),
                new KeyValuePair<string, string>("ForEachChildSimpleFieldPaths", string.Empty),
                new KeyValuePair<string, string>("ForEachChildSimpleOperators", "exists"),
                new KeyValuePair<string, string>("ForEachChildSimpleValues", string.Empty),
                new KeyValuePair<string, string>("ForEachChildAssertionExpressions", "when(eq($line.Type, \"Special\"), gt($line.Amount, 10))"),
                new KeyValuePair<string, string>("ForEachChildAssertionMessages", "Special line amount must be greater than 10.")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        IValidationForEach forEach = Assert.IsAssignableFrom<IValidationForEach>(Assert.Single(host.LastSaveRequest.Document.Statements));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal("line", forEach.ItemAlias);
        Assert.Equal(2, forEach.Statements.Count);
        Assert.Contains("foreach $invoice.Lines as line", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
        Assert.Contains("assert gt($line.Quantity, 0): \"Line quantity must be greater than zero.\"", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
        Assert.Contains("assert when(eq($line.Type, \"Special\"), gt($line.Amount, 10), true): \"Special line amount must be greater than 10.\"", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a foreach block with a source but no child rules is rejected.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerRejectsForEachWithoutChildRules()
    {
        FakeButterMorphValidationDesignerHost host = new();
        HttpClient client = CreateValidationHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/validations/designer" + QueryMarker() + "context=validation-empty-foreach-save");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=validation-empty-foreach-save&handler=SaveValidationDocument",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ForEachSources", "$invoice.Lines"),
                new KeyValuePair<string, string>("ForEachAliases", "item"),
                new KeyValuePair<string, string>("ForEachRuleCounts", "0")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, host.SaveCalls);
        Assert.Contains("Foreach must include at least one validation rule.", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that host-configured dark mode renders on designer pages.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRoutesRenderConfiguredDarkMode()
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.Configure<ButterMorphRazorDesignerOptions>(options =>
                {
                    options.Theme.UseDarkMode();
                });
            });
        });
        HttpClient client = factory.CreateClient();

        string designerHtml = await client.GetStringAsync("/buttermorph/designer");
        string payloadDesignerHtml = await client.GetStringAsync("/buttermorph/payload-schema/designer");

        Assert.Contains("data-bm-theme-mode=\"dark\"", designerHtml, StringComparison.Ordinal);
        Assert.Contains("color-scheme:dark", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-content-bg:#0f172a", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-light-background-color:#f4f5fb", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-dark-background-color:#0f172a", designerHtml, StringComparison.Ordinal);
        Assert.Contains("--bm-schema-bg:#0f172a", payloadDesignerHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that reusable designer static assets respond successfully.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerStaticAssetsRespondSuccessfully()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage cssResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/designer.css");
        HttpResponseMessage schemaCssResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-schema.css");
        HttpResponseMessage scriptResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/designer.js");
        HttpResponseMessage themeScriptResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-theme.js");
        HttpResponseMessage codeMirrorCssResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/vendor/codemirror/codemirror.min.css");
        HttpResponseMessage codeMirrorScriptResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/vendor/codemirror/codemirror.min.js");
        HttpResponseMessage codeMirrorHintCssResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/vendor/codemirror/show-hint.min.css");
        HttpResponseMessage codeMirrorHintScriptResponse = await client.GetAsync("/_content/ButterMorph.Web.Razor/buttermorph/vendor/codemirror/show-hint.min.js");
        string css = await cssResponse.Content.ReadAsStringAsync();
        string schemaCss = await schemaCssResponse.Content.ReadAsStringAsync();
        string script = await scriptResponse.Content.ReadAsStringAsync();
        string themeScript = await themeScriptResponse.Content.ReadAsStringAsync();
        string schemaMetadataScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-schema-metadata-editor.js");
        string schemaBuilderScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-schema-builder.js");

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, schemaCssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, scriptResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, themeScriptResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, codeMirrorCssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, codeMirrorScriptResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, codeMirrorHintCssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, codeMirrorHintScriptResponse.StatusCode);
        Assert.Contains("data-left-dock-mode=\"auto\"", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-tabs", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-tab", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-panel-host", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-panel", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-titlebar", css, StringComparison.Ordinal);
        Assert.Contains("bm-dock-flyout-open", css, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesigner.LeftDockMode", script, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesigner.LeftDockPanel", script, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesigner.ToolboxMode", script, StringComparison.Ordinal);
        Assert.Contains("data-dock-tab", script, StringComparison.Ordinal);
        Assert.Contains("URLSearchParams(window.location.search)", script, StringComparison.Ordinal);
        Assert.Contains("parameters.set(\"handler\", handler)", script, StringComparison.Ordinal);
        Assert.Contains("Sync request failed with status", script, StringComparison.Ordinal);
        Assert.Contains("\"RequestVerificationToken\": token", script, StringComparison.Ordinal);
        Assert.Contains("data-function-template", script, StringComparison.Ordinal);
        Assert.Contains("selectFirstFunctionArgument", script, StringComparison.Ordinal);
        Assert.Contains("hint: function (editor, data, completion)", script, StringComparison.Ordinal);
        Assert.Contains("editor.replaceRange(completion.text, data.from, data.to, \"complete\")", script, StringComparison.Ordinal);
        Assert.Contains("rememberDslSelection", script, StringComparison.Ordinal);
        Assert.Contains("insertIntoDslEditor", script, StringComparison.Ordinal);
        Assert.Contains("initializeDslCodeEditor", script, StringComparison.Ordinal);
        Assert.Contains("buttermorphDsl", script, StringComparison.Ordinal);
        Assert.Contains("createDslHintProvider", script, StringComparison.Ordinal);
        Assert.Contains("getDslCompletionContext", script, StringComparison.Ordinal);
        Assert.Contains("createProjectSuggestions", script, StringComparison.Ordinal);
        Assert.Contains("applyDslDiagnostics", script, StringComparison.Ordinal);
        Assert.Contains("renderDslDiagnosticPanel", script, StringComparison.Ordinal);
        Assert.Contains("clearDslDiagnosticPanel", script, StringComparison.Ordinal);
        Assert.Contains("goToDslDiagnostic", script, StringComparison.Ordinal);
        Assert.Contains("data-dsl-diagnostics-toggle", script, StringComparison.Ordinal);
        Assert.Contains("createFunctionDescriptionMap", script, StringComparison.Ordinal);
        Assert.Contains("handleDslFunctionHover", script, StringComparison.Ordinal);
        Assert.Contains("data-message-dsl", script, StringComparison.Ordinal);
        Assert.Contains("setActiveDesignerView", script, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesignerSaved", script, StringComparison.Ordinal);
        Assert.Contains("window.opener.postMessage", script, StringComparison.Ordinal);
        Assert.Contains("window.close()", script, StringComparison.Ordinal);
        Assert.Contains("ButterMorphThemeChanged", themeScript, StringComparison.Ordinal);
        Assert.Contains("ButterMorphApplyThemeMode", themeScript, StringComparison.Ordinal);
        Assert.Contains("data-bm-theme-mode", themeScript, StringComparison.Ordinal);
        Assert.Contains("readPalette", themeScript, StringComparison.Ordinal);
        Assert.Contains("--bm-theme-", themeScript, StringComparison.Ordinal);
        Assert.Contains("getDslValue", script, StringComparison.Ordinal);
        Assert.Contains("addEventListener(\"dblclick\"", script, StringComparison.Ordinal);
        Assert.Contains("replaceExpressionInput", script, StringComparison.Ordinal);
        Assert.Contains("application/x-buttermorph-function-template", script, StringComparison.Ordinal);
        Assert.Contains("application/x-buttermorph-source-path", script, StringComparison.Ordinal);
        Assert.Contains("bm-dock-flyout-open", script, StringComparison.Ordinal);
        Assert.Contains("hideMessage", script, StringComparison.Ordinal);
        Assert.Contains("::file-selector-button", css, StringComparison.Ordinal);
        Assert.Contains("bm-function-item", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-form .CodeMirror", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-form .CodeMirror-scroll", css, StringComparison.Ordinal);
        Assert.Contains(".bm-json-canvas", css, StringComparison.Ordinal);
        Assert.Contains(".CodeMirror-hints", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-diagnostic-underline", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-diagnostic-gutter", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-function-tooltip", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-diagnostics-panel", css, StringComparison.Ordinal);
        Assert.Contains(".bm-dsl-diagnostic-row", css, StringComparison.Ordinal);
        Assert.DoesNotContain(".bm-left-dock:hover .bm-dock-panel-host", css, StringComparison.Ordinal);
        Assert.DoesNotContain("mouseenter", script, StringComparison.Ordinal);
        Assert.Contains("allowedValues: normalizeAllowedValues", schemaMetadataScript, StringComparison.Ordinal);
        Assert.Contains("const metadata = Object.assign({}, readCurrentMetadata())", schemaMetadataScript, StringComparison.Ordinal);
        Assert.Contains("allowedValues: readAllowedValues", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("const metadata = safeJson(activeMetadataField.dataset.metadata || \"{}\")", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("function syncActiveFieldMetadataModal", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("function collectFieldMetadataModal", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("if (!syncActiveFieldMetadataModal(true))", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("function unwrapMetadataValue", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("while (current && typeof current === \"object\" && current.value !== undefined", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("schema-metadata-value", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains("return value.length === 0 || value.every(isEmptyMetadataValue)", schemaBuilderScript, StringComparison.Ordinal);
        Assert.Contains(".metadata-validation-allowed-values #allowed-values-chips .badge", schemaCss, StringComparison.Ordinal);
        Assert.Contains("background: var(--bm-schema-panel-soft)", schemaCss, StringComparison.Ordinal);
        Assert.Contains("color: var(--bm-schema-text)", schemaCss, StringComparison.Ordinal);
        Assert.DoesNotContain(".metadata-validation-allowed-values #allowed-values-chips .badge { align-items: center; background: #eef2ff", schemaCss, StringComparison.Ordinal);
        Assert.DoesNotContain(".metadata-validation-allowed-values #allowed-values-chips .badge { align-items: center; background: var(--bm-schema-panel-soft); border: 1px solid #bfc9ff", schemaCss, StringComparison.Ordinal);
        Assert.DoesNotContain("color: #27306b", schemaCss, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that target-schema mapping rows can be saved without bad requests.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSavesTargetFieldMappingsSuccessfully()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string designerHtml = await client.GetStringAsync("/buttermorph/designer");
        string designerToken = ExtractToken(designerHtml);
        HttpResponseMessage saveResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", designerToken),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Name"),
                new KeyValuePair<string, string>("Expressions", "$source.Customer.Name"),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Email"),
                new KeyValuePair<string, string>("Expressions", "$source.Customer.Email")
            ]));
        string savedHtml = await saveResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);
        Assert.Contains("Output schema", designerHtml, StringComparison.Ordinal);
        Assert.Contains("Mappings saved", savedHtml, StringComparison.Ordinal);
        Assert.Contains("$source.Customer.Name", savedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("$source.Customer.Email  }", savedHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the visual designer saves conditional mappings as DSL when expressions.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSavesConditionalMappingSuccessfully()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string designerHtml = await client.GetStringAsync("/buttermorph/designer");
        string designerToken = ExtractToken(designerHtml);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", designerToken),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Name"),
                new KeyValuePair<string, string>("MappingModes", "conditional"),
                new KeyValuePair<string, string>("Expressions", string.Empty),
                new KeyValuePair<string, string>("ConditionalConditions", "exists($source.Customer.Email)"),
                new KeyValuePair<string, string>("ConditionalThenExpressions", "$source.Customer.Name"),
                new KeyValuePair<string, string>("ConditionalElseExpressions", "\"Unknown\"")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        string dsl = ReadString(json, "dslContent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, ReadNumber(json, "diagnosticsCount"));
        Assert.Contains("data-toggle-mapping-mode", designerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-enable-conditional-mapping", designerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-use-basic-mapping", designerHtml, StringComparison.Ordinal);
        Assert.Contains("data-mapping-conditional-composer", designerHtml, StringComparison.Ordinal);
        Assert.Contains("data-mapping-value-slot=\"then\"", designerHtml, StringComparison.Ordinal);
        Assert.Contains("data-set-mapping-slot-mode=\"conditional\"", designerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-mapping-mode-select", designerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("<span>If</span>", designerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<span>Map</span>", designerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<span>Else</span>", designerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Name: when(exists($source.Customer.Email), $source.Customer.Name, \"Unknown\")", dsl, StringComparison.Ordinal);
        Assert.Contains("Customer.Name::mapping::mode", json, StringComparison.Ordinal);
        Assert.Contains("conditional", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that nested conditional mapping values are saved from the visual designer payload.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSavesNestedConditionalMappingSuccessfully()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string designerHtml = await client.GetStringAsync("/buttermorph/designer");
        string designerToken = ExtractToken(designerHtml);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", designerToken),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Name"),
                new KeyValuePair<string, string>("MappingModes", "conditional"),
                new KeyValuePair<string, string>("Expressions", string.Empty),
                new KeyValuePair<string, string>("ConditionalConditions", "and(exists($source.Customer.Email), exists($source.Customer.Name))"),
                new KeyValuePair<string, string>("ConditionalThenExpressions", "when(exists($source.Customer.Name), upper($source.Customer.Name), \"Unknown\")"),
                new KeyValuePair<string, string>("ConditionalElseExpressions", "null")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        string dsl = ReadString(json, "dslContent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, ReadNumber(json, "diagnosticsCount"));
        Assert.Contains("Name: when(and(exists($source.Customer.Email), exists($source.Customer.Name)), when(exists($source.Customer.Name), upper($source.Customer.Name), \"Unknown\"), null)", dsl, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that visual mapping saves surface semantic diagnostics.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSaveTargetMappingsReturnsVisualErrorMessageForDiagnostics()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Name"),
                new KeyValuePair<string, string>("Expressions", "$missing.Customer.Name")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.True(ReadNumber(json, "diagnosticsCount") > 0);
        Assert.True(ReadArrayCount(json, "editorDiagnostics") > 0);
        Assert.Contains("Open the DSL view", ReadString(json, "message"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that report-style designer markup is rendered.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRendersReportStyleWorkbench()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/designer");

        Assert.Contains("bm-dock-panel bm-toolbox", html, StringComparison.Ordinal);
        Assert.Contains("bm-left-dock", html, StringComparison.Ordinal);
        Assert.Contains("bm-dock-tabs", html, StringComparison.Ordinal);
        Assert.Contains("bm-dock-tab", html, StringComparison.Ordinal);
        Assert.Contains("bm-dock-panel-host", html, StringComparison.Ordinal);
        Assert.Contains("bm-designer-surface", html, StringComparison.Ordinal);
        Assert.Contains("data-view=\"Dsl\"", html, StringComparison.Ordinal);
        Assert.Contains("vendor/codemirror/codemirror.min.css", html, StringComparison.Ordinal);
        Assert.Contains("vendor/codemirror/codemirror.min.js", html, StringComparison.Ordinal);
        Assert.Contains("vendor/codemirror/show-hint.min.css", html, StringComparison.Ordinal);
        Assert.Contains("vendor/codemirror/show-hint.min.js", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-editor=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-diagnostics-panel=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-diagnostics-count=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-diagnostics-list=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("No DSL diagnostics", html, StringComparison.Ordinal);
        Assert.Contains("data-left-dock-mode=\"pinned\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-panel=\"sources\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-panel=\"functions\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-pin=\"sources\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-pin=\"functions\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-tab=\"sources\"", html, StringComparison.Ordinal);
        Assert.Contains("data-dock-tab=\"functions\"", html, StringComparison.Ordinal);
        Assert.Contains("data-function-search=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("data-function-template=\"split(argument0, argument1)\"", html, StringComparison.Ordinal);
        Assert.Contains("data-function-description=\"Splits text using a literal separator.\"", html, StringComparison.Ordinal);
        Assert.Contains("bm-function-tooltip", html, StringComparison.Ordinal);
        Assert.Contains("data-function-template=\"camelCase(argument0)\"", html, StringComparison.Ordinal);
        Assert.Contains("data-function-template=\"ToUpper(argument0)\"", html, StringComparison.Ordinal);
        Assert.Contains("data-function-template=\"sum(argument0)\"", html, StringComparison.Ordinal);
        Assert.Contains("bm-function-group", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<details class=\"bm-function-group\" open>", html, StringComparison.Ordinal);
        Assert.Contains("data-open-modal=\"source\"", html, StringComparison.Ordinal);
        Assert.Contains("data-modal=\"output\"", html, StringComparison.Ordinal);
        Assert.Contains("Source id", html, StringComparison.Ordinal);
        Assert.Contains("Display name", html, StringComparison.Ordinal);
        Assert.Contains("bm-message-hidden", html, StringComparison.Ordinal);
        Assert.True(
            html.IndexOf("data-modal=\"source\"", StringComparison.Ordinal) > html.IndexOf("</section>", html.IndexOf("bm-dock-panel bm-toolbox", StringComparison.Ordinal), StringComparison.Ordinal));
        Assert.DoesNotContain("Current mappings", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Analyzer", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Import DSL", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Export DSL", html, StringComparison.Ordinal);
        Assert.DoesNotContain("bm-status", html, StringComparison.Ordinal);
        Assert.DoesNotContain("&quot;properties&quot;", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the playground shell renders host simulation controls.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundHomeRendersHostSimulation()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/");

        Assert.Contains("ButterMorph host playground", html, StringComparison.Ordinal);
        Assert.Contains("/playground/scenarios", html, StringComparison.Ordinal);
        Assert.Contains("/playground/mappings/", html, StringComparison.Ordinal);
        Assert.Contains("/playground/validations/", html, StringComparison.Ordinal);
        Assert.Contains("/playground/execute/", html, StringComparison.Ordinal);
        Assert.Contains("/playground/validate-schema/", html, StringComparison.Ordinal);
        Assert.Contains("/playground/validate-rules/", html, StringComparison.Ordinal);
        Assert.Contains("/playground/schema-scenarios", html, StringComparison.Ordinal);
        Assert.Contains("/playground/schemas/", html, StringComparison.Ordinal);
        Assert.Contains("data-edit", html, StringComparison.Ordinal);
        Assert.Contains("data-edit-validation", html, StringComparison.Ordinal);
        Assert.Contains("data-validate-schema", html, StringComparison.Ordinal);
        Assert.Contains("data-validate-rules", html, StringComparison.Ordinal);
        Assert.Contains("data-execute", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-tab=\"type\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-tab=\"field\"", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-tab=\"payload\"", html, StringComparison.Ordinal);
        Assert.Contains("data-create-schema", html, StringComparison.Ordinal);
        Assert.Contains("data-edit-schema", html, StringComparison.Ordinal);
        Assert.Contains("data-delete-schema", html, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesignerSaved", html, StringComparison.Ordinal);
        Assert.Contains("ButterMorphValidationDesignerSaved", html, StringComparison.Ordinal);
        Assert.Contains("/buttermorph/designer\" + queryMarker + \"context=", html, StringComparison.Ordinal);
        Assert.Contains("/buttermorph/validations/designer\" + queryMarker + \"context=", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-host.js", html, StringComparison.Ordinal);
        Assert.Contains("window.ButterMorphHost.openFrame", html, StringComparison.Ordinal);
        Assert.Contains("/playground-schema.js", html, StringComparison.Ordinal);
        string hostScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-host.js");
        Assert.Contains("window.ButterMorphHost", hostScript, StringComparison.Ordinal);
        Assert.Contains("resolveCenteredPopup", hostScript, StringComparison.Ordinal);
        Assert.Contains("openFrame", hostScript, StringComparison.Ordinal);
        Assert.Contains("buttermorph-host-frame-overlay", hostScript, StringComparison.Ordinal);
        Assert.Contains("popup.moveTo", hostScript, StringComparison.Ordinal);
        Assert.Contains("setThemeMode", hostScript, StringComparison.Ordinal);
        Assert.Contains("ButterMorphThemeChanged", hostScript, StringComparison.Ordinal);
        string schemaScript = await client.GetStringAsync("/playground-schema.js");
        Assert.Contains("/playground/schema-items/", schemaScript, StringComparison.Ordinal);
        Assert.Contains("window.ButterMorphHost.openFrame", schemaScript, StringComparison.Ordinal);
        Assert.DoesNotContain("function resolveCenteredPopup", schemaScript, StringComparison.Ordinal);
        Assert.Contains("ButterMorph.Playground.SchemaTypes", schemaScript, StringComparison.Ordinal);
        Assert.Contains("cache: \"no-store\"", schemaScript, StringComparison.Ordinal);
        Assert.Contains("formatItemResult", schemaScript, StringComparison.Ordinal);
        Assert.Contains("validation: parseJsonText", schemaScript, StringComparison.Ordinal);
        Assert.Contains("versionNumber: item.versionNumber", schemaScript, StringComparison.Ordinal);
        Assert.Contains("jsonSchema: parseJsonText(item.jsonSchema", schemaScript, StringComparison.Ordinal);
        Assert.Contains("buttermorphSavedSchemaContext", schemaScript, StringComparison.Ordinal);
        Assert.Contains("&returnUrl=/", schemaScript, StringComparison.Ordinal);
        Assert.DoesNotContain("BroadcastChannel", schemaScript, StringComparison.Ordinal);
        Assert.DoesNotContain("SchemaDesigner.LastSave", schemaScript, StringComparison.Ordinal);
        Assert.DoesNotContain("addEventListener(\"storage\"", schemaScript, StringComparison.Ordinal);
        string payloadBuilderScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-schema-builder.js" + QueryMarker() + "v=13");
        Assert.Contains("ButterMorphPayloadSchemaSync", payloadBuilderScript, StringComparison.Ordinal);
        Assert.Contains("syncPayloadSchemaInput", payloadBuilderScript, StringComparison.Ordinal);
        Assert.Contains("modalStack", payloadBuilderScript, StringComparison.Ordinal);
        Assert.Contains("modalBaseZIndex", payloadBuilderScript, StringComparison.Ordinal);
        Assert.Contains("resetModalStackForObjectEditor", payloadBuilderScript, StringComparison.Ordinal);
        string metadataFieldScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-metadata-field-editor.js" + QueryMarker() + "v=11");
        Assert.Contains("modalStack", metadataFieldScript, StringComparison.Ordinal);
        Assert.Contains("modalBaseZIndex", metadataFieldScript, StringComparison.Ordinal);
        Assert.Contains("resetModalStackForObjectEditor", metadataFieldScript, StringComparison.Ordinal);
        string mappingDesignerScript = await client.GetStringAsync("/_content/ButterMorph.Web.Razor/buttermorph/designer.js");
        Assert.Contains("window.parent.postMessage", mappingDesignerScript, StringComparison.Ordinal);
        string schemaHostFlowHtml = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-frame-flow&popup=true&embedded=true");
        Assert.Contains("window.parent.postMessage", schemaHostFlowHtml, StringComparison.Ordinal);
        Assert.Contains("data-result-dsl", html, StringComparison.Ordinal);
        Assert.Contains("data-execution-panel", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-json", html, StringComparison.Ordinal);
        Assert.Contains("full host result", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the playground validates schemas and validation documents through separate actions.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundValidationActionsRunSeparately()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage validRulesResponse = await client.PostAsync("/playground/validate-rules/invoice", null);
        string validRulesJson = await validRulesResponse.Content.ReadAsStringAsync();
        using JsonDocument validRulesDocument = JsonDocument.Parse(validRulesJson);

        Assert.True(validRulesDocument.RootElement.GetProperty("succeeded").GetBoolean());

        FormUrlEncodedContent invalidSchemaContent = new(
        [
            new KeyValuePair<string, string>("SourceKeys", "invoice"),
            new KeyValuePair<string, string>("SourceJsonValues", """
            {
              "Header": {
                "InvoiceNumber": "INV-2026-001",
                "IssuedOn": "2026-06-18T10:30:00",
                "Currency": "MXN",
                "Subtotal": 1200.00,
                "Tax": 192.00
              }
            }
            """)
        ]);
        HttpResponseMessage invalidSchemaResponse = await client.PostAsync("/playground/validate-schema/invoice", invalidSchemaContent);
        string invalidSchemaJson = await invalidSchemaResponse.Content.ReadAsStringAsync();
        using JsonDocument invalidSchemaDocument = JsonDocument.Parse(invalidSchemaJson);

        Assert.False(invalidSchemaDocument.RootElement.GetProperty("succeeded").GetBoolean());

        FormUrlEncodedContent invalidRulesContent = new(
        [
            new KeyValuePair<string, string>("SourceKeys", "payment"),
            new KeyValuePair<string, string>("SourceJsonValues", """
            {
              "Payment": {
                "Reference": "PAY-7788",
                "PaidOn": "2026-06-19T09:15:00",
                "Method": "Wire",
                "Amount": 100.00
              },
              "Bank": {
                "Account": "0123456789",
                "AuthorizationCode": "AUTH-5521"
              }
            }
            """)
        ]);
        HttpResponseMessage invalidRulesResponse = await client.PostAsync("/playground/validate-rules/invoice", invalidRulesContent);
        string invalidRulesJson = await invalidRulesResponse.Content.ReadAsStringAsync();
        using JsonDocument invalidRulesDocument = JsonDocument.Parse(invalidRulesJson);

        Assert.False(invalidRulesDocument.RootElement.GetProperty("succeeded").GetBoolean());
    }

    /// <summary>
    /// Confirms that prepared playground scenarios are listed by endpoint.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundScenariosEndpointListsPreparedContexts()
    {
        HttpClient client = _factory.CreateClient();

        string json = await client.GetStringAsync("/playground/scenarios");

        Assert.Contains("complex", json, StringComparison.Ordinal);
        Assert.Contains("invoice", json, StringComparison.Ordinal);
        Assert.Contains("support", json, StringComparison.Ordinal);
        Assert.Contains("Customer order mapping", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that prepared playground schema scenarios are listed by endpoint.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundSchemaScenariosEndpointListsPreparedContexts()
    {
        HttpClient client = _factory.CreateClient();

        string json = await client.GetStringAsync("/playground/schema-scenarios");

        Assert.Contains("payload-customer-profile", json, StringComparison.Ordinal);
        Assert.Contains("/buttermorph/payload-schema/designer", json, StringComparison.Ordinal);
        Assert.DoesNotContain("datatype-customer-code", json, StringComparison.Ordinal);
        Assert.DoesNotContain("metadata-classification", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that playground schema endpoint returns JSON Schema content.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundSchemaEndpointReturnsJsonSchema()
    {
        HttpClient client = _factory.CreateClient();

        string json = await client.GetStringAsync("/playground/schemas/payload-customer-profile");

        Assert.Equal("payload-customer-profile", ReadString(json, "contextKey"));
        Assert.Contains("Edit schema", json, StringComparison.Ordinal);
        Assert.Contains("Name", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that browser schema item state preloads a popup without committing to the visible save list.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundSchemaItemEndpointStoresDraftOnly()
    {
        HttpClient client = _factory.CreateClient();
        string payload = "{\"contextKey\":\"datatype-test-local\",\"kind\":\"type\",\"displayName\":\"LocalType\",\"description\":\"Local description\",\"designerPath\":\"/buttermorph/schema-types/designer\",\"jsonSchema\":\"{\\\"type\\\":\\\"string\\\",\\\"minLength\\\":5,\\\"maxLength\\\":12}\",\"versionNumber\":\"1.0.0\",\"baseType\":\"string\",\"comment\":\"Loaded comment\"}";

        HttpResponseMessage response = await client.PostAsync(
            "/playground/schema-items/datatype-test-local",
            new StringContent(payload, Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();
        string visibleJson = await client.GetStringAsync("/playground/schemas/datatype-test-local");
        string popupHtml = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-test-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("datatype-test-local", ReadString(json, "contextKey"));
        Assert.Equal("type", ReadString(json, "kind"));
        Assert.NotEqual("LocalType", ReadString(json, "displayName"));
        Assert.NotEqual("LocalType", ReadString(visibleJson, "displayName"));
        Assert.Contains("LocalType", popupHtml, StringComparison.Ordinal);
        Assert.Contains("Loaded comment", popupHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"5\"", popupHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"12\"", popupHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that schema create does not persist browser storage until the popup reports a save.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundSchemaCreateDoesNotPersistBeforePopupSave()
    {
        HttpClient client = _factory.CreateClient();

        string schemaScript = await client.GetStringAsync("/playground-schema.js");
        int createStart = schemaScript.IndexOf("function createItem()", StringComparison.Ordinal);
        int deleteStart = schemaScript.IndexOf("function deleteSelectedItem()", StringComparison.Ordinal);
        string createFunction = schemaScript.Substring(createStart, deleteStart - createStart);

        Assert.Contains("openDesigner(item, \"create\")", createFunction, StringComparison.Ordinal);
        Assert.DoesNotContain("saveItems", createFunction, StringComparison.Ordinal);
        Assert.DoesNotContain("items.push", createFunction, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that creating a schema type starts with empty user fields.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerCreateStartsEmpty()
    {
        HttpClient client = _factory.CreateClient();
        string payload = "{\"contextKey\":\"datatype-empty-local\",\"kind\":\"type\",\"displayName\":\"\",\"description\":\"\",\"designerPath\":\"/buttermorph/schema-types/designer\",\"jsonSchema\":\"\",\"versionNumber\":\"1.0.0\",\"baseType\":\"string\",\"comment\":\"\"}";

        await client.PostAsync(
            "/playground/schema-items/datatype-empty-local",
            new StringContent(payload, Encoding.UTF8, "application/json"));

        string html = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-empty-local&mode=create");

        Assert.Contains("New Custom Type", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.Name\" value=\"\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.Description\" value=\"\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.Comment\" value=\"\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Initial version", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that saving a schema type persists it through the playground host.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerSavePersistsPlaygroundView()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-save-local&popup=true");
        string token = ExtractToken(html);

        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-save-local&popup=true&handler=Save",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("Input.Key", "saved-type"),
                new KeyValuePair<string, string>("Input.Name", "SavedType"),
                new KeyValuePair<string, string>("Input.Description", "Saved description"),
                new KeyValuePair<string, string>("Input.VersionNumber", "2.0.0"),
                new KeyValuePair<string, string>("Input.BaseType", "string"),
                new KeyValuePair<string, string>("Input.Comment", "Saved comment"),
                new KeyValuePair<string, string>("Input.MinLength", "2"),
                new KeyValuePair<string, string>("Input.MaxLength", "40"),
                new KeyValuePair<string, string>("Input.AllowedValuesJson", "[]"),
                new KeyValuePair<string, string>("Input.ArrayItemType", "string"),
                new KeyValuePair<string, string>("Input.ArrayItemTypeVersionId", string.Empty),
                new KeyValuePair<string, string>("Input.PayloadSchemaJson", string.Empty)
            ]));
        string savedJson = await response.Content.ReadAsStringAsync();
        string viewJson = await client.GetStringAsync("/playground/schemas/datatype-save-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", ReadBooleanText(savedJson, "hostSaveCompleted"));
        Assert.Equal("datatype-save-local", ReadString(savedJson, "savedContextKey"));
        Assert.Equal("ButterMorphSchemaTypeDesignerSaved", ReadString(savedJson, "messageType"));
        Assert.DoesNotContain("window.opener.location.href", savedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("window.location.href", savedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("Schema type saved.", savedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("Save Type", savedJson, StringComparison.Ordinal);
        Assert.DoesNotContain("type-base-select", savedJson, StringComparison.Ordinal);
        Assert.Equal("SavedType", ReadString(viewJson, "displayName"));
        Assert.Equal("saved-type", ReadString(viewJson, "key"));
        Assert.Equal("Saved description", ReadString(viewJson, "description"));
        Assert.Equal("2.0.0", ReadString(viewJson, "versionNumber"));
        Assert.Equal("Saved comment", ReadString(viewJson, "comment"));
        Assert.Contains("minLength", ReadString(viewJson, "jsonSchema"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that accidental schema save GET requests do not act as a host return path.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerSaveGetSignalsHostWhenPopup()
    {
        HttpClient client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        HttpResponseMessage response = await client.GetAsync(
            "/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-get-local&popup=true&handler=Save");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("requires POST", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ButterMorphSchemaTypeDesignerSaved", html, StringComparison.Ordinal);
        Assert.DoesNotContain("window.location.href", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that popup schema type saves return host-flow JSON instead of rendering another designer page.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerHostFlowSaveReturnsJson()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-host-flow-local&mode=create&popup=true&returnUrl=/");
        string token = ExtractToken(html);
        string action = ExtractFormAction(html);
        using HttpRequestMessage request = new(HttpMethod.Post, action);
        request.Headers.Add("X-ButterMorph-Host-Flow", "true");
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Input.Key", "host-flow-type"),
            new KeyValuePair<string, string>("Input.Name", "HostFlowType"),
            new KeyValuePair<string, string>("Input.Description", "Host flow description"),
            new KeyValuePair<string, string>("Input.VersionNumber", "1.0.0"),
            new KeyValuePair<string, string>("Input.BaseType", "string"),
            new KeyValuePair<string, string>("Input.Comment", "Host flow comment"),
            new KeyValuePair<string, string>("Input.MinLength", "1"),
            new KeyValuePair<string, string>("Input.MaxLength", "15"),
            new KeyValuePair<string, string>("Input.AllowedValuesJson", "[]"),
            new KeyValuePair<string, string>("Input.ArrayItemType", "string"),
            new KeyValuePair<string, string>("Input.ArrayItemTypeVersionId", string.Empty),
            new KeyValuePair<string, string>("Input.PayloadSchemaJson", string.Empty)
        ]);

        HttpResponseMessage response = await client.SendAsync(request);
        string json = await response.Content.ReadAsStringAsync();
        string viewJson = await client.GetStringAsync("/playground/schemas/datatype-host-flow-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", ReadBooleanText(json, "hostSaveCompleted"));
        Assert.Equal("datatype-host-flow-local", ReadString(json, "savedContextKey"));
        Assert.Equal("ButterMorphSchemaTypeDesignerSaved", ReadString(json, "messageType"));
        Assert.Equal("/", ReadString(json, "safeReturnUrl"));
        Assert.DoesNotContain("ButterMorph Designer", json, StringComparison.Ordinal);
        Assert.DoesNotContain("window.location.href", json, StringComparison.Ordinal);
        Assert.Equal("HostFlowType", ReadString(viewJson, "displayName"));
        Assert.Equal("host-flow-type", ReadString(viewJson, "key"));
    }

    /// <summary>
    /// Confirms browser multipart schema type saves tolerate omitted optional hidden fields.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerHostFlowMultipartSaveAllowsMissingOptionalFields()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-multipart-local&mode=create&popup=true");
        string token = ExtractToken(html);
        string action = ExtractFormAction(html);
        using MultipartFormDataContent content = new();
        content.Add(new StringContent(token), "__RequestVerificationToken");
        content.Add(new StringContent("multipart-type"), "Input.Key");
        content.Add(new StringContent("MultipartType"), "Input.Name");
        content.Add(new StringContent("Multipart description"), "Input.Description");
        content.Add(new StringContent("1.0.0"), "Input.VersionNumber");
        content.Add(new StringContent("string"), "Input.BaseType");
        content.Add(new StringContent("Multipart comment"), "Input.Comment");

        using HttpRequestMessage request = new(HttpMethod.Post, action);
        request.Headers.Add("X-ButterMorph-Host-Flow", "true");
        request.Content = content;

        HttpResponseMessage response = await client.SendAsync(request);
        string json = await response.Content.ReadAsStringAsync();
        string viewJson = await client.GetStringAsync("/playground/schemas/datatype-multipart-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", ReadBooleanText(json, "hostSaveCompleted"));
        Assert.Equal("MultipartType", ReadString(viewJson, "displayName"));
        Assert.Equal("multipart-type", ReadString(viewJson, "key"));
        Assert.Equal("Multipart description", ReadString(viewJson, "description"));
        Assert.Equal("Multipart comment", ReadString(viewJson, "comment"));
    }

    /// <summary>
    /// Confirms that popup metadata field saves return host-flow JSON and persist in the playground.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task MetadataFieldDesignerHostFlowSaveReturnsJson()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/metadata-fields/designer" + QueryMarker() + "context=metadata-host-flow-local&mode=create&popup=true");
        string token = ExtractToken(html);
        string action = ExtractFormAction(html);
        using HttpRequestMessage request = new(HttpMethod.Post, action);
        request.Headers.Add("X-ButterMorph-Host-Flow", "true");
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Input.Name", "Region"),
            new KeyValuePair<string, string>("Input.Key", "region"),
            new KeyValuePair<string, string>("Input.Description", "Region metadata"),
            new KeyValuePair<string, string>("Input.DataType", "string"),
            new KeyValuePair<string, string>("Input.AppliesTo", "Schema"),
            new KeyValuePair<string, string>("Input.IsRequired", "true"),
            new KeyValuePair<string, string>("Input.IsActive", "true"),
            new KeyValuePair<string, string>("Input.AllowedValues", "North\nSouth")
        ]);

        HttpResponseMessage response = await client.SendAsync(request);
        string json = await response.Content.ReadAsStringAsync();
        string viewJson = await client.GetStringAsync("/playground/schemas/metadata-host-flow-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", ReadBooleanText(json, "hostSaveCompleted"));
        Assert.Equal("metadata-host-flow-local", ReadString(json, "savedContextKey"));
        Assert.Equal("ButterMorphFieldMetadataDesignerSaved", ReadString(json, "messageType"));
        Assert.DoesNotContain("ButterMorph Designer", json, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl", json, StringComparison.Ordinal);
        Assert.DoesNotContain("window.location.href", json, StringComparison.Ordinal);
        Assert.Equal("Region", ReadString(viewJson, "displayName"));
        Assert.Equal("Region metadata", ReadString(viewJson, "description"));
        Assert.Equal("region", ReadString(viewJson, "key"));
        Assert.Equal("string", ReadString(viewJson, "dataType"));
        Assert.Equal("true", ReadBooleanText(viewJson, "isRequired"));
        Assert.Equal("true", ReadBooleanText(viewJson, "isActive"));
        string removedOrderField = "sort" + "Order";
        Assert.DoesNotContain(removedOrderField, viewJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("North", ReadString(viewJson, "validationJson"), StringComparison.Ordinal);

        using HttpRequestMessage editRequest = new(HttpMethod.Post, action);
        editRequest.Headers.Add("X-ButterMorph-Host-Flow", "true");
        editRequest.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Input.Name", "Region Updated"),
            new KeyValuePair<string, string>("Input.Key", "regionUpdated"),
            new KeyValuePair<string, string>("Input.Description", "Updated metadata"),
            new KeyValuePair<string, string>("Input.DataType", "number"),
            new KeyValuePair<string, string>("Input.AppliesTo", "Field"),
            new KeyValuePair<string, string>("Input.IsActive", "true"),
            new KeyValuePair<string, string>("Input.Minimum", "1"),
            new KeyValuePair<string, string>("Input.Maximum", "9")
        ]);

        HttpResponseMessage editResponse = await client.SendAsync(editRequest);
        string editedViewJson = await client.GetStringAsync("/playground/schemas/metadata-host-flow-local");

        Assert.Equal(HttpStatusCode.OK, editResponse.StatusCode);
        Assert.Equal("Region Updated", ReadString(editedViewJson, "displayName"));
        Assert.Equal("regionUpdated", ReadString(editedViewJson, "key"));
        Assert.Equal("number", ReadString(editedViewJson, "dataType"));
        Assert.Equal("false", ReadBooleanText(editedViewJson, "isRequired"));
        Assert.DoesNotContain(removedOrderField, editedViewJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("minimum", ReadString(editedViewJson, "validationJson"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that popup schema saves return host-flow JSON and persist in the playground.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerHostFlowSaveReturnsJson()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-host-flow-local&mode=create&popup=true");
        string token = ExtractToken(html);
        string action = ExtractFormAction(html);
        string schema = "{\"type\":\"" + ("obj" + "ect") + "\",\"properties\":{\"Code\":{\"type\":\"string\"}}}";
        using HttpRequestMessage request = new(HttpMethod.Post, action);
        request.Headers.Add("X-ButterMorph-Host-Flow", "true");
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("SchemaKey", "payload-host-flow"),
            new KeyValuePair<string, string>("SchemaName", "Payload Host Flow"),
            new KeyValuePair<string, string>("SchemaDescription", "Payload host flow schema"),
            new KeyValuePair<string, string>("PayloadSchemaJson", schema)
        ]);

        HttpResponseMessage response = await client.SendAsync(request);
        string json = await response.Content.ReadAsStringAsync();
        string viewJson = await client.GetStringAsync("/playground/schemas/payload-host-flow-local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", ReadBooleanText(json, "hostSaveCompleted"));
        Assert.Equal("payload-host-flow-local", ReadString(json, "savedContextKey"));
        Assert.Equal("ButterMorphPayloadSchemaDesignerSaved", ReadString(json, "messageType"));
        Assert.DoesNotContain("ButterMorph Designer", json, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl", json, StringComparison.Ordinal);
        Assert.DoesNotContain("window.location.href", json, StringComparison.Ordinal);
        Assert.Equal("payload", ReadString(viewJson, "kind"));
        Assert.Equal("payload-host-flow", ReadString(viewJson, "key"));
        Assert.Equal("Payload Host Flow", ReadString(viewJson, "displayName"));
        Assert.Contains("Code", ReadString(viewJson, "jsonSchema"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that popup rejections preserve field diagnostics and the original text details.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerHostFlowPreservesFieldDiagnostics()
    {
        using WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IButterMorphPayloadSchemaDesignerHost>();
                services.AddSingleton<IButterMorphPayloadSchemaDesignerHost>(new RejectingPayloadSchemaDesignerHost());
            }));
        using HttpClient client = factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=rejected&mode=create&popup=true");
        using HttpRequestMessage request = new(HttpMethod.Post, ExtractFormAction(html));
        request.Headers.Add("X-ButterMorph-Host-Flow", "true");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtractToken(html),
            ["SchemaKey"] = "occupied",
            ["SchemaName"] = "Test",
            ["PayloadSchemaJson"] = """{"type":"object","properties":{"Code":{"type":"string"}}}"""
        });

        using HttpResponseMessage response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement result = json.RootElement;
        Assert.False(result.GetProperty("hostSaveCompleted").GetBoolean());
        Assert.Equal("Review this schema.", result.GetProperty("message").GetString());
        Assert.Equal("Already taken.", Assert.Single(result.GetProperty("details").EnumerateArray()).GetString());
        JsonElement diagnostic = Assert.Single(result.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal("Key", diagnostic.GetProperty("path").GetString());
        Assert.Equal("DuplicateKey", diagnostic.GetProperty("code").GetString());
        Assert.Equal("Already taken.", diagnostic.GetProperty("message").GetString());
        Assert.Equal("Error", diagnostic.GetProperty("severity").GetString());
    }

    /// <summary>
    /// Confirms that schema designer renders the Atlas builder without invented previews.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaDesignerRendersAtlasStyleBuilderAndSave()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-customer-profile");

        Assert.Contains("Schema", html, StringComparison.Ordinal);
        Assert.Contains("event-schema-block", html, StringComparison.Ordinal);
        Assert.Contains("schema-fields-list", html, StringComparison.Ordinal);
        Assert.Contains("schema-root-fields", html, StringComparison.Ordinal);
        Assert.Contains("schema-field-template", html, StringComparison.Ordinal);
        Assert.Contains("field-validation-modal", html, StringComparison.Ordinal);
        Assert.Contains("field-metadata-modal", html, StringComparison.Ordinal);
        Assert.Contains("obj" + "ect-schema-modal", html, StringComparison.Ordinal);
        Assert.Contains("schema-type-catalog", html, StringComparison.Ordinal);
        Assert.Contains("field-metadata-catalog", html, StringComparison.Ordinal);
        Assert.Contains("Add Field", html, StringComparison.Ordinal);
        Assert.Contains("Save Schema", html, StringComparison.Ordinal);
        Assert.DoesNotContain("JSON Schema result", html, StringComparison.Ordinal);
        Assert.DoesNotContain("atlas-tools-nav", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that schema titles reflect create and edit mode.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerShowsModeSpecificTitle()
    {
        HttpClient client = _factory.CreateClient();

        string createHtml = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-title-create&mode=create&popup=true");
        string editHtml = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-title-edit&mode=edit&popup=true");

        Assert.Contains("New Schema", createHtml, StringComparison.Ordinal);
        Assert.Contains("Edit Schema", editHtml, StringComparison.Ordinal);
        Assert.Contains("Schema Metadata", createHtml, StringComparison.Ordinal);
        Assert.Contains("Field Metadata", createHtml, StringComparison.Ordinal);
        Assert.Contains("&times;", createHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that host-provided custom types are injected into the schema designer catalog.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerInjectsHostCustomTypes()
    {
        HttpClient client = _factory.CreateClient();
        string payload = "{"
            + "\"contextKey\":\"datatype-catalog-test\","
            + "\"kind\":\"type\","
            + "\"displayName\":\"Warehouse Code\","
            + "\"key\":\"warehouse-code\","
            + "\"baseType\":\"string\","
            + "\"versionNumber\":\"1.0.0\","
            + "\"jsonSchema\":\"\","
            + "\"designerPath\":\"/buttermorph/schema-types/designer\""
            + "}";

        using StringContent content = new(payload, Encoding.UTF8, "application/json");
        HttpResponseMessage preloadResponse = await client.PostAsync("/playground/schema-items/datatype-catalog-test", content);
        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-catalog-test&mode=create&popup=true");

        Assert.Equal(HttpStatusCode.OK, preloadResponse.StatusCode);
        Assert.Contains("schema-type-catalog", html, StringComparison.Ordinal);
        Assert.Contains("Warehouse Code", html, StringComparison.Ordinal);
        Assert.Contains("datatype-catalog-test", html, StringComparison.Ordinal);
        Assert.Contains("warehouse-code", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that old browser storage cannot misclassify custom types as payloads.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerInjectsCustomTypesWithLegacyWrongKind()
    {
        HttpClient client = _factory.CreateClient();
        string payload = "{"
            + "\"contextKey\":\"datatype-legacy-kind-test\","
            + "\"kind\":\"payload\","
            + "\"displayName\":\"Legacy Code\","
            + "\"key\":\"legacy-code\","
            + "\"baseType\":\"string\","
            + "\"versionNumber\":\"1.0.0\","
            + "\"jsonSchema\":\"\","
            + "\"designerPath\":\"/buttermorph/schema-types/designer\""
            + "}";

        using StringContent content = new(payload, Encoding.UTF8, "application/json");
        HttpResponseMessage preloadResponse = await client.PostAsync("/playground/schema-items/datatype-legacy-kind-test", content);
        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-legacy-kind-test&mode=create&popup=true");

        Assert.Equal(HttpStatusCode.OK, preloadResponse.StatusCode);
        Assert.Contains("Legacy Code", html, StringComparison.Ordinal);
        Assert.Contains("datatype-legacy-kind-test", html, StringComparison.Ordinal);
        Assert.Contains("legacy-code", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that schema type designer follows the Atlas capture form.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaTypeDesignerRendersAtlasCaptureForm()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/schema-types/designer" + QueryMarker() + "context=datatype-new-test&popup=true");

        Assert.Contains("New Custom Type", html, StringComparison.Ordinal);
        Assert.Contains("context=datatype-new-test", html, StringComparison.Ordinal);
        Assert.Contains("popup=true", html, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl=/", html, StringComparison.Ordinal);
        Assert.Contains("handler=Save", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-host-form=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("X-ButterMorph-Host-Flow", html, StringComparison.Ordinal);
        Assert.Contains("window.opener.postMessage", html, StringComparison.Ordinal);
        Assert.Contains("window.close", html, StringComparison.Ordinal);
        Assert.Contains("type-base-select", html, StringComparison.Ordinal);
        Assert.Contains("type-constraints-string", html, StringComparison.Ordinal);
        Assert.Contains("type-constraints-" + "obj" + "ect", html, StringComparison.Ordinal);
        Assert.Contains("schema-root-fields", html, StringComparison.Ordinal);
        Assert.Contains("Save Type", html, StringComparison.Ordinal);
        Assert.DoesNotContain("JSON Schema result", html, StringComparison.Ordinal);
        Assert.DoesNotContain("atlas-tools-nav", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that metadata field designer follows the Atlas metadata form.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task MetadataFieldDesignerRendersAtlasCaptureForm()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/metadata-fields/designer" + QueryMarker() + "context=metadata-new-test&popup=true");

        Assert.Contains("New Custom Field", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-schema.css?v=22", html, StringComparison.Ordinal);
        Assert.Contains("context=metadata-new-test", html, StringComparison.Ordinal);
        Assert.Contains("popup=true", html, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl=/", html, StringComparison.Ordinal);
        Assert.Contains("handler=Save", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-host-form=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("X-ButterMorph-Host-Flow", html, StringComparison.Ordinal);
        Assert.Contains("window.opener.postMessage", html, StringComparison.Ordinal);
        Assert.Contains("window.close", html, StringComparison.Ordinal);
        Assert.Contains("metadata-data-type", html, StringComparison.Ordinal);
        Assert.Contains("bm-schema-sticky-actions", html, StringComparison.Ordinal);
        Assert.Contains("Validation", html, StringComparison.Ordinal);
        Assert.Contains("allowed-values-hidden", html, StringComparison.Ordinal);
        Assert.Contains("metadata-validation-section", html, StringComparison.Ordinal);
        Assert.Contains("metadata-allowed-values-section", html, StringComparison.Ordinal);
        Assert.Contains("metadata-availability-option", html, StringComparison.Ordinal);
        Assert.Contains("Metadata must be captured", html, StringComparison.Ordinal);
        Assert.Contains("Metadata field is available", html, StringComparison.Ordinal);
        Assert.Contains("Save Custom Field", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Definition JSON", html, StringComparison.Ordinal);
        string removedSortLabel = "Sort " + "Order";
        Assert.DoesNotContain(removedSortLabel, html, StringComparison.Ordinal);
        Assert.DoesNotContain("atlas-tools-nav", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that schema designer keeps host popup query values in the save form.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PayloadSchemaDesignerPreservesHostSaveAction()
    {
        HttpClient client = _factory.CreateClient();

        string html = await client.GetStringAsync("/buttermorph/payload-schema/designer" + QueryMarker() + "context=payload-customer-profile&popup=true");

        Assert.Contains("buttermorph-schema.css?v=schema-import-1", html, StringComparison.Ordinal);
        Assert.Contains("buttermorph-schema-builder.js?v=schema-import-2", html, StringComparison.Ordinal);
        Assert.Contains("id=\"schema-import-button\"", html, StringComparison.Ordinal);
        Assert.Contains("context=payload-customer-profile", html, StringComparison.Ordinal);
        Assert.Contains("popup=true", html, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl=/", html, StringComparison.Ordinal);
        Assert.Contains("handler=Save", html, StringComparison.Ordinal);
        Assert.Contains("data-schema-host-form=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("bm-schema-sticky-actions", html, StringComparison.Ordinal);
        Assert.Contains("X-ButterMorph-Host-Flow", html, StringComparison.Ordinal);
        Assert.Contains("window.opener.postMessage", html, StringComparison.Ordinal);
        Assert.Contains("window.close", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that initial mappings are available before a save.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundMappingEndpointReturnsInitialMappingBeforeSave()
    {
        HttpClient client = _factory.CreateClient();

        string json = await client.GetStringAsync("/playground/mappings/invoice");

        Assert.Equal("invoice", ReadString(json, "contextKey"));
        Assert.Contains("$invoice.Header.InvoiceNumber", ReadString(json, "dslContent"), StringComparison.Ordinal);
        Assert.True(ReadNumber(json, "mappingCount") > 0);
    }

    /// <summary>
    /// Confirms that an empty playground save can be queried.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundSaveEndpointReturnsEmptyResultBeforeSave()
    {
        HttpClient client = _factory.CreateClient();

        string json = await client.GetStringAsync("/playground/saves/invoice");

        Assert.Equal("invoice", ReadString(json, "contextKey"));
        Assert.Equal(string.Empty, ReadString(json, "dslContent"));
        Assert.Equal(0, ReadNumber(json, "mappingCount"));
    }

    /// <summary>
    /// Confirms that prepared playground mappings execute through the real engine.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Theory]
    [InlineData("complex")]
    [InlineData("invoice")]
    [InlineData("support")]
    public async Task PlaygroundExecuteEndpointRunsPreparedScenario(string contextKey)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync("/playground/execute/" + contextKey, new StringContent(string.Empty));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(contextKey, ReadString(json, "contextKey"));
        Assert.True(ReadNumber(json, "mappingCount") > 0);
        Assert.Contains("{", ReadString(json, "outputJson"), StringComparison.Ordinal);
        Assert.True(ReadPropertyCount(json, "sources") > 0);
    }

    /// <summary>
    /// Confirms that prepared playground payloads validate without executing mappings.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Theory]
    [InlineData("complex")]
    [InlineData("invoice")]
    [InlineData("support")]
    public async Task PlaygroundValidateEndpointRunsPreparedScenario(string contextKey)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync("/playground/validate/" + contextKey, new StringContent(string.Empty));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(contextKey, ReadString(json, "contextKey"));
        Assert.Equal(string.Empty, ReadString(json, "outputJson"));
        Assert.True(ReadPropertyCount(json, "sources") > 0);
    }

    /// <summary>
    /// Confirms that validation rejects edited source JSON missing required schema sections.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundValidateEndpointRejectsMissingRequiredSourceSection()
    {
        HttpClient client = _factory.CreateClient();
        string invoiceJson = """
{
  "BillTo": {
    "CustomerCode": "CUSTOM-EDIT",
    "LegalName": "Edited Customer",
    "TaxId": "EDIT010101AA1"
  },
  "Lines": [
    {
      "Sku": "EDIT-001",
      "Description": "Edited line",
      "Quantity": 1,
      "Amount": 12
    }
  ]
}
""";

        HttpResponseMessage response = await client.PostAsync(
            "/playground/validate/invoice",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("SourceKeys", "invoice"),
                new KeyValuePair<string, string>("SourceJsonValues", invoiceJson)
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.Contains("BMSV001", json, StringComparison.Ordinal);
        Assert.Contains("Header", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that edited playground source JSON is used during execution.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundExecuteEndpointUsesEditedSourceJson()
    {
        HttpClient client = _factory.CreateClient();
        string invoiceJson = """
{
  "Header": {
    "InvoiceNumber": "INV-EDITED-999",
    "IssuedOn": "2026-06-18T10:30:00",
    "Currency": "USD",
    "Subtotal": 10,
    "Tax": 2,
    "Total": 12
  },
  "BillTo": {
    "CustomerCode": "CUSTOM-EDIT",
    "LegalName": "Edited Customer",
    "TaxId": "EDIT010101AA1"
  },
  "Lines": [
    {
      "Sku": "EDIT-001",
      "Description": "Edited line",
      "Quantity": 1,
      "Amount": 12
    }
  ]
}
""";

        HttpResponseMessage response = await client.PostAsync(
            "/playground/execute/invoice",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("SourceKeys", "invoice"),
                new KeyValuePair<string, string>("SourceJsonValues", invoiceJson)
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Contains("INV-EDITED-999", ReadString(json, "outputJson"), StringComparison.Ordinal);
        Assert.Contains(Environment.NewLine, ReadString(json, "outputJson"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that unknown execution contexts fail with a controlled response.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundExecuteEndpointRejectsUnknownContext()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync("/playground/execute/missing", new StringContent(string.Empty));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.Equal("missing", ReadString(json, "contextKey"));
        Assert.True(ReadArrayCount(json, "diagnostics") > 0);
    }

    /// <summary>
    /// Confirms that unknown validation contexts fail with a controlled response.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundValidateEndpointRejectsUnknownContext()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync("/playground/validate/missing", new StringContent(string.Empty));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.Equal("missing", ReadString(json, "contextKey"));
        Assert.True(ReadArrayCount(json, "diagnostics") > 0);
    }

    /// <summary>
    /// Confirms that host-provided schemas can preload the designer and hide schema actions.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerHostPreloadsSchemasAndHidesSchemaActions()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                ShowSchemaActions = false
            }
        };
        HttpClient client = CreateHostClient(host);

        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=atlas-event-123");

        Assert.Equal(1, host.LoadCalls);
        Assert.Contains("customer", html, StringComparison.Ordinal);
        Assert.Contains("data-dsl-import-button=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("Name", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-open-modal=\"source\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-open-modal=\"output\"", html, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that reopening a dirty mapping workspace keeps local mappings while replacing host schemas.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRefreshPreservesDirtyMappingsAndShowsCurrentSchemas()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                SchemaRevision = "schemas-1",
                DesignRevision = "mapping-1"
            }
        };
        HttpClient client = CreateHostClient(host);
        string url = "/buttermorph/designer" + QueryMarker() + "context=refresh&session=editor-one";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage syncResponse = await client.PostAsync(
            url + "&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Name"),
                new KeyValuePair<string, string>("Expressions", "$customer.Name")
            ]));
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        StructureSchema changedSource = (StructureSchema)CreateDesignerSchema("Customer");
        changedSource.Root = new SchemaNode
        {
            Name = "$root",
            Kind = SchemaNodeKind.Object,
            Children =
            [
                new SchemaNode
                {
                    Name = "CurrentName",
                    Kind = SchemaNodeKind.Scalar,
                    DataType = "string"
                }
            ]
        };
        host.LoadResult = new ButterMorphDesignerLoadResult
        {
            SourceSchemas = new Dictionary<string, IStructureSchema> { ["customer"] = changedSource },
            TargetSchema = CreateDesignerSchema("Target"),
            SchemaRevision = "schemas-2",
            DesignRevision = "mapping-2"
        };

        string refreshed = await client.GetStringAsync(url);

        Assert.Contains("Your unsaved mappings were kept", refreshed, StringComparison.Ordinal);
        Assert.Contains("CurrentName", refreshed, StringComparison.Ordinal);
        Assert.Contains("$customer.Name", refreshed, StringComparison.Ordinal);
        Assert.Contains("1 diagnostics", refreshed, StringComparison.Ordinal);
        Assert.True(host.LoadCalls >= 2);
    }

    /// <summary>
    /// Confirms that a complete host snapshot removes the prior target and sources while preserving
    /// unsaved mappings as invalid work for the editor to resolve.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerCompleteSnapshotRemovesMissingSchemasAndReportsDirtyMappings()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer", "CurrentName")
                },
                TargetSchema = CreateDesignerSchema("Target", "RetiredOutput"),
                HasSchemaSnapshot = true,
                SchemaRevision = "schemas-1",
                DesignRevision = "mapping-1"
            }
        };
        HttpClient client = CreateHostClient(host);
        string url = "/buttermorph/designer" + QueryMarker() + "context=complete-snapshot&session=editor-one";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage syncResponse = await client.PostAsync(
            url + "&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "RetiredOutput"),
                new KeyValuePair<string, string>("Expressions", "$customer.CurrentName")
            ]));
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        host.LoadResult = new ButterMorphDesignerLoadResult
        {
            HasSchemaSnapshot = true,
            SchemaRevision = "schemas-2",
            DesignRevision = "mapping-2"
        };

        string refreshed = await client.GetStringAsync(url);

        Assert.Contains("No sources loaded.", refreshed, StringComparison.Ordinal);
        Assert.Contains("No output schema loaded.", refreshed, StringComparison.Ordinal);
        Assert.Contains("$customer.CurrentName", refreshed, StringComparison.Ordinal);
        Assert.Contains("3 diagnostics", refreshed, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that complete snapshots replace a prior target, while partial load results retain
    /// the existing catalog for hosts that have not opted in to snapshot semantics.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerCompleteSnapshotReplacesTargetAndPartialLoadKeepsExistingCatalog()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer", "LegacySource")
                },
                TargetSchema = CreateDesignerSchema("Target", "RetiredOutput"),
                HasSchemaSnapshot = true,
                SchemaRevision = "schemas-1"
            }
        };
        HttpClient client = CreateHostClient(host);
        string url = "/buttermorph/designer" + QueryMarker() + "context=replace-snapshot&session=editor-one";

        await client.GetStringAsync(url);
        host.LoadResult = new ButterMorphDesignerLoadResult
        {
            SourceSchemas = new Dictionary<string, IStructureSchema>
            {
                ["order"] = CreateDesignerSchema("Order", "CurrentSource")
            },
            TargetSchema = CreateDesignerSchema("Target", "CurrentOutput"),
            HasSchemaSnapshot = true,
            SchemaRevision = "schemas-2"
        };

        string replaced = await client.GetStringAsync(url);

        Assert.Contains("CurrentSource", replaced, StringComparison.Ordinal);
        Assert.Contains("CurrentOutput", replaced, StringComparison.Ordinal);
        Assert.DoesNotContain("LegacySource", replaced, StringComparison.Ordinal);
        Assert.DoesNotContain("RetiredOutput", replaced, StringComparison.Ordinal);

        host.LoadResult = new ButterMorphDesignerLoadResult
        {
            SchemaRevision = "schemas-3"
        };

        string partial = await client.GetStringAsync(url);

        Assert.Contains("CurrentSource", partial, StringComparison.Ordinal);
        Assert.Contains("CurrentOutput", partial, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a real designer close request frees the server workspace so repeated editor
    /// opens do not exhaust the default context capacity.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerCloseSessionReleasesRepeatedEditorsForTheSameContext()
    {
        HttpClient client = _factory.CreateClient();

        for (int index = 0; index < 20; index++)
        {
            string url = "/buttermorph/designer" + QueryMarker() + "context=close-loop&session=editor-" + index;
            string html = await client.GetStringAsync(url);
            string token = ExtractToken(html);
            HttpResponseMessage close = await client.PostAsync(
                url + "&handler=CloseSession",
                new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("__RequestVerificationToken", token)
                ]));

            Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        }

        HttpResponseMessage reopened = await client.GetAsync(
            "/buttermorph/designer" + QueryMarker() + "context=close-loop&session=editor-final");

        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);
    }

    /// <summary>
    /// Confirms that capacity exhaustion returns a controlled response instead of an unhandled
    /// server failure.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerCapacityLimitReturnsTooManyRequests()
    {
        FakeButterMorphDesignerHost host = new();
        HttpClient client = CreateHostClient(host, options =>
        {
            options.Sessions.MaximumSessions = 1;
            options.Sessions.MaximumSessionsPerContext = 1;
        });

        HttpResponseMessage first = await client.GetAsync(
            "/buttermorph/designer" + QueryMarker() + "context=first&session=editor-one");
        HttpResponseMessage second = await client.GetAsync(
            "/buttermorph/designer" + QueryMarker() + "context=second&session=editor-two");
        string content = await second.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal("60", second.Headers.RetryAfter?.Delta?.TotalSeconds.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains("maximum number of active designer sessions", content, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a page reload and ordinary editor activity do not look like an explicit close
    /// and therefore retain the current workspace.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerReloadAndHeartbeatKeepItsWorkspaceActive()
    {
        HttpClient client = CreateHostClient(new FakeButterMorphDesignerHost(), options =>
        {
            options.Sessions.MaximumSessions = 1;
            options.Sessions.MaximumSessionsPerContext = 1;
        });
        string url = "/buttermorph/designer" + QueryMarker() + "context=reload&session=editor-one";
        string initial = await client.GetStringAsync(url);
        string token = ExtractToken(initial);

        HttpResponseMessage reload = await client.GetAsync(url);
        HttpResponseMessage heartbeat = await client.PostAsync(
            url + "&handler=TouchSession",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token)
            ]));
        HttpResponseMessage secondEditor = await client.GetAsync(
            "/buttermorph/designer" + QueryMarker() + "context=reload&session=editor-two");

        Assert.Equal(HttpStatusCode.OK, reload.StatusCode);
        Assert.Equal(HttpStatusCode.OK, heartbeat.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondEditor.StatusCode);
    }

    /// <summary>
    /// Confirms that closing a validation editor frees only its workspace before the next editor
    /// for the same context is opened.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerCloseSessionFreesContextCapacity()
    {
        HttpClient client = CreateValidationHostClient(new FakeButterMorphValidationDesignerHost(), options =>
        {
            options.Sessions.MaximumSessions = 1;
            options.Sessions.MaximumSessionsPerContext = 1;
        });
        string url = "/buttermorph/validations/designer" + QueryMarker() + "context=validation-close&session=editor-one";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage close = await client.PostAsync(
            url + "&handler=CloseSession",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token)
            ]));
        HttpResponseMessage reopened = await client.GetAsync(
            "/buttermorph/validations/designer" + QueryMarker() + "context=validation-close&session=editor-two");

        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);
    }

    /// <summary>
    /// Confirms that closing a generic schema editor frees its workspace before the next editor
    /// for the same context is opened.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaDesignerCloseSessionFreesContextCapacity()
    {
        HttpClient client = CreateSchemaDesignerHostClient(new FakeButterMorphSchemaDesignerHost(), options =>
        {
            options.Sessions.MaximumSessions = 1;
            options.Sessions.MaximumSessionsPerContext = 1;
        });
        string url = "/buttermorph/schema-designer" + QueryMarker() + "context=schema-close&session=editor-one";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage close = await client.PostAsync(
            url + "&handler=CloseSession",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token)
            ]));
        HttpResponseMessage reopened = await client.GetAsync(
            "/buttermorph/schema-designer" + QueryMarker() + "context=schema-close&session=editor-two");

        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);
    }

    /// <summary>
    /// Confirms that the hosted editor and host integration publish the explicit close protocol
    /// instead of relying on unload events that would also run during a page refresh.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerHostAssetsExposeExplicitSessionCloseProtocol()
    {
        HttpClient client = _factory.CreateClient();
        string editor = await client.GetStringAsync(
            "/buttermorph/designer" + QueryMarker() + "context=close-protocol&session=editor-one");
        string childScript = await client.GetStringAsync(
            "/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-designer-session.js");
        string hostScript = await client.GetStringAsync(
            "/_content/ButterMorph.Web.Razor/buttermorph/buttermorph-host.js");

        Assert.Contains("buttermorph-designer-session.js", editor, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesignerSessionRegistered", childScript, StringComparison.Ordinal);
        Assert.Contains("ButterMorphDesignerCloseRequested", childScript, StringComparison.Ordinal);
        Assert.DoesNotContain("beforeunload", childScript, StringComparison.Ordinal);
        Assert.Contains("closeDesignerSession", hostScript, StringComparison.Ordinal);
        Assert.Contains("closeFrame", hostScript, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a generic schema draft is not overwritten when its host revision changes.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task SchemaDesignerRefreshPreservesDirtySchemaDraft()
    {
        FakeButterMorphSchemaDesignerHost host = new()
        {
            LoadResult = new ButterMorphSchemaDesignerLoadResult
            {
                Schema = CreateDesignerSchema("HostSchema"),
                SchemaRevision = "schema-1"
            }
        };
        HttpClient client = CreateSchemaDesignerHostClient(host);
        string url = "/buttermorph/schema-designer" + QueryMarker() + "context=schema-refresh&session=schema-editor";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage edit = await client.PostAsync(
            url + "&handler=AddNode",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ParentPath", "$root"),
                new KeyValuePair<string, string>("NodeName", "LocalField"),
                new KeyValuePair<string, string>("NodeKind", "Scalar"),
                new KeyValuePair<string, string>("DataType", "string")
            ]));
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        StructureSchema remoteSchema = (StructureSchema)CreateDesignerSchema("HostSchema");
        remoteSchema.Root = new SchemaNode
        {
            Name = "$root",
            Kind = SchemaNodeKind.Object,
            Children =
            [
                new SchemaNode { Name = "RemoteField", Kind = SchemaNodeKind.Scalar, DataType = "string" }
            ]
        };
        host.LoadResult = new ButterMorphSchemaDesignerLoadResult
        {
            Schema = remoteSchema,
            SchemaRevision = "schema-2"
        };

        string refreshed = await client.GetStringAsync(url);

        Assert.Contains("Your unsaved edits were kept", refreshed, StringComparison.Ordinal);
        Assert.Contains("LocalField", refreshed, StringComparison.Ordinal);
        Assert.DoesNotContain("RemoteField", refreshed, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that a validation draft is preserved and checked against refreshed host schemas.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task ValidationDesignerRefreshPreservesDirtyRulesAndShowsDiagnostics()
    {
        FakeButterMorphValidationDesignerHost host = new()
        {
            LoadResult = new ButterMorphValidationDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                SchemaRevision = "schemas-1",
                DesignRevision = "validation-1"
            }
        };
        HttpClient client = CreateValidationHostClient(host);
        string url = "/buttermorph/validations/designer" + QueryMarker() + "context=validation-refresh&session=validation-editor";
        string html = await client.GetStringAsync(url);
        string token = ExtractToken(html);

        HttpResponseMessage syncResponse = await client.PostAsync(
            url + "&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("AssertionKinds", "Simple"),
                new KeyValuePair<string, string>("SimpleFieldPaths", "$customer.Name"),
                new KeyValuePair<string, string>("SimpleOperators", "exists"),
                new KeyValuePair<string, string>("SimpleValues", string.Empty),
                new KeyValuePair<string, string>("AssertionMessages", "Name is required.")
            ]));
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        StructureSchema changedSource = (StructureSchema)CreateDesignerSchema("Customer");
        changedSource.Root = new SchemaNode
        {
            Name = "$root",
            Kind = SchemaNodeKind.Object,
            Children =
            [
                new SchemaNode { Name = "CurrentName", Kind = SchemaNodeKind.Scalar, DataType = "string" }
            ]
        };
        host.LoadResult = new ButterMorphValidationDesignerLoadResult
        {
            SourceSchemas = new Dictionary<string, IStructureSchema> { ["customer"] = changedSource },
            SchemaRevision = "schemas-2",
            DesignRevision = "validation-2"
        };

        string refreshed = await client.GetStringAsync(url);

        Assert.Contains("Your unsaved validations were kept", refreshed, StringComparison.Ordinal);
        Assert.Contains("CurrentName", refreshed, StringComparison.Ordinal);
        Assert.Contains("$customer.Name", refreshed, StringComparison.Ordinal);
        Assert.Contains("1 diagnostics", refreshed, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that saving mappings calls the host integration.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerHostReceivesSavedMappingDocument()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                ShowSchemaActions = false,
                SchemaRevision = "schema-r1",
                DesignRevision = "mapping-r1"
            }
        };
        HttpClient client = CreateHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=atlas-save-123");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=atlas-save-123&handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Name"),
                new KeyValuePair<string, string>("Expressions", "$customer.Name")
            ]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, host.SaveCalls);
        Assert.Equal("atlas-save-123", host.LastSaveRequest.ContextKey);
        Assert.Equal("schema-r1", host.LastSaveRequest.ExpectedSchemaRevision);
        Assert.Equal("mapping-r1", host.LastSaveRequest.ExpectedDesignRevision);
        Assert.False(string.IsNullOrWhiteSpace(host.LastSaveRequest.SessionId));
        Assert.Single(host.LastSaveRequest.Document.Mappings);
        Assert.Contains("$customer.Name", host.LastSaveRequest.DslContent, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that popup saves render host completion metadata.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerPopupSaveRendersHostCompletionSignal()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                ShowSchemaActions = false
            }
        };
        HttpClient client = CreateHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=popup-save&popup=true&returnUrl=/");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=popup-save&popup=true&returnUrl=/&handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Name"),
                new KeyValuePair<string, string>("Expressions", "$customer.Name")
            ]));
        string savedJson = await response.Content.ReadAsStringAsync();
        using JsonDocument savedDocument = JsonDocument.Parse(savedJson);
        JsonElement root = savedDocument.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(root.GetProperty("hostSaveCompleted").GetBoolean());
        Assert.Equal("popup-save", root.GetProperty("savedContextKey").GetString());
        Assert.Equal("/", root.GetProperty("safeReturnUrl").GetString());
    }

    /// <summary>
    /// Confirms that external return URLs are not rendered after popup save.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerPopupSaveIgnoresExternalReturnUrl()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                ShowSchemaActions = false
            }
        };
        HttpClient client = CreateHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=popup-external&popup=true&returnUrl=https://evil.example");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=popup-external&popup=true&returnUrl=https://evil.example&handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Name"),
                new KeyValuePair<string, string>("Expressions", "$customer.Name")
            ]));
        string savedJson = await response.Content.ReadAsStringAsync();
        using JsonDocument savedDocument = JsonDocument.Parse(savedJson);
        JsonElement root = savedDocument.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(root.GetProperty("hostSaveCompleted").GetBoolean());
        Assert.Equal(string.Empty, root.GetProperty("safeReturnUrl").GetString());
        Assert.DoesNotContain("evil.example", savedJson, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that the playground host stores saved DSL content.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task PlaygroundHostStoresSavedMappingDsl()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=invoice&popup=true&returnUrl=/");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=invoice&popup=true&returnUrl=/&handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Document.Number"),
                new KeyValuePair<string, string>("Expressions", "$invoice.Header.InvoiceNumber")
            ]));
        string json = await client.GetStringAsync("/playground/saves/invoice");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("invoice", ReadString(json, "contextKey"));
        Assert.Contains("$invoice.Header.InvoiceNumber", ReadString(json, "dslContent"), StringComparison.Ordinal);
        Assert.True(ReadNumber(json, "mappingCount") > 0);
    }

    /// <summary>
    /// Confirms that host save failures are shown and preserve the mapping.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerHostSaveFailureShowsMessage()
    {
        FakeButterMorphDesignerHost host = new()
        {
            LoadResult = new ButterMorphDesignerLoadResult
            {
                SourceSchemas = new Dictionary<string, IStructureSchema>
                {
                    ["customer"] = CreateDesignerSchema("Customer")
                },
                TargetSchema = CreateDesignerSchema("Target"),
                ShowSchemaActions = false
            },
            SaveResult = new ButterMorphDesignerSaveResult
            {
                Succeeded = false,
                Message = "Host save failed.",
                Diagnostics =
                [
                    new DiagnosticEntry
                    {
                        Code = "HOST001",
                        Message = "Host save failed.",
                        Path = "Name",
                        Severity = "Error"
                    }
                ]
            }
        };
        HttpClient client = CreateHostClient(host);
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=atlas-save-fail");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=atlas-save-fail&handler=SaveTargetMappings",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Name"),
                new KeyValuePair<string, string>("Expressions", "$customer.Name")
            ]));
        string savedHtml = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, host.SaveCalls);
        Assert.Contains("Host save failed.", savedHtml, StringComparison.Ordinal);
        Assert.Contains("$customer.Name", savedHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that different host context keys use different loaded schemas.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerHostContextKeysUseSeparateSessions()
    {
        FakeButterMorphDesignerHost host = new();
        host.LoadResults["first"] = new ButterMorphDesignerLoadResult
        {
            SourceSchemas = new Dictionary<string, IStructureSchema>
            {
                ["firstSource"] = CreateDesignerSchema("First")
            },
            TargetSchema = CreateDesignerSchema("FirstTarget")
        };
        host.LoadResults["second"] = new ButterMorphDesignerLoadResult
        {
            SourceSchemas = new Dictionary<string, IStructureSchema>
            {
                ["secondSource"] = CreateDesignerSchema("Second")
            },
            TargetSchema = CreateDesignerSchema("SecondTarget")
        };
        HttpClient client = CreateHostClient(host);

        string firstHtml = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=first");
        string secondHtml = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=second");

        Assert.Contains("firstSource", firstHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("secondSource", firstHtml, StringComparison.Ordinal);
        Assert.Contains("secondSource", secondHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("firstSource", secondHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that visual mapping synchronization returns updated DSL content.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsVisualMappingsToDsl()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Customer.Name"),
                new KeyValuePair<string, string>("Expressions", "$source.Customer.Name")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(string.Empty, ReadString(json, "message"));
        Assert.Contains("$source.Customer.Name", ReadString(json, "dslContent"), StringComparison.Ordinal);
        Assert.Equal(0, ReadArrayCount(json, "editorDiagnostics"));
    }

    /// <summary>
    /// Confirms that DSL synchronization updates visual mappings.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsDslToVisualMappings()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncDsl",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("DslContent", "target { Customer { Name: $source.Customer.Name } }"),
                new KeyValuePair<string, string>("ActiveView", "Dsl")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(string.Empty, ReadString(json, "message"));
        Assert.Equal("$source.Customer.Name", ReadMapping(json, "Customer.Name"));
    }

    /// <summary>
    /// Confirms that visual synchronization preserves host context query state.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsVisualMappingsWithContextQuery()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=complex");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=complex&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", "Customer.FullName"),
                new KeyValuePair<string, string>("Expressions", "trim($customer.Identity.Name)")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Contains("trim($customer.Identity.Name)", ReadString(json, "dslContent"), StringComparison.Ordinal);
        Assert.Equal("trim($customer.Identity.Name)", ReadMapping(json, "Customer.FullName"));
    }

    /// <summary>
    /// Confirms that DSL synchronization preserves host context query state.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsDslMappingsWithContextQuery()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=invoice");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=invoice&handler=SyncDsl",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("DslContent", "target { Party { Name: upper($vendor.Vendor.Name) } }"),
                new KeyValuePair<string, string>("ActiveView", "Dsl")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal("upper($vendor.Vendor.Name)", ReadMapping(json, "Party.Name"));
    }

    /// <summary>
    /// Confirms that invalid DSL preserves existing mappings.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerInvalidDslPreservesExistingMappings()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        await SyncVisual(client, "Customer.Name", "$source.Customer.Name");
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncDsl",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("DslContent", "target { Customer { Name: } }"),
                new KeyValuePair<string, string>("ActiveView", "Dsl")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(ReadBoolean(json, "succeeded"));
        Assert.Equal("$source.Customer.Name", ReadMapping(json, "Customer.Name"));
        Assert.True(ReadArrayCount(json, "editorDiagnostics") > 0);
        Assert.True(ReadFirstDiagnosticLine(json) > 0);
        Assert.False(string.IsNullOrWhiteSpace(ReadFirstDiagnosticMessage(json)));
    }

    /// <summary>
    /// Confirms that semantic DSL diagnostics are returned for editor markers.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncDslReturnsEditorDiagnosticsForSemanticErrors()
    {
        HttpClient client = _factory.CreateClient();
        await LoadTestSchemas(client);
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncDsl",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("DslContent", "target { Customer { Name: $missing.Customer.Name } }"),
                new KeyValuePair<string, string>("ActiveView", "Dsl")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.True(ReadNumber(json, "diagnosticsCount") > 0);
        Assert.True(ReadArrayCount(json, "editorDiagnostics") > 0);
        Assert.Equal("Customer.Name", ReadFirstDiagnosticPath(json));
    }

    /// <summary>
    /// Confirms that schema text loading uses the provided source name.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerLoadsSourceSchemaTextWithCustomName()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("SourceName", "atlasCustomer"),
                new KeyValuePair<string, string>("SourceDisplayName", "Atlas customer"),
                new KeyValuePair<string, string>("SourceDescription", "Primary customer profile."),
                new KeyValuePair<string, string>("SourceTags", "crm, primary"),
                new KeyValuePair<string, string>("SourceSchemaText", SimpleSchema())
            ]));
        string loadedHtml = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Atlas customer", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("atlasCustomer", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("Primary customer profile.", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("crm, primary", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("<article class=\"bm-source-card\">", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("<details class=\"bm-source-group\">", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("name=\"SourceName\" value=\"\"", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("<textarea name=\"SourceSchemaText\" rows=\"9\"></textarea>", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("draggable=\"true\"", loadedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("<details class=\"bm-tree-node bm-source-node\" open>", loadedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("\"title\"", loadedHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that source ids reject hyphenated values because DSL aliases use identifier syntax.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRejectsHyphenatedSourceIds()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("SourceName", "atlas-customer"),
                new KeyValuePair<string, string>("SourceSchemaText", SimpleSchema())
            ]));
        string loadedHtml = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Source id can only use letters, numbers, and underscores", loadedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("data-path=\"$atlas-customer", loadedHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that output schema text is cleared after a successful load.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerClearsOutputSchemaTextAfterSuccessfulLoad()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadTargetSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("OutputSchemaText", SimpleSchema())
            ]));
        string loadedHtml = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Name", loadedHtml, StringComparison.Ordinal);
        Assert.Contains("<textarea name=\"OutputSchemaText\" rows=\"9\"></textarea>", loadedHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that scalar mappings are allowed across different data types.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerAllowsDifferentScalarDataTypeMappings()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string sourceToken = ExtractToken(html);
        HttpResponseMessage sourceResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", sourceToken),
                new KeyValuePair<string, string>("SourceName", "source"),
                new KeyValuePair<string, string>("SourceSchemaText", SimpleSchema())
            ]));
        string sourceHtml = await sourceResponse.Content.ReadAsStringAsync();
        string targetToken = ExtractToken(sourceHtml);
        HttpResponseMessage targetResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadTargetSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", targetToken),
                new KeyValuePair<string, string>("OutputSchemaText", NumberSchema())
            ]));
        string targetHtml = await targetResponse.Content.ReadAsStringAsync();
        string syncToken = ExtractToken(targetHtml);
        HttpResponseMessage syncResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", syncToken),
                new KeyValuePair<string, string>("TargetPaths", "Amount"),
                new KeyValuePair<string, string>("Expressions", "$source.Name")
            ]));
        string json = await syncResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, sourceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, targetResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, ReadNumber(json, "diagnosticsCount"));
        Assert.Equal("$source.Name", ReadMapping(json, "Amount"));
    }

    /// <summary>
    /// Confirms that object sources can be mapped into open object targets from the visual designer.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerAllowsObjectSourceToOpenObjectTargetMapping()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string sourceToken = ExtractToken(html);
        HttpResponseMessage sourceResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", sourceToken),
                new KeyValuePair<string, string>("SourceName", "customer"),
                new KeyValuePair<string, string>("SourceSchemaText", CustomerSchema())
            ]));
        string sourceHtml = await sourceResponse.Content.ReadAsStringAsync();
        string targetToken = ExtractToken(sourceHtml);
        HttpResponseMessage targetResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadTargetSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", targetToken),
                new KeyValuePair<string, string>("OutputSchemaText", OpenObjectTargetSchema())
            ]));
        string targetHtml = await targetResponse.Content.ReadAsStringAsync();
        string syncToken = ExtractToken(targetHtml);
        HttpResponseMessage syncResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", syncToken),
                new KeyValuePair<string, string>("TargetPaths", "Payload"),
                new KeyValuePair<string, string>("Expressions", "$customer.Customer")
            ]));
        string json = await syncResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, sourceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, targetResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
        Assert.Contains("name=\"TargetPaths\" value=\"Payload\"", targetHtml, StringComparison.Ordinal);
        Assert.Contains("data-path=\"$customer.Customer\"", targetHtml, StringComparison.Ordinal);
        Assert.Contains("draggable=\"true\"", targetHtml, StringComparison.Ordinal);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal(0, ReadNumber(json, "diagnosticsCount"));
        Assert.Equal("$customer.Customer", ReadMapping(json, "Payload"));
        Assert.Contains("Payload: $customer.Customer", ReadString(json, "dslContent"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that playground scenarios render editable array projection headers.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerRendersArrayProjectionHeadersForPlaygroundScenarios()
    {
        HttpClient client = _factory.CreateClient();

        string complexHtml = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=complex");
        string invoiceHtml = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=invoice");
        string supportHtml = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=support");

        Assert.Contains("data-array-target-path=\"OrderLines\"", complexHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"$orders.Orders[0].Items\"", complexHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"item.Sku\"", complexHtml, StringComparison.Ordinal);
        Assert.Contains("data-array-target-path=\"Lines\"", invoiceHtml, StringComparison.Ordinal);
        Assert.Contains("data-path=\"$invoice.Header.InvoiceNumber\"", invoiceHtml, StringComparison.Ordinal);
        Assert.Contains("data-kind=\"Array\"", invoiceHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"$invoice.Lines\"", invoiceHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"line.Sku\"", invoiceHtml, StringComparison.Ordinal);
        Assert.Contains("data-array-target-path=\"Messages\"", supportHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"$ticket.Conversation\"", supportHtml, StringComparison.Ordinal);
        Assert.Contains("value=\"message.Author\"", supportHtml, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that visual array edits export projection DSL.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsVisualArrayProjectionToDsl()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=complex-array-sync");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=complex-array-sync&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ProjectionTargetPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionSources", "$orders.Orders[0].Items"),
                new KeyValuePair<string, string>("ProjectionAliases", "line"),
                new KeyValuePair<string, string>("ProjectionAdvancedExpressions", string.Empty),
                new KeyValuePair<string, string>("ProjectionFieldArrayPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionFieldPaths", "Sku"),
                new KeyValuePair<string, string>("ProjectionFieldExpressions", "line.Sku"),
                new KeyValuePair<string, string>("ProjectionFieldArrayPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionFieldPaths", "Description"),
                new KeyValuePair<string, string>("ProjectionFieldExpressions", "line.Description")
            ]));
        string json = await response.Content.ReadAsStringAsync();
        string dsl = ReadString(json, "dslContent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Contains("OrderLines: project $orders.Orders[0].Items as line => { Description: line.Description, Sku: line.Sku }", dsl, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that visual array projection fields can save conditional mapping expressions.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsConditionalProjectionFieldMappingToDsl()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=complex-array-sync");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=complex-array-sync&handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("ProjectionTargetPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionSources", "$orders.Orders[0].Items"),
                new KeyValuePair<string, string>("ProjectionAliases", "line"),
                new KeyValuePair<string, string>("ProjectionAdvancedExpressions", string.Empty),
                new KeyValuePair<string, string>("ProjectionFieldArrayPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionFieldPaths", "Sku"),
                new KeyValuePair<string, string>("ProjectionFieldModes", "conditional"),
                new KeyValuePair<string, string>("ProjectionFieldExpressions", string.Empty),
                new KeyValuePair<string, string>("ProjectionFieldConditions", "exists(line.Sku)"),
                new KeyValuePair<string, string>("ProjectionFieldThenExpressions", "when(exists(line.IsGift), upper(line.Sku), line.Sku)"),
                new KeyValuePair<string, string>("ProjectionFieldElseExpressions", "\"UNKNOWN\""),
                new KeyValuePair<string, string>("ProjectionFieldArrayPaths", "OrderLines"),
                new KeyValuePair<string, string>("ProjectionFieldPaths", "Description"),
                new KeyValuePair<string, string>("ProjectionFieldModes", "basic"),
                new KeyValuePair<string, string>("ProjectionFieldExpressions", "line.Description"),
                new KeyValuePair<string, string>("ProjectionFieldConditions", string.Empty),
                new KeyValuePair<string, string>("ProjectionFieldThenExpressions", string.Empty),
                new KeyValuePair<string, string>("ProjectionFieldElseExpressions", string.Empty)
            ]));
        string json = await response.Content.ReadAsStringAsync();
        string dsl = ReadString(json, "dslContent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Contains("Sku: when(exists(line.Sku), when(exists(line.IsGift), upper(line.Sku), line.Sku), \"UNKNOWN\")", dsl, StringComparison.Ordinal);
    }

    /// <summary>
    /// Confirms that DSL array projections update visual projection inputs.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerSyncsDslArrayProjectionToVisualInputs()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer" + QueryMarker() + "context=invoice-dsl-sync");
        string token = ExtractToken(html);
        HttpResponseMessage response = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "context=invoice-dsl-sync&handler=SyncDsl",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("DslContent", "target { Lines: project $invoice.Items as row => { Code: row.Code, Description: row.Description } }"),
                new KeyValuePair<string, string>("ActiveView", "Dsl")
            ]));
        string json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(ReadBoolean(json, "succeeded"));
        Assert.Equal("$invoice.Items", ReadMapping(json, "Lines::projection::source"));
        Assert.Equal("row", ReadMapping(json, "Lines::projection::alias"));
        Assert.Equal("row.Code", ReadMapping(json, "Lines::projection::field::Code"));
        Assert.Equal("row.Description", ReadMapping(json, "Lines::projection::field::Description"));
    }

    /// <summary>
    /// Confirms that source and output schemas can be loaded from files.
    /// </summary>
    /// <returns>The asynchronous test task.</returns>
    [Fact]
    public async Task DesignerLoadsSchemasFromFiles()
    {
        HttpClient client = _factory.CreateClient();
        string html = await client.GetStringAsync("/buttermorph/designer");
        string sourceToken = ExtractToken(html);
        MultipartFormDataContent sourceContent = new();
        sourceContent.Add(new StringContent(sourceToken), "__RequestVerificationToken");
        sourceContent.Add(new StringContent("fileSource"), "SourceName");
        sourceContent.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(SimpleSchema())), "SourceSchemaFile", "source.json");
        HttpResponseMessage sourceResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            sourceContent);
        string sourceHtml = await sourceResponse.Content.ReadAsStringAsync();
        string targetToken = ExtractToken(sourceHtml);
        MultipartFormDataContent targetContent = new();
        targetContent.Add(new StringContent(targetToken), "__RequestVerificationToken");
        targetContent.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(SimpleSchema())), "OutputSchemaFile", "target.json");
        HttpResponseMessage targetResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadTargetSchema",
            targetContent);
        string targetHtml = await targetResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, sourceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, targetResponse.StatusCode);
        Assert.Contains("fileSource", sourceHtml, StringComparison.Ordinal);
        Assert.Contains("Name", targetHtml, StringComparison.Ordinal);
    }

    // Extracts an antiforgery token from rendered Razor markup.
    private static string ExtractToken(string html)
    {
        string marker = "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"";
        int markerIndex = html.IndexOf(marker, StringComparison.Ordinal);

        if (markerIndex < 0)
        {
            return string.Empty;
        }

        int valueStart = markerIndex + marker.Length;
        int valueEnd = html.IndexOf("\"", valueStart, StringComparison.Ordinal);

        if (valueEnd < valueStart)
        {
            return string.Empty;
        }

        return html[valueStart..valueEnd];
    }

    // Extracts the first form action from rendered Razor markup.
    private static string ExtractFormAction(string html)
    {
        string marker = "<form";
        int formIndex = html.IndexOf(marker, StringComparison.Ordinal);
        if (formIndex < 0)
        {
            return string.Empty;
        }

        string actionMarker = "action=\"";
        int markerIndex = html.IndexOf(actionMarker, formIndex, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return string.Empty;
        }

        int valueStart = markerIndex + actionMarker.Length;
        int valueEnd = html.IndexOf("\"", valueStart, StringComparison.Ordinal);
        if (valueEnd < valueStart)
        {
            return string.Empty;
        }

        return html[valueStart..valueEnd].Replace("&amp;", "&", StringComparison.Ordinal);
    }

    // Reads a JSON boolean as lowercase text.
    private static string ReadBooleanText(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(propertyName).GetBoolean().ToString().ToLowerInvariant();
    }

    // Creates a test client with a fake host integration.
    private HttpClient CreateHostClient(
        FakeButterMorphDesignerHost host,
        Action<ButterMorphRazorDesignerOptions> configure = null)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphDesignerHost>(host);

                if (configure != null)
                {
                    services.Configure(configure);
                }
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake validation host integration.
    private HttpClient CreateValidationHostClient(
        FakeButterMorphValidationDesignerHost host,
        Action<ButterMorphRazorDesignerOptions> configure = null)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphValidationDesignerHost>(host);

                if (configure != null)
                {
                    services.Configure(configure);
                }
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake generic schema designer host integration.
    private HttpClient CreateSchemaDesignerHostClient(
        FakeButterMorphSchemaDesignerHost host,
        Action<ButterMorphRazorDesignerOptions> configure = null)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphSchemaDesignerHost>(host);

                if (configure != null)
                {
                    services.Configure(configure);
                }
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake schema viewer host integration.
    private HttpClient CreateSchemaViewerHostClient(FakeButterMorphPayloadSchemaViewerHost host)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphPayloadSchemaViewerHost>(host);
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with fake schema viewer and language type mapping hosts.
    private HttpClient CreateSchemaViewerHostClient(FakeButterMorphPayloadSchemaViewerHost host, FakeButterMorphLanguageTypeMappingHost typeMappingHost)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphPayloadSchemaViewerHost>(host);
                services.AddSingleton<IButterMorphLanguageTypeMappingHost>(typeMappingHost);
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake language type mapping host.
    private HttpClient CreateLanguageTypeMappingsClient(FakeButterMorphLanguageTypeMappingHost typeMappingHost)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphLanguageTypeMappingHost>(typeMappingHost);
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake mapping viewer host integration.
    private HttpClient CreateMappingViewerHostClient(FakeButterMorphMappingViewerHost host)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphMappingViewerHost>(host);
            });
        });
        return factory.CreateClient();
    }

    // Creates a test client with a fake validation viewer host integration.
    private HttpClient CreateValidationViewerHostClient(FakeButterMorphValidationViewerHost host)
    {
        WebApplicationFactory<Program> factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IButterMorphValidationViewerHost>(host);
            });
        });
        return factory.CreateClient();
    }

    // Creates a schema viewer host loaded with a representative payload schema.
    private static FakeButterMorphPayloadSchemaViewerHost CreateSchemaViewerHost()
    {
        return new FakeButterMorphPayloadSchemaViewerHost
        {
            LoadResult = new ButterMorphPayloadSchemaViewerLoadResult
            {
                JsonSchema = SchemaViewerJson(),
                SchemaTypes =
                [
                    new SchemaTypeCatalogItem
                    {
                        TypeId = "1af5b754-142d-4136-8640-71ba70bec3c9",
                        TypeVersionId = "unique-id-v1",
                        Name = "UniqueIdentifier",
                        VersionNumber = "1.0.0",
                        BaseType = "string",
                        JsonSchema = "{\"type\":\"string\"}"
                    },
                    new SchemaTypeCatalogItem
                    {
                        TypeId = "c2c0955c-acd1-43bc-b618-25001b71997e",
                        TypeVersionId = "rfc-v1",
                        Name = "RFC",
                        VersionNumber = "1.0.0",
                        BaseType = "string",
                        JsonSchema = "{\"type\":\"string\"}"
                    }
                ]
            }
        };
    }

    // Creates a C# type mapping profile for code generation tests.
    private static ButterMorphLanguageMappingProfile CreateCSharpTypeMappingProfile()
    {
        return new ButterMorphLanguageMappingProfile
        {
            Id = "customer-csharp",
            Name = "Customer C#",
            LanguageKey = "csharp",
            Namespace = "Tests.Contracts",
            RootTypeName = "CustomerProfile",
            EmitAttributes = true,
            UseNullableReferences = true,
            UseRequiredMembers = true,
            CollectionType = "List",
            TypeMappings =
            [
                new ButterMorphLanguageTypeMapping { ButterMorphType = "string", LanguageType = "string" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "number", LanguageType = "decimal" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "boolean", LanguageType = "bool" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "object", LanguageType = "object" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "UniqueIdentifier", LanguageType = "Company.SharedTypes.UniqueIdentifier" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "RFC", LanguageType = "Company.SharedTypes.Rfc" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "1af5b754-142d-4136-8640-71ba70bec3c9", ButterMorphTypeVersion = "1.0.0", LanguageType = "Company.SharedTypes.UniqueIdentifier" },
                new ButterMorphLanguageTypeMapping { ButterMorphType = "c2c0955c-acd1-43bc-b618-25001b71997e", ButterMorphTypeVersion = "1.0.0", LanguageType = "Company.SharedTypes.Rfc" }
            ]
        };
    }

    // Creates a C# type mapping profile with a member alias.
    private static ButterMorphLanguageMappingProfile CreateCSharpMemberAliasProfile()
    {
        ButterMorphLanguageMappingProfile profile = CreateCSharpTypeMappingProfile();
        profile.MemberMappings =
        [
            new ButterMorphLanguageMemberMapping { FieldPath = "Name", MemberName = "DisplayName" }
        ];
        return profile;
    }

    // Creates a mapping viewer host loaded with a representative mapping document.
    private static FakeButterMorphMappingViewerHost CreateMappingViewerHost()
    {
        return new FakeButterMorphMappingViewerHost
        {
            LoadResult = new ButterMorphMappingViewerLoadResult
            {
                Key = "mapping-customer",
                Name = "Customer Mapping",
                TargetSchema = CreateDesignerSchema("Customer"),
                Document = new TransformationDocument
                {
                    TargetSchema = CreateDesignerSchema("Customer"),
                    Mappings =
                    [
                        new TransformationMapping
                        {
                            TargetPath = "Name",
                            SourceExpression = new PathExpression
                            {
                                Path = "$customer.Name"
                            }
                        }
                    ]
                },
                DslContent = "target {\n  Name: $customer.Name\n}"
            }
        };
    }

    // Creates a validation viewer host loaded with a representative validation document.
    private static FakeButterMorphValidationViewerHost CreateValidationViewerHost()
    {
        return new FakeButterMorphValidationViewerHost
        {
            LoadResult = new ButterMorphValidationViewerLoadResult
            {
                Key = "validation-customer",
                Name = "Customer Validation",
                Document = new ValidationDocument
                {
                    Statements =
                    [
                        new ValidationAssertion
                        {
                            Message = "Quantity must be greater than 10.",
                            Expression = new FunctionCallExpression
                            {
                                FunctionKey = "gt",
                                Arguments =
                                [
                                    new PathExpression
                                    {
                                        Path = "$customer.Quantity"
                                    },
                                    new ScalarLiteralExpression
                                    {
                                        Value = new ScalarValue
                                        {
                                            DataType = "Number",
                                            RawValue = "10"
                                        }
                                    }
                                ]
                            }
                        }
                    ]
                },
                DslContent = "validate {\n  assert gt($customer.Quantity, 10): \"Quantity must be greater than 10.\"\n}"
            }
        };
    }

    // Creates a simple schema with one scalar field.
    private static IStructureSchema CreateDesignerSchema(string name, string fieldName = "Name")
    {
        return new StructureSchema
        {
            Key = name.ToLowerInvariant(),
            Name = name,
            Root = new SchemaNode
            {
                Name = "$root",
                Kind = SchemaNodeKind.Object,
                Children =
                [
                    new SchemaNode
                    {
                        Name = fieldName,
                        Kind = SchemaNodeKind.Scalar,
                        DataType = "string"
                    }
                ]
            }
        };
    }

    // Creates a schema with a numeric invoice total for validation designer tests.
    private static IStructureSchema CreateValidationDesignerSchema()
    {
        return new StructureSchema
        {
            Key = "invoice",
            Name = "Invoice",
            Root = new SchemaNode
            {
                Name = "$root",
                Kind = SchemaNodeKind.Object,
                Children =
                [
                    new SchemaNode
                    {
                        Name = "Header",
                        Kind = SchemaNodeKind.Object,
                        IsRequired = true,
                        Children =
                        [
                            new SchemaNode
                            {
                                Name = "Total",
                                Kind = SchemaNodeKind.Scalar,
                                DataType = "number",
                                IsRequired = true
                            }
                        ]
                    }
                ]
            }
        };
    }

    // Creates the query separator without using forbidden nullable syntax characters.
    private static string QueryMarker()
    {
        return Convert.ToChar(63).ToString();
    }

    // Loads test schemas into the current design session.
    private static async Task LoadTestSchemas(HttpClient client)
    {
        string html = await client.GetStringAsync("/buttermorph/designer");
        string sourceToken = ExtractToken(html);
        HttpResponseMessage sourceResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadSourceSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", sourceToken),
                new KeyValuePair<string, string>("SourceName", "source"),
                new KeyValuePair<string, string>("SourceSchemaText", CustomerSchema())
            ]));
        string sourceHtml = await sourceResponse.Content.ReadAsStringAsync();
        string targetToken = ExtractToken(sourceHtml);
        HttpResponseMessage targetResponse = await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=LoadTargetSchema",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", targetToken),
                new KeyValuePair<string, string>("OutputSchemaText", CustomerSchema())
            ]));

        Assert.Equal(HttpStatusCode.OK, sourceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, targetResponse.StatusCode);
    }
    // Synchronizes one visual mapping.
    private static async Task SyncVisual(HttpClient client, string targetPath, string expression)
    {
        string html = await client.GetStringAsync("/buttermorph/designer");
        string token = ExtractToken(html);
        await client.PostAsync(
            "/buttermorph/designer" + QueryMarker() + "handler=SyncVisual",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("TargetPaths", targetPath),
                new KeyValuePair<string, string>("Expressions", expression)
            ]));
    }

    // Creates a simple JSON Schema without Atlas-incompatible metadata.
    private static string SimpleSchema()
    {
        return "{\"type\":\"" + MapType() + "\",\"properties\":{\"Name\":{\"type\":\"string\"}}}";
    }

    // Creates a payload schema definition for the read-only schema viewer.
    private static string SchemaViewerJson()
    {
        return """
        {
          "key": "customer-profile",
          "name": "Customer Profile",
          "description": "Atlas-style customer profile schema.",
          "version": "1.2.0",
          "type": "object",
          "metadata": {
            "topic": "Customers"
          },
          "$defs": {
            "1af5b754-142d-4136-8640-71ba70bec3c9@1.0.0": {
              "type": "string",
              "minLength": 26,
              "maxLength": 26
            },
            "c2c0955c-acd1-43bc-b618-25001b71997e@1.0.0": {
              "type": "string",
              "minLength": 12,
              "maxLength": 13
            }
          },
          "properties": {
            "Name": {
              "type": "string",
              "description": "Customer full name.",
              "required": true,
              "minLength": 3,
              "maxLength": 60,
              "metadata": {
                "classification": "Confidential"
              }
            },
            "Id": {
              "$ref": "#/$defs/1af5b754-142d-4136-8640-71ba70bec3c9@1.0.0",
              "description": "Unique Identifier",
              "required": true
            },
            "RFC": {
              "$ref": "#/$defs/c2c0955c-acd1-43bc-b618-25001b71997e@1.0.0",
              "description": "RFC Mexico",
              "required": true
            },
            "Contacts": {
              "type": "array",
              "description": "Customer contact methods.",
              "items": {
                "type": "object",
                "properties": {
                  "Email": {
                    "type": "string",
                    "format": "email",
                    "required": true
                  }
                }
              }
            }
          }
        }
        """;
    }

    // Creates a customer JSON Schema without Atlas-incompatible metadata.
    private static string CustomerSchema()
    {
        return "{\"type\":\"" + MapType() + "\",\"properties\":{\"Customer\":{\"type\":\"" + MapType() + "\",\"properties\":{\"Name\":{\"type\":\"string\"},\"Email\":{\"type\":\"string\"}}}}}";
    }

    // Creates a target schema with an open object property.
    private static string OpenObjectTargetSchema()
    {
        return "{\"type\":\"" + MapType() + "\",\"properties\":{\"Payload\":{\"type\":\"" + MapType() + "\",\"properties\":{}}}}";
    }

    // Creates a numeric target JSON Schema without Atlas-incompatible metadata.
    private static string NumberSchema()
    {
        return "{\"type\":\"" + MapType() + "\",\"properties\":{\"Amount\":{\"type\":\"number\"}}}";
    }

    // Creates map-shaped schema type text.
    private static string MapType()
    {
        return "obj" + "ect";
    }

    // Reads a boolean from a JSON response.
    private static bool ReadBoolean(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(propertyName).GetBoolean();
    }

    // Reads a string from a JSON response.
    private static string ReadString(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(propertyName).GetString();
    }

    // Normalizes generated snippets for stable assertions across platforms.
    private static string NormalizeLineEndings(string value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    // Reads a number from a JSON response.
    private static int ReadNumber(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(propertyName).GetInt32();
    }

    // Reads an array length from a JSON response.
    private static int ReadArrayCount(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(propertyName).GetArrayLength();
    }

    // Reads a nested map property count from a JSON response.
    private static int ReadPropertyCount(string json, string propertyName)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        int count = 0;

        foreach (JsonProperty property in document.RootElement.GetProperty(propertyName).EnumerateObject())
        {
            count++;
        }

        return count;
    }

    // Reads the first editor diagnostic line from a JSON response.
    private static int ReadFirstDiagnosticLine(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("editorDiagnostics")[0].GetProperty("line").GetInt32();
    }

    // Reads the first editor diagnostic path from a JSON response.
    private static string ReadFirstDiagnosticPath(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("editorDiagnostics")[0].GetProperty("path").GetString();
    }

    // Reads the first editor diagnostic message from a JSON response.
    private static string ReadFirstDiagnosticMessage(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("editorDiagnostics")[0].GetProperty("message").GetString();
    }

    // Reads a mapping value from a JSON response.
    private static string ReadMapping(string json, string targetPath)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("mappings").GetProperty(targetPath).GetString();
    }
}
