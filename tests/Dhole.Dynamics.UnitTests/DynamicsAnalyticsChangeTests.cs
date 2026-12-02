using System.Text.Json;
using Dhole.Dynamics.Api;
using Xunit;

namespace Dhole.Dynamics.UnitTests;

public sealed class DynamicsAnalyticsChangeTests
{
    [Fact]
    public void ConnectionHintIsMinimalAndDoesNotExposeDataverseRecords()
    {
        var id=Guid.NewGuid();
        var connection=Guid.NewGuid();
        var json=DynamicsAnalyticsChange.Serialize(id,connection,DateTimeOffset.UtcNow);
        using var doc=JsonDocument.Parse(json);
        Assert.Equal(id,doc.RootElement.GetProperty("eventId").GetGuid());
        Assert.Equal(connection,doc.RootElement.GetProperty("recordId").GetGuid());
        Assert.Equal("sync-connection",doc.RootElement.GetProperty("entityKind").GetString());
        Assert.Equal("updated",doc.RootElement.GetProperty("action").GetString());
        Assert.Equal(new[]{"action","entityKind","eventId","eventName","occurredAtUtc","recordId","schemaVersion","sourceService"},
            doc.RootElement.EnumerateObject().Select(p=>p.Name).OrderBy(p=>p,StringComparer.Ordinal).ToArray());
        Assert.True(DynamicsAnalyticsChange.IsAnalyticsPayload(json));
        Assert.False(DynamicsAnalyticsChange.IsAnalyticsPayload(DynamicsRealtimeJobEvent.Serialize(id,connection,1,DateTimeOffset.UtcNow,"test")));
        Assert.False(DynamicsAnalyticsChange.IsEnabled(null));
    }
}
