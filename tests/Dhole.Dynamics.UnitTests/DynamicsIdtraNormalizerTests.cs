using Dhole.Dynamics.Api;
using Xunit;

namespace Dhole.Dynamics.UnitTests;

public sealed class DynamicsIdtraNormalizerTests
{
    [Fact]
    public void NormalizeAutomaticAndHistoricalIds()
    {
        foreach (var raw in new[] { "IDTRA13073", "IDTRA999.13073", "13073", " idtra13073 " })
        {
            var normalized = DynamicsIdtraNormalizer.Normalize(raw);
            Assert.Equal("IDTRA999.13073", normalized);
            Assert.Equal(normalized, DynamicsIdtraNormalizer.Normalize(normalized));
        }
        Assert.Equal("IDTRA999.2026-00125", DynamicsIdtraNormalizer.Normalize("IDTRA-2026-00125"));
        Assert.Throws<ReadRejected>(() => DynamicsIdtraNormalizer.Normalize("IDTRA13073ABC"));
    }
}
