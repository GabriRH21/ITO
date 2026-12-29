using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OrdenOnline
{
    // Attach to Online, OUTSIDE MainMenu. No UI objects are instantiated here.
    public sealed class OnlineTestPanel : MonoBehaviour
    {
        [Header("Canvas · MainMenu")]
        [SerializeField, InspectorName("MainMenu")] private GameObject MainMenu;
        [SerializeField, InspectorName("InputField User")] private TMP_InputField InputFieldUser;
        [SerializeField, InspectorName("InputFieldCode")] private TMP_InputField InputFieldCode;
        [SerializeField, InspectorName("Create")] private Button Create;
        [SerializeField, InspectorName("Join")] private Button Join;

        [Header("Opcionales")]
        [SerializeField, InspectorName("playersInfo")] private TMP_Text playersInfo;
        [SerializeField, InspectorName("Background")] private GameObject Background;
        [SerializeField, InspectorName("Settings")] private Button Settings;
        [SerializeField, InspectorName("HowToLogo")] private Button HowToLogo;
        [SerializeField, InspectorName("HowToText")] private Button HowToText;
        [SerializeField] private UnityEvent onSettings = new UnityEvent();
        [SerializeField] private UnityEvent onHowTo = new UnityEvent();

        [Header("Conexión y partida")]
        [Tooltip("Activado: solo este ordenador. Desactivado: Relay. En Web siempre se usa Relay.")]
        [SerializeField] private bool modoLocal = false;

        [Header("Canvas · LOBBY")]
        [SerializeField, InspectorName("LOBBY")] private GameObject Lobby;
        [SerializeField, InspectorName("people")] private TMP_Text people;
        [SerializeField, InspectorName("Code")] private TMP_Text Code;
        [SerializeField, InspectorName("StartButton")] private Button comenzar;
        [SerializeField, InspectorName("PlayersContainer")] private LobbyUI perfiles;
        [SerializeField, InspectorName("CopyButton")] private Button copiar;
        [SerializeField, InspectorName("Button (Salir de la sala)")] private Button salir;

        [Header("Canvas · GamePlayScene")]
        [SerializeField, InspectorName("GamePlayScene")] private GameObject Gameplay;
        [SerializeField, InspectorName("Title")] private TMP_Text Title;
        [SerializeField, InspectorName("Question")] private TMP_Text Question;
        [SerializeField, InspectorName("Posibilidad0")] private TMP_Text Posibilidad0;
        [SerializeField, InspectorName("Posibilidad100")] private TMP_Text Posibilidad100;
        [SerializeField, InspectorName("CardsBoard")] private TableroUI CardsBoard;
        [SerializeField, InspectorName("NUMBER")] private TMP_Text NUMBER;
        [SerializeField, InspectorName("ToVote")] private GameObject ToVote;
        [SerializeField, InspectorName("Answer")] private TMP_Text Answer;
        [SerializeField, InspectorName("Autor")] private TMP_Text Autor;
        [SerializeField, InspectorName("ToType")] private GameObject ToType;
        [SerializeField, InspectorName("InputField (TMP)")] private TMP_InputField entrada;
        [SerializeField, InspectorName("ConfirmatioUploadButton")] private Button accion;
        [SerializeField, InspectorName("ConfirmatioUploadButton / Text (TMP)")] private TMP_Text etiqueta;
        [SerializeField, InspectorName("peopleWhoVoted")] private TMP_Text peopleWhoVoted;
        [SerializeField, InspectorName("Settings (partida, opcional)")] private Button ajustesPartida;

        private readonly BancoPreguntas banco = new BancoPreguntas();
        private int elegido = -1, etapa = -1, nivel = -1;
        private string borrador = "";
        private bool Configurado => Lobby != null && people != null && Code != null && comenzar != null &&
            Gameplay != null && Title != null && Question != null && Posibilidad0 != null &&
            Posibilidad100 != null && CardsBoard != null && CardsBoard.Configurado && NUMBER != null &&
            ToVote != null && Answer != null && Autor != null && ToType != null && entrada != null &&
            accion != null && etiqueta != null && peopleWhoVoted != null;

        private OnlineManager online;
        private string infoOriginal;
        private bool fondoActivo;
        private bool enlazado;
        private int ultimaPregunta = -1;
        private bool Local
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                return modoLocal;
#endif
            }
        }

        private void Awake()
        {
            infoOriginal = playersInfo != null ? playersInfo.text : "";
            fondoActivo = Background != null && Background.activeSelf;
        }

        private void OnEnable() => Enlazar();
        private void Start()
        {
            Enlazar();
            if (!enlazado)
                Debug.LogError("OnlineTestPanel: revisa OnlineManager y las referencias de MainMenu, LOBBY, GamePlayScene, TableroUI y CartaUI. Pon el script en Online, fuera de los paneles.", this);
        }

        private void Enlazar()
        {
            if (!Configurado || enlazado || OnlineManager.Instance == null || MainMenu == null ||
                InputFieldUser == null || InputFieldCode == null || Create == null || Join == null ||
                transform.IsChildOf(MainMenu.transform) ||
                (Lobby != null && transform.IsChildOf(Lobby.transform)) ||
                (Gameplay != null && transform.IsChildOf(Gameplay.transform))) return;
            online = OnlineManager.Instance;
            enlazado = true;
            Create.onClick.AddListener(Crear);
            Join.onClick.AddListener(Unirse);
            InputFieldUser.onValueChanged.AddListener(AlEditar);
            InputFieldCode.onValueChanged.AddListener(AlEditar);
            if (Settings != null) Settings.onClick.AddListener(AbrirAjustes);
            if (HowToLogo != null) HowToLogo.onClick.AddListener(AbrirAyuda);
            if (HowToText != null && HowToText != HowToLogo) HowToText.onClick.AddListener(AbrirAyuda);
            comenzar.onClick.AddListener(IniciarRondaAleatoria);
            if (copiar != null) copiar.onClick.AddListener(CopiarCodigo);
            if (salir != null) salir.onClick.AddListener(SalirDeSala);
            if (perfiles == null || salir == null || copiar == null)
                Debug.LogWarning("Revisa PlayersContainer, CopyButton y Button (Salir) en OnlineTestPanel.", this);
            accion.onClick.AddListener(Accion);
            entrada.characterLimit = 96;
            entrada.onValueChanged.AddListener(EditarRespuesta);
            CardsBoard.Selected += Elegir;
            if (ajustesPartida != null) ajustesPartida.onClick.AddListener(AbrirAjustes);
            Answer.richText = Autor.richText = false;
            online.OnError += MostrarError;
            online.OnConnectionChanged += Actualizar;
            online.OnStateChanged += AlCambiarEstado;
            Actualizar();
        }

        private void OnDisable()
        {
            if (!enlazado) return;
            enlazado = false;
            if (copiar != null) copiar.onClick.RemoveListener(CopiarCodigo);
            if (salir != null) salir.onClick.RemoveListener(SalirDeSala);
            if (comenzar != null) comenzar.onClick.RemoveListener(IniciarRondaAleatoria);
            if (accion != null) accion.onClick.RemoveListener(Accion);
            if (entrada != null) entrada.onValueChanged.RemoveListener(EditarRespuesta);
            if (CardsBoard != null) CardsBoard.Selected -= Elegir;
            if (ajustesPartida != null) ajustesPartida.onClick.RemoveListener(AbrirAjustes);
            if (Create != null) Create.onClick.RemoveListener(Crear);
            if (Join != null) Join.onClick.RemoveListener(Unirse);
            if (InputFieldUser != null) InputFieldUser.onValueChanged.RemoveListener(AlEditar);
            if (InputFieldCode != null) InputFieldCode.onValueChanged.RemoveListener(AlEditar);
            if (Settings != null) Settings.onClick.RemoveListener(AbrirAjustes);
            if (HowToLogo != null) HowToLogo.onClick.RemoveListener(AbrirAyuda);
            if (HowToText != null && HowToText != HowToLogo) HowToText.onClick.RemoveListener(AbrirAyuda);
            if (online != null)
            {
                online.OnError -= MostrarError;
                online.OnConnectionChanged -= Actualizar;
                online.OnStateChanged -= AlCambiarEstado;
            }
        }

        private void AbrirAjustes() => onSettings.Invoke();
        private void AbrirAyuda() => onHowTo.Invoke();
        private void Crear() => Conectar(true);
        private void Unirse() => Conectar(false);
        private bool Disponible => online != null && !online.IsBusy && !online.IsClosing && !online.InRoom;

        private async void Conectar(bool crear)
        {
            if (!Disponible) return;
            string nombre = InputFieldUser.text.Trim();
            string codigo = InputFieldCode.text.Trim().ToUpperInvariant();
            if (nombre.Length == 0) { MostrarError("Escribe tu nombre."); return; }
            if (!crear && !Local && codigo.Length == 0) { MostrarError("Introduce el código de sala."); return; }
            try
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if (Local)
                {
                    if (crear) await online.CreateLocalRoom(nombre);
                    else await online.JoinLocalRoom(nombre);
                    return;
                }
#endif
                if (crear) await online.CreateRoom(nombre);
                else await online.JoinRoom(codigo, nombre);
            }
            catch (Exception ex)
            {
                if (this != null && enlazado) { Actualizar(); MostrarError(ex.Message); }
            }
        }

        private void AlEditar(string value)
        {
            if (Disponible && playersInfo != null) playersInfo.text = infoOriginal;
        }

        private void MostrarError(string mensaje)
        {
            if (playersInfo != null && online != null && !online.InRoom)
            {
                playersInfo.richText = false;
                playersInfo.text = mensaje;
            }
            else Debug.LogWarning(mensaje, this);
        }

        private void AlCambiarEstado(RoomSnapshot estado) => Actualizar();

        private static void Mostrar(GameObject panel, bool visible)
        {
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
        }

        public void IniciarRondaAleatoria()
        {
            if (online == null || online.IsClosing || !online.IsHost || banco.Count == 0) return;
            var estado = online.CurrentState;
            if (estado == null || estado.Players.Length < 2 ||
                (estado.Phase != RoundPhase.Lobby && estado.Phase != RoundPhase.Results)) return;
            int total = banco.Count;
            bool excluir = total > 1 && ultimaPregunta >= 0 && ultimaPregunta < total;
            int indice = UnityEngine.Random.Range(0, excluir ? total - 1 : total);
            if (excluir && indice >= ultimaPregunta) indice++;
            var elegida = banco.Get(indice);
            string titulo = elegida.Text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (online.StartRound(new RoundQuestion(titulo, elegida.Low, elegida.High)))
                ultimaPregunta = indice;
        }

        // For manually wired Canvas buttons. Gameplay stays active through Results.
        public void VolverAlLobby()
        {
            if (online != null && online.IsHost) online.ReturnToLobby();
        }

        private bool PuedeCopiar => online != null && !online.IsClosing &&
            online.CurrentState?.Phase == RoundPhase.Lobby && !online.IsLocalRoom &&
            !string.IsNullOrWhiteSpace(online.RoomCode);

        private void CopiarCodigo()
        {
            if (PuedeCopiar) GUIUtility.systemCopyBuffer = online.RoomCode.Trim();
        }

        public void SalirDeSala()
        {
            if (online == null || online.IsClosing || !online.InRoom) return;
            online.LeaveRoom();
            // Si el cierre es asíncrono, los eventos de OnlineManager completan el cambio.
            if (this != null && enlazado) Actualizar();
        }

        private static bool SoyAutor(RoomSnapshot s) => s.ActivePlayerId == s.LocalPlayerId;
        private bool Valida() => HostRoom.TryText(entrada.text,96,false,out _);

        private void EditarRespuesta(string valor)
        {
            var s = online.CurrentState;
            if (s != null && s.CanPlace) accion.interactable = Valida();
        }

        private void Accion()
        {
            var s = online.CurrentState;
            if (s == null || !accion.interactable) return;
            switch (s.Phase)
            {
                case RoundPhase.WaitingForPlacement:
                    if (!s.CanPlace || !Valida()) return;
                    borrador = entrada.text.Trim();
                    online.RequestPlaceCard();
                    break;
                case RoundPhase.WritingAnswer:
                    if (SoyAutor(s)) online.CancelPlacement();
                    break;
                case RoundPhase.Voting:
                    if (elegido>=0 && s.OwnVote<0) online.VotePosition(elegido);
                    break;
                case RoundPhase.ReadyToReveal:
                    if (s.IsHost) online.RevealCards();
                    break;
                case RoundPhase.Results:
                    IniciarRondaAleatoria();
                    break;
            }
        }

        private void Elegir(int posicion)
        {
            if (!enlazado) return;
            var s = online.CurrentState;
            if (s == null) return;
            if (s.Phase==RoundPhase.WritingAnswer && SoyAutor(s))
                online.SubmitAnswer(HostRoom.Proposal(posicion,borrador));
            else if (s.Phase==RoundPhase.Voting && s.OwnVote<0 &&
                     Array.IndexOf(s.AvailablePositions,posicion)>=0)
            {
                elegido = posicion;
                Actualizar();
            }
        }

        private void Boton(string texto, bool activo)
        {
            etiqueta.text = texto;
            accion.interactable = activo;
        }

        private void Actualizar()
        {
            if (!enlazado || online == null) return;
            var s = online.CurrentState;
            bool lobby = s != null && s.Phase == RoundPhase.Lobby;
            Mostrar(MainMenu,s==null);
            Mostrar(Background,fondoActivo);
            Mostrar(Lobby,lobby);
            Mostrar(Gameplay,s!=null && !lobby);
            if (s==null || lobby)
            {
                nivel = etapa = elegido = -1;
                if (lobby)
                {
                    people.text = "Jugadores: " + s.Players.Length + "/" + HostRoom.MaxPlayers;
                    Code.text = online.IsLocalRoom ? "Sala local" : online.RoomCode;
                    if (copiar != null) copiar.interactable = PuedeCopiar;
                    if (salir != null) salir.interactable = !online.IsClosing;
                    comenzar.interactable = s.IsHost && s.Players.Length >= 2 && !online.IsBusy && !online.IsClosing;
                    if (perfiles != null) perfiles.Pintar(s.Players);
                }
                else
                {
                    InputFieldUser.interactable = Create.interactable = Join.interactable = Disponible;
                    InputFieldCode.interactable = Disponible && !Local;
                    if (playersInfo != null)
                        playersInfo.text = online.IsBusy ? "Conectando…" : online.IsClosing ? "Cerrando sala…" :
                            string.IsNullOrEmpty(online.LastError) ? infoOriginal : online.LastError;
                }
                return;
            }
            if (nivel!=s.Round)
            {
                nivel=s.Round;
                borrador="";
                entrada.SetTextWithoutNotify("");
            }
            if (etapa!=s.Stage) { etapa=s.Stage; elegido=-1; }
            bool votando=s.Phase==RoundPhase.Voting;
            bool colocando=s.Phase==RoundPhase.WritingAnswer;
            bool libre=s.Phase==RoundPhase.WaitingForPlacement;
            bool autor=SoyAutor(s);
            bool votar=votando && s.OwnVote<0;
            Title.text="Nivel "+s.Round;
            Question.text=s.Question.Text.Replace(" Tu número", "\n\nTu número");
            Posibilidad0.text="0 · "+s.Question.Low;
            Posibilidad100.text="100 · "+s.Question.High;
            NUMBER.text=s.OwnNumber.ToString();
            Mostrar(ToType,libre && s.CanPlace);
            Mostrar(ToVote,!libre || !s.CanPlace);
            entrada.interactable=libre && s.CanPlace;
            Mostrar(peopleWhoVoted.gameObject,votando);
            peopleWhoVoted.text=votando ? $"{s.VotesReceived} de {s.VotesNeeded} votos" : "";
            CardsBoard.Pintar(s,(colocando && autor) || votar,votando ? (votar ? elegido : s.OwnVote) : -1);
            Autor.text="";
            switch (s.Phase)
            {
                case RoundPhase.WaitingForPlacement:
                    Answer.text="Tu carta ya está en la mesa";
                    Boton(s.CanPlace ? "Publicar respuesta" : "Esperando…",s.CanPlace && Valida());
                    break;
                case RoundPhase.WritingAnswer:
                    Answer.text=autor ? borrador : s.ActivePlayerName+" está eligiendo posición";
                    Autor.text=autor ? "Pulsa un + para publicar y votar" : "";
                    Boton(autor ? "Cancelar" : "Publicar respuesta",autor);
                    break;
                case RoundPhase.Voting:
                    Answer.text=s.PendingAnswer;
                    Autor.text="Por "+s.ActivePlayerName;
                    if (s.IsRunoff) Title.text+=" · Desempate";
                    Boton("Confirmar voto",votar && elegido>=0);
                    break;
                case RoundPhase.ReadyToReveal:
                    Answer.text="Todas las cartas colocadas";
                    Boton("Revelar cartas",s.IsHost);
                    break;
                case RoundPhase.Results:
                    Answer.text=s.RoundWon ? "¡Orden correcto!" : "Hay cartas fuera de orden";
                    Boton("Siguiente ronda",s.IsHost);
                    break;
            }
        }
    }
}
