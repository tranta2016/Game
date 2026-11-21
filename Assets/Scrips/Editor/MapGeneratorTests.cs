using NUnit.Framework;
using RunMap;

public class MapGeneratorTests
{
    [Test]
    public void ThousandSeedsAreValid()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var map = MapGenerator.Generate(seed);
            Assert.IsNull(MapGenerator.Validate(map), $"seed {seed}");
            Assert.AreEqual(NodeType.Boss, map.Boss.type, $"seed {seed}");
        }
    }

    [Test]
    public void Act1HasSts2Structure()
    {
        var cfg = ActConfig.Act1;
        for (int seed = 0; seed < 1000; seed++)
        {
            var map = MapGenerator.Generate(seed);
            // Ancient + 15 phòng + Boss = 17 tầng
            Assert.AreEqual(cfg.rooms + 2, map.floors.Count, $"seed {seed}");
            Assert.AreEqual(NodeType.Ancient, map.floors[0][0].type, $"seed {seed}");

            var c = MapGenerator.CountFree(map);
            int Get(NodeType t) => c.TryGetValue(t, out var k) ? k : 0;
            Assert.AreEqual(cfg.elites, Get(NodeType.Elite), $"seed {seed}: số Elite");
            Assert.AreEqual(cfg.shops, Get(NodeType.Shop), $"seed {seed}: số Shop");
            Assert.That(Get(NodeType.Event), Is.InRange(cfg.unknownMin, cfg.unknownMax), $"seed {seed}: số ?");
            Assert.That(Get(NodeType.Rest), Is.InRange(cfg.restMin, cfg.restMax), $"seed {seed}: số Rest");
        }
    }
}
