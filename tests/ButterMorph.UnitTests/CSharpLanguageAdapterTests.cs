using ButterMorph.Language.CSharp;
using ButterMorph.SchemaDesign;

namespace ButterMorph.UnitTests;

/// <summary>
/// Verifies the C# adapter's generated type mappings.
/// </summary>
public sealed class CSharpLanguageAdapterTests
{
    /// <summary>
    /// Verifies an integer schema field generates an int property with the default profile.
    /// </summary>
    [Fact]
    public void GenerateCode_MapsIntegerToIntByDefault()
    {
        const string schema = """
            {"name":"Person","type":"object","properties":{"age":{"type":"integer","required":true}}}
            """;
        PayloadSchemaDefinition definition = new() { Name = "Person" };
        CSharpLanguageAdapter adapter = new();

        var result = adapter.GenerateCode(definition, schema, adapter.CreateDefaultProfile(definition, schema));

        Assert.True(result.Succeeded, string.Join("; ", result.Diagnostics));
        Assert.Contains("int Age", result.Code, StringComparison.Ordinal);
    }
}
