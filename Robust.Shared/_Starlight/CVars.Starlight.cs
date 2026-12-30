using Robust.Shared.Configuration;

// Resharper disable once CheckNamespace
namespace Robust.Shared;

public abstract partial class CVars
{
    /// <summary>
    /// Console commands (MsgConCmd) a client may send per second on average. 0 disables the limit.
    /// Content UI sends commands from buttons, so keep it generous.
    /// </summary>
    public static readonly CVarDef<float> ConsoleCommandRate =
        CVarDef.Create("con.cmd_rate", 20f, CVar.SERVERONLY);

    /// <summary>
    /// Console commands a client may send in a burst before <see cref="ConsoleCommandRate"/> applies.
    /// </summary>
    public static readonly CVarDef<int> ConsoleCommandBurst =
        CVarDef.Create("con.cmd_burst", 60, CVar.SERVERONLY);

    /// <summary>
    /// Console completion requests (MsgConCompletion) a client may send per second on average. 0 disables the limit.
    /// The client sends one per keystroke while typing in the console.
    /// </summary>
    public static readonly CVarDef<float> ConsoleCompletionRate =
        CVarDef.Create("con.completion_rate", 15f, CVar.SERVERONLY);

    /// <summary>
    /// Console completion requests a client may send in a burst before <see cref="ConsoleCompletionRate"/> applies.
    /// </summary>
    public static readonly CVarDef<int> ConsoleCompletionBurst =
        CVarDef.Create("con.completion_burst", 40, CVar.SERVERONLY);

    /// <summary>
    /// Command list requests (MsgConCmdReg) a client may send per minute on average. 0 disables the limit.
    /// The client normally sends it once per connection.
    /// </summary>
    public static readonly CVarDef<float> ConsoleRegistrationRatePerMinute =
        CVarDef.Create("con.registration_rate", 2f, CVar.SERVERONLY);

    /// <summary>
    /// Command list requests a client may send in a burst before <see cref="ConsoleRegistrationRatePerMinute"/> applies.
    /// </summary>
    public static readonly CVarDef<int> ConsoleRegistrationBurst =
        CVarDef.Create("con.registration_burst", 3, CVar.SERVERONLY);

    /// <summary>
    /// If true, replay checkpoints are stored compressed (keyframes + deltas) in a temporary file and only loaded
    /// on demand, instead of keeping every checkpoint as a full game state in RAM.
    /// </summary>
    public static readonly CVarDef<bool> ReplayCheckpointDiskCache =
        CVarDef.Create("replay.checkpoint_disk_cache", true, CVar.CLIENTONLY);

    /// <summary>
    /// How many checkpoints may be resident in memory at once when <see cref="ReplayCheckpointDiskCache"/> is on.
    /// Each one is a full copy of the world's entity states. The store additionally keeps a decoding cursor at the most
    /// recently loaded checkpoint, so jumping back to it again is cheap even with 1.
    /// </summary>
    public static readonly CVarDef<int> ReplayCheckpointsResident =
        CVarDef.Create("replay.checkpoints_resident", 1, CVar.CLIENTONLY);

    /// <summary>
    /// Minimum time (in milliseconds) the replay loading job may run per frame before yielding to render the loading
    /// screen. Content may request a shorter slice (e.g. one 60 FPS frame), which leaves the loader idle for most of
    /// the time while vsync/rendering runs.
    /// </summary>
    public static readonly CVarDef<int> ReplayLoadTimeSlice =
        CVarDef.Create("replay.load_time_slice_ms", 100, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Maximum decompressed size (in megabytes) of one replay data block.
    /// </summary>
    public static readonly CVarDef<int> ReplayMaxBlockSize =
        CVarDef.Create("replay.max_block_size_mb", 512, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Maximum total size (in megabytes) of replay data blocks that are being decoded in parallel or waiting to be
    /// consumed while a replay loads.
    /// </summary>
    public static readonly CVarDef<int> ReplayLoadMemoryBudget =
        CVarDef.Create("replay.load_memory_budget_mb", 1024, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Maximum bytes used by incomplete Lidgren fragment groups across all connections.
    /// Caps reassembly memory no matter how many connections an attacker opens.
    /// </summary>
    public static readonly CVarDef<int> NetMaxFragmentReassemblyBytes =
        CVarDef.Create("net.max_fragment_reassembly_bytes", 512 * 1024 * 1024, CVar.ARCHIVE);

    /// <summary>
    /// Seconds a connecting client has to send its login messages (MsgLoginStart and MsgEncryptionResponse),
    /// counted from the moment the Lidgren connection is established. The client contacts the auth server
    /// in between, so this should not be too short. 0 disables the timeout.
    /// </summary>
    public static readonly CVarDef<float> NetHandshakeLoginTimeout =
        CVarDef.Create("net.handshake_login_timeout", 60f, CVar.SERVERONLY);

    /// <summary>
    /// Seconds a client has to finish the post-login handshake (string table and transfer channel setup)
    /// after login succeeded. A client without a cached string table downloads it here, so keep it generous.
    /// 0 disables the timeout.
    /// </summary>
    public static readonly CVarDef<float> NetHandshakeSetupTimeout =
        CVarDef.Create("net.handshake_setup_timeout", 120f, CVar.SERVERONLY);

    public static readonly CVarDef<float> NetHandshakeHasJoinedTimeout =
        CVarDef.Create("net.handshake_has_joined_timeout", 20f, CVar.SERVERONLY);

    public static readonly CVarDef<float> NetHandshakeJoinTimeout =
        CVarDef.Create("net.handshake_join_timeout", 30f, CVar.CLIENTONLY);

    /// <summary>
    /// Largest message in bytes a client may send to the server, larger ones get it disconnected. 0 disables the limit.
    /// Does not apply to uploads.
    /// </summary>
    public static readonly CVarDef<int> NetMaxClientMessageSize =
        CVarDef.Create("net.max_client_message_size", 128 * 1024, CVar.SERVERONLY);

    /// <summary>
    /// Message bytes a client may send to the server per second on average, going over it gets it disconnected.
    /// 0 disables the limit. Does not apply to uploads.
    /// </summary>
    public static readonly CVarDef<int> NetClientMessageRate =
        CVarDef.Create("net.client_message_rate", 128 * 1024, CVar.SERVERONLY);

    /// <summary>
    /// Message bytes a client may send in a burst before <see cref="NetClientMessageRate"/> applies.
    /// </summary>
    public static readonly CVarDef<int> NetClientMessageBurst =
        CVarDef.Create("net.client_message_burst", 512 * 1024, CVar.SERVERONLY);

    /// <summary>
    /// Max amount of ACZ downloads (<c>POST /download</c>) streamed at the same time by the HTTP status server.
    /// </summary>
    public static readonly CVarDef<int> StatusMaxDownloadConnections =
        CVarDef.Create("status.max_download_connections", 8, CVar.SERVERONLY);

    /// <summary>
    /// Max amount of ACZ downloads waiting for a free download slot.
    /// Further downloads are rejected with 503 right away. Read when the status server starts.
    /// </summary>
    public static readonly CVarDef<int> StatusDownloadQueueSize =
        CVarDef.Create("status.download_queue_size", 32, CVar.SERVERONLY);

    /// <summary>
    /// Seconds an ACZ download may wait for a free download slot before it is rejected with 503.
    /// </summary>
    public static readonly CVarDef<int> StatusDownloadQueueTimeout =
        CVarDef.Create("status.download_queue_timeout", 60, CVar.SERVERONLY);

    /// <summary>
    /// Max amount of ACZ downloads (active and waiting) from one IP address. 0 disables the limit.
    /// </summary>
    public static readonly CVarDef<int> StatusMaxDownloadConnectionsPerIp =
        CVarDef.Create("status.max_download_connections_per_ip", 0, CVar.SERVERONLY);

    /// <summary>
    /// Seconds a client has to send the whole request body to the HTTP status server, counted from the first read.
    /// The request is aborted when it runs out. 0 disables the limit.
    /// </summary>
    public static readonly CVarDef<int> StatusRequestBodyTimeout =
        CVarDef.Create("status.request_body_timeout", 30, CVar.SERVERONLY);

    /// <summary>
    /// Seconds a single write of the HTTP status server response may stall before the request is aborted.
    /// </summary>
    public static readonly CVarDef<int> StatusWriteStallTimeout =
        CVarDef.Create("status.write_stall_timeout", 30, CVar.SERVERONLY);

    /// <summary>
    /// Seconds to wait for the response to a remote ViewVariables path request (vvread, vvwrite, vvinvoke and
    /// path completion) before it fails. 0 disables the timeout.
    /// </summary>
    public static readonly CVarDef<float> ViewVariablesPathRequestTimeout =
        CVarDef.Create("vv.path_request_timeout", 30f);
}
