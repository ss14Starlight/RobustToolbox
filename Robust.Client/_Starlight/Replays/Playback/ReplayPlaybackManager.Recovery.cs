using System;

// ReSharper disable once CheckNamespace
namespace Robust.Client.Replays.Playback;

internal sealed partial class ReplayPlaybackManager
{
    private void RecoverFromFailedSeek(int value, Exception exception)
    {
        ScrubbingTarget = null;

        if (Replay == null)
            return;

        _sawmill.Error($"Failed to seek to index {value}, reloading nearest checkpoint. Stopped at index {Replay.CurrentIndex}. Exception: {exception}");

        ResetToNearestCheckpoint(value, true);
    }
}
