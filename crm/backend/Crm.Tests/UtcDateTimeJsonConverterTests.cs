using System.Text.Json;
using Crm.Api.Common;
using Xunit;

namespace Crm.Tests;

public sealed class UtcDateTimeJsonConverterTests
{
    [Fact]
    public void UnspecifiedDateTimeIsSerializedAsUtcAndRoundTrips()
    {
        var value = new DateTime(2026, 12, 6, 16, 22, 0, DateTimeKind.Unspecified);
        var options = new JsonSerializerOptions();
        options.Converters.Add(new UtcDateTimeJsonConverter());

        var json = JsonSerializer.Serialize(value, options);
        var restored = JsonSerializer.Deserialize<DateTime>(json, options);

        Assert.EndsWith("Z\"", json);
        Assert.Equal(DateTimeKind.Utc, restored.Kind);
        Assert.Equal(value.Ticks, restored.Ticks);
    }
}
