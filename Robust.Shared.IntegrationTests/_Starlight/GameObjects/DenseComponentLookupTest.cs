using System.Collections.Generic;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.UnitTesting.Server;

// ReSharper disable once CheckNamespace
namespace Robust.UnitTesting.Shared.GameObjects;

[TestFixture]
[TestOf(typeof(EntityManager))]
internal sealed class DenseComponentLookupTest
{
    /// <summary>
    /// Enough entities to fill several blocks of ids in the dense component storage.
    /// </summary>
    private const int EntityCount = 1024;

    /// <summary>
    /// Looking up a dense component on an entity that doesn't exist must throw a normal exception.
    /// Storage for a block of ids is freed once every entity in it is deleted, and reading it anyway can crash
    /// the whole process, so if this regresses the test host may die instead of reporting a failure.
    /// </summary>
    [Test]
    public void MissingEntityThrows()
    {
        var sim = RobustServerSimulation.NewSimulation().InitializeInstance();
        var entMan = sim.Resolve<IEntityManager>();
        var query = entMan.GetEntityQuery<TransformComponent>();
        var coords = new EntityCoordinates(sim.CreateMap().Uid, default);

        var missing = new List<EntityUid>();
        for (var i = 0; i < EntityCount; i++)
        {
            missing.Add(entMan.SpawnAttachedTo(null, coords));
        }

        var alive = entMan.SpawnAttachedTo(null, coords);

        foreach (var uid in missing)
        {
            entMan.DeleteEntity(uid);
        }

        missing.Add(EntityUid.Invalid);
        missing.Add(new EntityUid(-1));
        missing.Add(new EntityUid(int.MaxValue));

        foreach (var uid in missing)
        {
            Assert.Throws<KeyNotFoundException>(() => entMan.GetComponent<TransformComponent>(uid));
            Assert.Throws<KeyNotFoundException>(() => query.GetComponent(uid));
            Assert.Throws<KeyNotFoundException>(() => query.Get(uid));
        }

        Assert.That(query.GetComponent(alive), Is.SameAs(entMan.GetComponent<TransformComponent>(alive)));
    }
}
