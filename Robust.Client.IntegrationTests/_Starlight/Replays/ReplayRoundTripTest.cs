using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using NUnit.Framework;
using Robust.Client;
using Robust.Client.Replays.Loading;
using Robust.Client.Replays.Playback;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.IoC;
using Robust.Shared.Map;
using Robust.Shared.Replays;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

// ReSharper disable once CheckNamespace
namespace Robust.UnitTesting.Client.Replays;

/// <summary>
/// Records a replay on a server and loads it on a client, with and without the checkpoint disk cache.
/// </summary>
[TestFixture]
[TestOf(typeof(ReplayLoadManager))]
internal sealed class ReplayRoundTripTest : RobustIntegrationTest
{
    private const int EntityCount = 20;
    private const int Ticks = 120;

    private static readonly LoadReplayCallback NoCallback = (_, _, _, _) => Task.CompletedTask;

    [Test]
    public async Task RecordedReplayLoadsAndPlays()
    {
        var (file, positions, deleted) = await Record();

        var client = StartClient(new ClientIntegrationOptions { Pool = false, InitIoC = UseRealStringSerializer });
        await client.WaitIdleAsync();

        var cfg = client.ResolveDependency<IConfigurationManager>();
        var loadMan = client.ResolveDependency<IReplayLoadManager>();
        var playback = client.ResolveDependency<IReplayPlaybackManager>();
        var serializer = client.ResolveDependency<IRobustSerializer>();

        await client.WaitAssertion(() =>
        {
            client.ResolveDependency<IBaseClient>().StartSinglePlayer();
            cfg.SetCVar(CVars.CheckpointInterval, 10);
            cfg.SetCVar(CVars.CheckpointMinInterval, 1);
            // Default budget may not be enough to reach target index in one tick on a busy machine.
            cfg.SetCVar(CVars.ReplayMaxScrubTime, 60_000);

            cfg.SetCVar(CVars.ReplayCheckpointDiskCache, false);
            var expected = loadMan.LoadReplayAsync(OpenReplay(file), NoCallback).GetAwaiter().GetResult();

            cfg.SetCVar(CVars.ReplayCheckpointDiskCache, true);
            var actual = loadMan.LoadReplayAsync(OpenReplay(file), NoCallback).GetAwaiter().GetResult();

            AssertSameReplay(serializer, expected, actual);
            expected.Dispose();

            loadMan.StartReplayAsync(actual, NoCallback).GetAwaiter().GetResult();
            Assert.That(playback.Replay, Is.SameAs(actual));
        });

        // Forwards, backwards and forwards again, so that checkpoints get reloaded from storage.
        var last = positions.Count - 1;
        foreach (var index in new[] { last, 5, last / 2, last })
        {
            await client.WaitPost(() => playback.SetIndex(index));
            await client.WaitRunTicks(1);
            await client.WaitAssertion(() =>
            {
                var replay = playback.Replay!;
                Assert.That(replay.CurrentIndex, Is.EqualTo(index));

                foreach (var (ent, pos) in positions[replay.CurState.ToSequence.Value])
                {
                    Assert.That(client.EntMan.TryGetEntity(ent, out var uid), Is.True, $"{ent} is missing at {index}");
                    var actualPos = client.EntMan.GetComponent<TransformComponent>(uid!.Value).LocalPosition;
                    Assert.That(actualPos, Is.EqualTo(pos), $"{ent} at {index}");
                }

                if (index == last)
                    Assert.That(deleted, Has.All.Matches<NetEntity>(x => !client.EntMan.TryGetEntity(x, out _)));
            });
        }

        await client.WaitPost(() => playback.StopReplay());
    }

    private async Task<(byte[] File, Dictionary<uint, Dictionary<NetEntity, Vector2>> Positions, List<NetEntity> Deleted)> Record()
    {
        var server = StartServer(new ServerIntegrationOptions { Pool = false, InitIoC = UseRealStringSerializer });
        await server.WaitIdleAsync();

        var recorder = server.ResolveDependency<IReplayRecordingManager>();
        var userData = server.ResolveDependency<IResourceManager>().UserData;
        var entMan = server.EntMan;
        var xform = server.System<SharedTransformSystem>();
        var positions = new Dictionary<uint, Dictionary<NetEntity, Vector2>>();
        var deleted = new List<NetEntity>();
        var ents = new List<EntityUid>();
        MapId map = default;

        await server.WaitAssertion(() =>
        {
            var cfg = server.ResolveDependency<IConfigurationManager>();
            // Smallest batches, so that the replay has many data blocks.
            cfg.SetCVar(CVars.ReplayTickBatchSize, 1);
            cfg.SetCVar(CVars.ReplayServerRecordingEnabled, true);

            server.System<SharedMapSystem>().CreateMap(out map);
            for (var i = 0; i < EntityCount; i++)
            {
                ents.Add(entMan.SpawnEntity(null, new MapCoordinates(i, 0, map)));
            }

            Assert.That(recorder.TryStartRecording(userData, "test", overwrite: true), Is.True);
        });

        for (var tick = 0; tick < Ticks; tick++)
        {
            await server.WaitPost(() =>
            {
                var moved = ents[tick % ents.Count];
                xform.SetLocalPosition(moved, new Vector2(tick, tick % 7 + 1));

                if (tick % 15 == 14)
                {
                    deleted.Add(entMan.GetNetEntity(ents[0]));
                    entMan.DeleteEntity(ents[0]);
                    ents.RemoveAt(0);
                    ents.Add(entMan.SpawnEntity(null, new MapCoordinates(0, tick, map)));
                }
            });

            var snapshot = new Dictionary<NetEntity, Vector2>();
            await server.WaitPost(() =>
            {
                foreach (var uid in ents)
                {
                    snapshot.Add(entMan.GetNetEntity(uid), entMan.GetComponent<TransformComponent>(uid).LocalPosition);
                }
            });

            // The tick counter only advances at the end of a tick.
            positions[server.Timing.CurTick.Value] = snapshot;
            await server.WaitRunTicks(1);
        }

        await server.WaitPost(() => recorder.StopRecording());
        await recorder.WaitWriteTasks();

        // Write task completes slightly before the archive gets closed.
        byte[] file = [];
        for (var attempt = 0; attempt < 100 && !IsCompleteZip(file); attempt++)
        {
            await Task.Delay(50);
            await server.WaitPost(() =>
            {
                var folder = server.ResolveDependency<IConfigurationManager>().GetCVar(CVars.ReplayDirectory);
                var path = new ResPath(folder).ToRootedPath() / "test.zip";
                using var stream = userData.OpenRead(path);
                file = stream.CopyToArray();
            });
        }

        Assert.That(IsCompleteZip(file), Is.True, "Replay archive was never closed");
        return (file, positions, deleted);
    }

    private static bool IsCompleteZip(byte[] file)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(file), ZipArchiveMode.Read);
            return zip.Entries.Count > 0;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    // Integration tests replace it with a stub that can't load replay strings.
    private static void UseRealStringSerializer()
    {
        IoCManager.Register<IRobustMappedStringSerializer, RobustMappedStringSerializer>(true);
    }

    private static ReplayFileReaderZip OpenReplay(byte[] file)
    {
        return new ReplayFileReaderZip(new ZipArchive(new MemoryStream(file), ZipArchiveMode.Read), ReplayConstants.ReplayZipFolder);
    }

    private static void AssertSameReplay(IRobustSerializer serializer, ReplayData expected, ReplayData actual)
    {
        Assert.That(actual.Count, Is.EqualTo(expected.Count));
        Assert.That(actual.ReplayTime, Is.EqualTo(expected.ReplayTime));
        Assert.That(actual.Checkpoints, Has.Length.EqualTo(expected.Checkpoints.Length));
        Assert.That(actual.Checkpoints, Has.Length.GreaterThan(5));

        for (var i = 0; i < expected.Checkpoints.Length; i++)
        {
            var exp = expected.Checkpoints[i];
            var act = actual.Checkpoints[i];
            Assert.That(act.Tick, Is.EqualTo(exp.Tick));
            Assert.That(act.Index, Is.EqualTo(exp.Index));
            Assert.That(act.Detached, Is.EquivalentTo(exp.Detached));
            Assert.That(act.Cvars, Is.EquivalentTo(exp.Cvars));
            Assert.That(Flatten(serializer, act.FullState), Is.EquivalentTo(Flatten(serializer, exp.FullState)), $"Checkpoint {i}");
        }
    }

    private static List<string> Flatten(IRobustSerializer serializer, GameState state)
    {
        var result = new List<string>();
        foreach (var ent in state.EntityStates.Value)
        {
            foreach (var comp in ent.ComponentChanges.Value)
            {
                var stream = new MemoryStream();
                if (comp.State != null)
                    serializer.Serialize(stream, comp.State);

                result.Add($"{ent.NetEntity} {comp.NetID} {comp.LastModifiedTick} {Convert.ToHexString(stream.ToArray())}");
            }
        }

        return result;
    }
}
