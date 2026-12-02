using System.Text.Json;
using Npgsql;

namespace Dhole.Dynamics.Api;

/// <summary>Connection-level hint to reconcile explicitly authorized sync feeds, never a Dataverse record.</summary>
public static class DynamicsAnalyticsChange
{
    public const string EventName = "dynamics.analytics.record.changed.v1";
    public const string Stream = "dhole.analytics.ingestion.events";
    public static bool IsEnabled(IConfiguration? flags) =>
        DynamicsRealtimeJobEvent.IsEnabled(flags) &&
        flags?.GetValue<bool>("Analytics:ChangeProducer:Enabled") == true;

    public static string Serialize(Guid eventId,Guid connectionId,DateTimeOffset at)
    {
        if(eventId==Guid.Empty || connectionId==Guid.Empty || at==default || at.Offset!=TimeSpan.Zero)
            throw new ArgumentException("Invalid Dynamics change hint.");
        return JsonSerializer.Serialize(new { eventId, sourceService="DholeDynamicsConnectorService",
            eventName=EventName,schemaVersion=1,occurredAtUtc=at,entityKind="sync-connection",
            recordId=connectionId,action="updated" });
    }

    public static async Task AppendAsync(NpgsqlConnection db,NpgsqlTransaction tx,Guid jobId,Guid connectionId,CancellationToken ct)
    {
        var id=Guid.NewGuid();
        await using var cmd=new NpgsqlCommand("""
INSERT INTO dynamics.realtime_job_outbox(event_id,connection_id,job_id,payload_json,status)
VALUES (@id,@conn,@job,@json::jsonb,'pending')
""",db,tx);
        cmd.Parameters.AddWithValue("id",id);
        cmd.Parameters.AddWithValue("conn",connectionId);
        cmd.Parameters.AddWithValue("job",jobId);
        cmd.Parameters.AddWithValue("json",Serialize(id,connectionId,DateTimeOffset.UtcNow));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public static bool IsAnalyticsPayload(string json)
    {
        using var doc=JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("eventName",out var name) &&
            name.ValueKind==JsonValueKind.String && name.GetString()==EventName;
    }
}
