namespace ButterMorph.UnitTests;

using System.Text.Json;
using ButterMorph.SchemaDesign;

/// <summary>
/// Verifies numeric JSON Schema length constraints at the metadata host boundary.
/// </summary>
public sealed class MetadataLengthConstraintTests
{
    /// <summary>
    /// Confirms form text becomes numeric JSON in both the preview and host definition.
    /// </summary>
    [Theory]
    [InlineData("0", "0", 0, 0)]
    [InlineData("2", "12", 2, 12)]
    [InlineData(" 3 ", "2147483647", 3, int.MaxValue)]
    public void MetadataLengthsAreNumbersAcrossSerialization(string minimum, string maximum, int expectedMinimum, int expectedMaximum)
    {
        FieldMetadataDefinitionBuilder builder = new();
        FieldMetadataDesignResult result = builder.Build(new FieldMetadataDesignInput
        {
            Name = "Customer code",
            Key = "customer-code",
            DataType = "string",
            MinLength = minimum,
            MaxLength = maximum,
            Pattern = "00123"
        });

        Assert.True(result.Succeeded);
        using JsonDocument preview = JsonDocument.Parse(result.ValidationJson);
        Assert.Equal(JsonValueKind.Number, preview.RootElement.GetProperty("minLength").ValueKind);
        Assert.Equal(expectedMinimum, preview.RootElement.GetProperty("minLength").GetInt32());
        Assert.Equal(expectedMaximum, preview.RootElement.GetProperty("maxLength").GetInt32());
        Assert.Equal("00123", preview.RootElement.GetProperty("pattern").GetString());

        string persisted = JsonSerializer.Serialize(result.Definition, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using JsonDocument host = JsonDocument.Parse(persisted);
        JsonElement validation = host.RootElement.GetProperty("validation");
        Assert.Equal(JsonValueKind.Number, validation.GetProperty("minLength").ValueKind);
        Assert.Equal(expectedMinimum, validation.GetProperty("minLength").GetInt32());
        Assert.Equal(expectedMaximum, validation.GetProperty("maxLength").GetInt32());

        FieldMetadataDesignInput hydrated = new FieldMetadataDefinitionHydrator().Hydrate(result.Definition);
        Assert.Equal(expectedMinimum.ToString(System.Globalization.CultureInfo.InvariantCulture), hydrated.MinLength);
        Assert.Equal(expectedMaximum.ToString(System.Globalization.CultureInfo.InvariantCulture), hydrated.MaxLength);
    }
    /// <summary>
    /// Rejects invalid text lengths before exposing a host definition.
    /// </summary>
    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("not-a-length")]
    [InlineData("2147483648")]
    public void InvalidLengthsProduceDiagnostics(string value)
    {
        FieldMetadataDesignResult result = new FieldMetadataDefinitionBuilder().Build(new FieldMetadataDesignInput
        {
            Name = "Customer code",
            Key = "customer-code",
            DataType = "string",
            MinLength = value,
            MaxLength = value
        });

        Assert.False(result.Succeeded);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "BMSD209" && diagnostic.Path == "MinLength");
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "BMSD210" && diagnostic.Path == "MaxLength");
        Assert.Null(result.Definition.Validation);
    }

    /// <summary>
    /// Keeps optional empty lengths absent rather than turning them into zero.
    /// </summary>
    [Fact]
    public void EmptyLengthsAreOmitted()
    {
        FieldMetadataDesignResult result = new FieldMetadataDefinitionBuilder().Build(new FieldMetadataDesignInput
        {
            Name = "Customer code",
            Key = "customer-code",
            DataType = "string",
            MinLength = " ",
            MaxLength = "",
            Pattern = "00123"
        });

        Assert.True(result.Succeeded);
        using JsonDocument preview = JsonDocument.Parse(result.ValidationJson);
        Assert.False(preview.RootElement.TryGetProperty("minLength", out _));
        Assert.False(preview.RootElement.TryGetProperty("maxLength", out _));
        Assert.Equal("00123", preview.RootElement.GetProperty("pattern").GetString());
        Assert.Single(result.Definition.Validation);
    }
}
