using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace OrdenOnline
{
    // Attach to the same root object as NetworkManager and UnityTransport.
    // The host alone runs HostRoom. Clients only receive personalized views.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class OnlineManager : MonoBehaviour
    {
        public const int MaximumPlayers = HostRoom.MaxPlayers;
        public bool IsLocalRoom { get; private set; }
        public const ushort LocalPort = 7777;
        public bool IsClosing => closing;
        public bool CanCancelJoin => joinCompletion != null && !joinCompletion.Task.IsCompleted;
        private const string ActionMessage = "OrdenOnline.v1.Action";
        private const string StateMessage = "OrdenOnline.v1.State";
        private const string ErrorMessage = "OrdenOnline.v1.Error";
        private const string RelayProtocol = "wss";
        private const int MaxActionBytes = 4096;
        private const int MaxStateBytes = 32768;

        [Tooltip("Opcional. Distinto en cada ejecutable de prueba. Se puede pasar -ordenProfile nombre.")]
        [SerializeField] private string authenticationProfile = "";
        [SerializeField, Min(5)] private float joinTimeoutSeconds = 25f;

        public static OnlineManager Instance { get; private set; }
        public RoomSnapshot CurrentState { get; private set; }
        public string RoomCode { get; private set; } = "";
        public string LastError { get; private set; } = "";
        public bool IsBusy { get; private set; }
        public bool InRoom => CurrentState != null;
        public bool IsHost => CurrentState != null && CurrentState.IsHost;

        // Subscribe/unsubscribe in OnEnable/OnDisable. OnStateChanged(null)
        // indicates that the connection ended; read CurrentState on enable.
        public event Action<RoomSnapshot> OnStateChanged;
        public event Action<string> OnError;
        public event Action OnConnectionChanged;

        private NetworkManager network;
        private UnityTransport transport;
        private HostRoom hostRoom;
        private string localName;
        private bool closing;
        private bool intentionalClose;
        private bool destroyed;
        private TaskCompletionSource<bool> joinCompletion;
        private float joinDeadline;
        private readonly Dictionary<ulong, string> approvedNames = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, (float time, int stage)> lastRequest = new Dictionary<ulong, (float, int)>();
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        // Release stale Unity object wrappers when domain reload is disabled.
#if UNITY_6000_0_OR_NEWER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            if (Instance == null) Instance = null;
        }
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Ya existe un OnlineManager. Usa una única instancia persistente.");
                enabled = false;
                return;
            }
            Instance = this;
            network = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            DontDestroyOnLoad(gameObject);
            network.OnClientConnectedCallback += ClientConnected;
            network.OnClientDisconnectCallback += ClientDisconnected;
            network.OnTransportFailure += TransportFailed;
        }

        private void OnDestroy()
        {
            destroyed = true;
            if (Instance != this) return;
            Instance = null;
            if (network != null)
            {
                network.OnClientConnectedCallback -= ClientConnected;
                network.OnClientDisconnectCallback -= ClientDisconnected;
                network.OnTransportFailure -= TransportFailed;
                network.ConnectionApprovalCallback = null;
            }
            joinCompletion?.TrySetResult(false);
        }

        private void Update()
        {
            if (joinCompletion != null && !joinCompletion.Task.IsCompleted &&
                Time.realtimeSinceStartup >= joinDeadline)
            {
                Fail("No se recibió el estado de la sala. Comprueba que el host siga conectado y que ambos uséis el mismo modo y versión.");
                CloseInternal(discardMessages: true);
            }

            if (closing && network != null && !network.IsListening && !network.ShutdownInProgress)
            {
                closing = false;
                intentionalClose = false;
                RaiseConnectionChanged();
            }
        }

        private async Task EnsureServices()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                string profile = authenticationProfile;
#if !UNITY_WEBGL || UNITY_EDITOR
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i + 1 < args.Length; i++)
                    if (args[i] == "-ordenProfile") profile = args[i + 1];
#endif
                if (!string.IsNullOrWhiteSpace(profile)) options.SetProfile(profile);
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private bool Begin(string name)
        {
            if (destroyed || network == null || Instance != this) return false;
            if (transport == null)
            { Fail("Añade UnityTransport al mismo objeto que OnlineManager."); return false; }
            if (IsBusy || closing || network.IsListening || network.ShutdownInProgress || InRoom)
            { Fail("Cierra la sala anterior o espera a que termine la conexión."); return false; }
            if (!HostRoom.TryText(name, HostRoom.MaxName, false, out localName))
            { Fail("Introduce un nombre de 1 a 24 caracteres válidos."); return false; }

            LastError = "";
            IsBusy = true;
            RaiseConnectionChanged();
            return true;
        }

        private void PrepareNetwork()
        {
            if (destroyed) throw new InvalidOperationException("OnlineManager eliminado durante la conexión.");
            if (network.NetworkConfig == null) network.NetworkConfig = new NetworkConfig();
            network.NetworkConfig.ProtocolVersion = 3;
            network.NetworkConfig.NetworkTransport = transport;
            network.NetworkConfig.EnableSceneManagement = false;
            network.NetworkConfig.ConnectionApproval = true;
            network.NetworkConfig.PlayerPrefab = null;
            network.NetworkConfig.ConnectionData = StrictUtf8.GetBytes(localName);
            network.ConnectionApprovalCallback = Approve;
            transport.UseWebSockets = true;
            approvedNames.Clear();
            lastRequest.Clear();
        }

        private void RegisterMessages()
        {
            var messages = network.CustomMessagingManager;
            messages.RegisterNamedMessageHandler(ActionMessage, ReceiveAction);
            messages.RegisterNamedMessageHandler(StateMessage, ReceiveState);
            messages.RegisterNamedMessageHandler(ErrorMessage, ReceiveError);
        }

        public Task<bool> CreateRoom(string playerName) => Connect(true, false, playerName, "");
        public Task<bool> JoinRoom(string roomCode, string playerName) =>
            Connect(false, false, playerName, roomCode);

#if !UNITY_WEBGL || UNITY_EDITOR
        // Loopback only. No account, external listener or Relay allocation.
        public Task<bool> CreateLocalRoom(string playerName) => Connect(true, true, playerName, "");
        public Task<bool> JoinLocalRoom(string playerName) => Connect(false, true, playerName, "");
#endif

        private async Task<bool> Connect(bool host, bool local, string name, string roomCode)
        {
            string code = (roomCode ?? "").Trim().ToUpperInvariant();
            if (!host && !local && (code.Length == 0 || code.Length > 20 ||
                code.Any(c => !char.IsLetterOrDigit(c))))
            { Fail("Introduce un código de sala válido."); return false; }
            if (!Begin(name)) return false;
            try
            {
                PrepareNetwork();
                IsLocalRoom = local;
                if (local)
                {
                    transport.UseWebSockets = false;
                    transport.SetConnectionData("127.0.0.1", LocalPort, "127.0.0.1");
                }
                else
                {
                    await EnsureServices();
                    if (destroyed) return false;
                    if (host)
                    {
                        var allocation = await RelayService.Instance.CreateAllocationAsync(MaximumPlayers - 1);
                        if (destroyed) return false;
                        code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                        if (destroyed) return false;
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayProtocol));
                    }
                    else
                    {
                        var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                        if (destroyed) return false;
                        transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayProtocol));
                    }
                }
                RoomCode = code;
                if (host)
                {
                    hostRoom = new HostRoom(NetworkManager.ServerClientId);
                    if (!hostRoom.AddPlayer(NetworkManager.ServerClientId, localName, out string error))
                        throw new InvalidOperationException(error);
                    if (!network.StartHost()) throw new InvalidOperationException("No se pudo iniciar el host.");
                    RegisterMessages();
                    Broadcast();
                    return InRoom;
                }
                joinCompletion = new TaskCompletionSource<bool>();
                joinDeadline = Time.realtimeSinceStartup + joinTimeoutSeconds;
                if (!network.StartClient()) throw new InvalidOperationException("No se pudo iniciar el cliente.");
                RegisterMessages();
                return await joinCompletion.Task;
            }
            catch (Exception ex)
            {
                if (!destroyed)
                {
                    Fail((host ? "No se pudo crear la sala: " : "No se pudo entrar: ") + ex.Message);
                    CloseInternal(discardMessages: true);
                }
                return false;
            }
            finally
            {
                joinCompletion = null;
                IsBusy = false;
                if (!destroyed) RaiseConnectionChanged();
            }
        }

        public void LeaveRoom()
        {
            if (joinCompletion != null && !joinCompletion.Task.IsCompleted)
            {
                CloseInternal(discardMessages: true);
                return;
            }
            if (IsBusy) { Fail("Espera a que termine la solicitud a los servicios de Unity."); return; }
            CloseInternal();
        }

        private void CloseInternal(bool discardMessages = false)
        {
            if (destroyed || closing) return;
            intentionalClose = true;
            closing = true;
            if (network != null && network.IsListening && !network.ShutdownInProgress)
                network.Shutdown(discardMessageQueue: discardMessages);
            ClearRoom();
        }

        private void ClearRoom()
        {
            bool hadState = CurrentState != null;
            CurrentState = null;
            RoomCode = "";
            IsLocalRoom = false;
            hostRoom = null;
            approvedNames.Clear();
            lastRequest.Clear();
            joinCompletion?.TrySetResult(false);
            if (hadState) RaiseStateChanged(null);
            RaiseConnectionChanged();
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
                             NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = false;
            response.Pending = false;
            response.CreatePlayerObject = false;
            if (hostRoom == null) { response.Reason = "Sala no disponible."; return; }
            if (request.ClientNetworkId == NetworkManager.ServerClientId)
            { response.Approved = true; return; }
            if (hostRoom.PlayerCount + approvedNames.Count >= MaximumPlayers)
            { response.Reason = "La sala está llena."; return; }

            string name;
            try
            {
                if (request.Payload == null || request.Payload.Length > 96)
                    throw new ArgumentException();
                name = StrictUtf8.GetString(request.Payload);
            }
            catch { response.Reason = "Nombre no válido."; return; }

            if (!hostRoom.CanJoin(name, out string clean, out string error))
            { response.Reason = error; return; }
            if (approvedNames.Values.Any(n => string.Equals(n, clean, StringComparison.OrdinalIgnoreCase)))
            { response.Reason = "Ese nombre ya está ocupado."; return; }

            approvedNames[request.ClientNetworkId] = clean;
            response.Approved = true;
        }

        private void ClientConnected(ulong id)
        {
            if (!network.IsServer || hostRoom == null || id == NetworkManager.ServerClientId) return;
            if (!approvedNames.TryGetValue(id, out string name))
            {
                network.DisconnectClient(id, "Conexión no aprobada.");
                return;
            }
            approvedNames.Remove(id);
            if (!hostRoom.AddPlayer(id, name, out string error))
            { network.DisconnectClient(id, error); return; }
            Broadcast();
        }

        private void ClientDisconnected(ulong id)
        {
            if (intentionalClose || destroyed) return;
            if (network.IsServer && hostRoom != null && id != NetworkManager.ServerClientId)
            {
                approvedNames.Remove(id);
                lastRequest.Remove(id);
                if (hostRoom.RemovePlayer(id)) Broadcast();
                return;
            }
            string reason = string.IsNullOrWhiteSpace(network.DisconnectReason)
                ? "Se ha perdido la conexión con la sala." : network.DisconnectReason;
            Fail(reason);
            CloseInternal(discardMessages: true);
        }

        private void TransportFailed()
        {
            if (intentionalClose || destroyed) return;
            Fail("Ha fallado la conexión con Relay.");
            CloseInternal(discardMessages: true);
        }

        // All gameplay requests include the phase token of the user's view.
        // False means not sent; true means sent (client) or accepted (host).
        // UI should always wait for OnStateChanged or OnError.
        public bool StartRound(RoundQuestion question) =>
            SendAction(new RoomAction { Kind = ActionKind.StartRound, Question = question });
        public bool RequestPlaceCard() => SendAction(new RoomAction { Kind = ActionKind.Place });
        public bool SubmitAnswer(string answer) =>
            SendAction(new RoomAction { Kind = ActionKind.SubmitAnswer, Answer = answer });
        public bool ReopenDiscussion() => SendAction(new RoomAction { Kind = ActionKind.ReopenDiscussion });
        public bool StartVoting() => SendAction(new RoomAction { Kind = ActionKind.StartVoting });
        public bool VotePosition(int index) =>
            SendAction(new RoomAction { Kind = ActionKind.Vote, Position = index });
        public bool RevealCards() => SendAction(new RoomAction { Kind = ActionKind.Reveal });
        public bool ReturnToLobby() => SendAction(new RoomAction { Kind = ActionKind.Lobby });
        public bool CancelPlacement() => SendAction(new RoomAction { Kind = ActionKind.CancelPlacement });

        private bool SendAction(RoomAction action)
        {
            if (!InRoom || closing || !network.IsListening)
            { Fail("No estás en una sala."); return false; }

            action.Stage = CurrentState.Stage;
            if (network.IsServer) return ApplyHostAction(NetworkManager.ServerClientId, action);

            try
            {
                SendJson(ActionMessage, NetworkManager.ServerClientId, JsonUtility.ToJson(action), MaxActionBytes);
                return true;
            }
            catch (Exception ex) { Fail("No se pudo enviar la acción: " + ex.Message); return false; }
        }

        private void ReceiveAction(ulong sender, FastBufferReader reader)
        {
            if (!network.IsServer || hostRoom == null || !hostRoom.Contains(sender) ||
                sender == NetworkManager.ServerClientId) return;
            if (reader.Length > MaxActionBytes) return;

            // Limit floods; normal UI actions are separated by state changes.
            float now = Time.realtimeSinceStartup;
            if (lastRequest.TryGetValue(sender, out var last) && last.stage == hostRoom.Stage && now - last.time < 0.05f)
            { SendError(sender, "Espera un instante antes de enviar otra acción."); return; }
            lastRequest[sender] = (now, hostRoom.Stage);

            RoomAction action;
            try
            {
                string json = ReadBoundedString(reader, MaxActionBytes);
                action = JsonUtility.FromJson<RoomAction>(json);
            }
            catch { SendError(sender, "Petición malformada."); return; }
            ApplyHostAction(sender, action);
        }

        private bool ApplyHostAction(ulong sender, RoomAction action)
        {
            if (hostRoom == null) return false;
            if (action != null && action.Kind == ActionKind.StartRound && approvedNames.Count != 0)
            { SendError(sender, "Espera a que terminen de conectarse los jugadores."); return false; }
            string error = hostRoom.Apply(sender, action);
            if (error != null) { SendError(sender, error); return false; }
            Broadcast();
            return true;
        }

        private void Broadcast()
        {
            if (hostRoom == null || !network.IsServer || closing) return;
            // Each client gets a different JSON. The host's complete secret table
            // is never serialized or distributed to the other clients.
            foreach (ulong id in hostRoom.PlayerIds)
            {
                if (id == NetworkManager.ServerClientId) continue;
                try
                {
                    SendJson(StateMessage, id, JsonUtility.ToJson(hostRoom.SnapshotFor(id)), MaxStateBytes);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    // Do not continue with a player who could not receive the authoritative state.
                    network.DisconnectClient(id, "No se pudo sincronizar la sala.");
                    return;
                }
            }

            LastError = "";
            CurrentState = hostRoom.SnapshotFor(NetworkManager.ServerClientId);
            RaiseStateChanged(CurrentState);
        }

        private void ReceiveState(ulong sender, FastBufferReader reader)
        {
            if (network.IsServer || sender != NetworkManager.ServerClientId || closing ||
                reader.Length > MaxStateBytes) return;
            try
            {
                string json = ReadBoundedString(reader, MaxStateBytes);
                var state = JsonUtility.FromJson<RoomSnapshot>(json);
                if (state == null || state.LocalPlayerId != network.LocalClientId.ToString(
                        System.Globalization.CultureInfo.InvariantCulture)) return;
                if (CurrentState != null && state.Revision <= CurrentState.Revision) return;
                LastError = "";
                CurrentState = state;
                RaiseStateChanged(state);
                joinCompletion?.TrySetResult(true);
            }
            catch (Exception ex)
            {
                Fail("Estado de sala no válido: " + ex.Message);
                CloseInternal(discardMessages: true);
            }
        }

        private void SendError(ulong receiver, string error)
        {
            if (receiver == NetworkManager.ServerClientId) { Fail(error); return; }
            try { SendJson(ErrorMessage, receiver, error, MaxActionBytes); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private void ReceiveError(ulong sender, FastBufferReader reader)
        {
            if (network.IsServer || sender != NetworkManager.ServerClientId || reader.Length > MaxActionBytes) return;
            try { Fail(ReadBoundedString(reader, MaxActionBytes)); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private static string ReadBoundedString(FastBufferReader reader, int maxBytes)
        {
            int start = reader.Position;
            int remaining = reader.Length - start;
            if (remaining < 4 || remaining > maxBytes)
                throw new FormatException("Tamaño de mensaje no válido.");

            // ReadValueSafe(string) trusts its length prefix for string allocation.
            // Check that the stated UTF-16 length matches the actual buffer first.
            reader.ReadValueSafe(out uint characters);
            if (!WireGuard.FitsUtf16Payload(remaining, characters, maxBytes))
                throw new FormatException("Longitud de texto no válida.");

            reader.Seek(start);
            reader.ReadValueSafe(out string value);
            return value;
        }

        private void SendJson(string name, ulong recipient, string payload, int maxBytes)
        {
            // WriteValueSafe(string) encodes UTF-16 by default + a length prefix.
            int bytes = checked(payload.Length * 2 + 4);
            if (bytes > maxBytes) throw new InvalidOperationException("Mensaje demasiado grande.");
            using (var writer = new FastBufferWriter(bytes + 8, Allocator.Temp))
            {
                writer.WriteValueSafe(payload);
                network.CustomMessagingManager.SendNamedMessage(name, recipient, writer,
                    NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        private void Fail(string error)
        {
            LastError = error;
            if (OnError != null)
                foreach (Action<string> callback in OnError.GetInvocationList())
                    try { callback(error); } catch (Exception ex) { Debug.LogException(ex); }
        }

        private void RaiseStateChanged(RoomSnapshot state)
        {
            if (OnStateChanged != null)
                foreach (Action<RoomSnapshot> callback in OnStateChanged.GetInvocationList())
                    try { callback(state); } catch (Exception ex) { Debug.LogException(ex); }
        }

        private void RaiseConnectionChanged()
        {
            if (OnConnectionChanged != null)
                foreach (Action callback in OnConnectionChanged.GetInvocationList())
                    try { callback(); } catch (Exception ex) { Debug.LogException(ex); }
        }
    }
}
