using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OrdenOnline
{
    // Attach to Online, OUTSIDE MainMenu.
    public sealed class OnlineTestPanel : MonoBehaviour
    {
        [Header("Canvas · MainMenu")]
        [SerializeField, InspectorName("MainMenu")] private GameObject MainMenu;
        [SerializeField, InspectorName("InputField User")] private TMP_InputField InputFieldUser;
        [SerializeField, InspectorName("InputFieldCode")] private TMP_InputField InputFieldCode;
        [SerializeField, InspectorName("Create")] private Button Create;
        [SerializeField, InspectorName("Join")] private Button Join;
        [SerializeField, InspectorName("Exit Button")] private Button exitButton;

        [Header("Optional")]
        [SerializeField, InspectorName("playersInfo")] private TMP_Text playersInfo;
        [SerializeField, InspectorName("Background")] private GameObject Background;
        [SerializeField, InspectorName("Settings")] private Button Settings;
        [SerializeField, InspectorName("HowToLogo")] private Button HowToLogo;
        [SerializeField, InspectorName("HowToText")] private Button HowToText;
        [SerializeField] private UnityEvent onSettings = new UnityEvent();
        [SerializeField] private UnityEvent onHowTo = new UnityEvent();

        [Header("Connection and gameplay")]
        [Tooltip("Enable for local play. Web always uses Relay.")]
        [UnityEngine.Serialization.FormerlySerializedAs("modoLocal")]
        [SerializeField] private bool localMode = false;

        [Header("Settings popup")]
        [SerializeField] private GameObject settingsMenu;
        [SerializeField] private Button lobbySettingsButton;
        [SerializeField] private Button menuLeaveButton;
        private readonly HashSet<Button> settingsButtons = new HashSet<Button>();
        private Button dismissButton;
        private GameObject currentScreen;

        [Header("Canvas · LOBBY")]
        [SerializeField, InspectorName("LOBBY")] private GameObject Lobby;
        [SerializeField, InspectorName("people")] private TMP_Text people;
        [SerializeField, InspectorName("Code")] private TMP_Text Code;
        [UnityEngine.Serialization.FormerlySerializedAs("comenzar")]
        [SerializeField, InspectorName("StartButton")] private Button startButton;
        [UnityEngine.Serialization.FormerlySerializedAs("perfiles")]
        [SerializeField, InspectorName("PlayersContainer")] private LobbyUI profiles;
        [UnityEngine.Serialization.FormerlySerializedAs("copiar")]
        [SerializeField, InspectorName("CopyButton")] private Button copyButton;
        [UnityEngine.Serialization.FormerlySerializedAs("salir")]
        [SerializeField, InspectorName("Lobby Leave Button")] private Button leaveButton;

        [Header("Canvas · GamePlayScene")]
        [SerializeField, InspectorName("GamePlayScene")] private GameObject Gameplay;
        [SerializeField, InspectorName("Title")] private TMP_Text Title;
        [SerializeField, InspectorName("Question")] private TMP_Text Question;
        [UnityEngine.Serialization.FormerlySerializedAs("Posibilidad0")]
        [SerializeField, InspectorName("Low Label")] private TMP_Text lowLabel;
        [UnityEngine.Serialization.FormerlySerializedAs("Posibilidad100")]
        [SerializeField, InspectorName("High Label")] private TMP_Text highLabel;
        [SerializeField, InspectorName("CardsBoard")] private BoardUI CardsBoard;
        [SerializeField, InspectorName("NUMBER")] private TMP_Text NUMBER;
        [SerializeField, InspectorName("ToVote")] private GameObject ToVote;
        [SerializeField, InspectorName("Answer")] private TMP_Text Answer;
        [UnityEngine.Serialization.FormerlySerializedAs("Autor")]
        [SerializeField, InspectorName("Author")] private TMP_Text authorLabel;
        [SerializeField, InspectorName("ToType")] private GameObject ToType;
        [UnityEngine.Serialization.FormerlySerializedAs("entrada")]
        [SerializeField, InspectorName("InputField (TMP)")] private TMP_InputField answerInput;
        [UnityEngine.Serialization.FormerlySerializedAs("accion")]
        [SerializeField, InspectorName("ConfirmatioUploadButton")] private Button actionButton;
        [UnityEngine.Serialization.FormerlySerializedAs("etiqueta")]
        [SerializeField, InspectorName("ConfirmatioUploadButton / Text (TMP)")] private TMP_Text actionLabel;
        [SerializeField, InspectorName("peopleWhoVoted")] private TMP_Text peopleWhoVoted;
        [UnityEngine.Serialization.FormerlySerializedAs("ajustesPartida")]
        [SerializeField, InspectorName("Gameplay Settings Button")] private Button gameplaySettingsButton;

        private readonly QuestionBank questionBank = new QuestionBank();
        private int selectedIndex = -1, stage = -1, roundNumber = -1;
        private string draft = "";
        private bool IsConfigured => Lobby != null && people != null && Code != null && startButton != null &&
            Gameplay != null && Title != null && Question != null && lowLabel != null &&
            highLabel != null && CardsBoard != null && CardsBoard.IsConfigured && NUMBER != null &&
            ToVote != null && Answer != null && authorLabel != null && ToType != null && answerInput != null &&
            actionButton != null && actionLabel != null && peopleWhoVoted != null;

        private OnlineManager online;
        private string originalInfo;
        private bool backgroundVisible;
        private bool bound;
        private int lastQuestionIndex = -1;
        private bool UseLocalMode
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                return localMode;
#endif
            }
        }

        private void Awake()
        {
            originalInfo = playersInfo != null ? playersInfo.text : "";
            backgroundVisible = Background != null && Background.activeSelf;
        }

        private void OnEnable() => Bind();
        private void Start()
        {
            Bind();
            if (!bound)
                Debug.LogError("OnlineTestPanel: revisa OnlineManager y las referencias de MainMenu, LOBBY, GamePlayScene, BoardUI y CardUI. Pon el script en Online, fuera de los paneles.", this);
        }

        private void Bind()
        {
            if (!IsConfigured || bound || OnlineManager.Instance == null || MainMenu == null ||
                InputFieldUser == null || InputFieldCode == null || Create == null || Join == null ||
                transform.IsChildOf(MainMenu.transform) ||
                (Lobby != null && transform.IsChildOf(Lobby.transform)) ||
                (Gameplay != null && transform.IsChildOf(Gameplay.transform))) return;
            online = OnlineManager.Instance;
            bound = true;
            Create.onClick.AddListener(CreateSession);
            Join.onClick.AddListener(JoinSession);
            if (exitButton != null) exitButton.onClick.AddListener(QuitGame);
            InputFieldUser.onValueChanged.AddListener(OnInputChanged);
            InputFieldCode.onValueChanged.AddListener(OnInputChanged);
            BindSettings();
            if (HowToLogo != null) HowToLogo.onClick.AddListener(ShowHelp);
            if (HowToText != null && HowToText != HowToLogo) HowToText.onClick.AddListener(ShowHelp);
            startButton.onClick.AddListener(OpenRoundPanel);
            if (copyButton != null) copyButton.onClick.AddListener(CopyRoomCode);
            if (leaveButton != null) leaveButton.onClick.AddListener(LeaveRoom);
            if (profiles == null || leaveButton == null || copyButton == null)
                Debug.LogWarning("Revisa PlayersContainer, CopyButton y Button (Salir) en OnlineTestPanel.", this);
            actionButton.onClick.AddListener(HandleAction);
            answerInput.characterLimit = 96;
            answerInput.onValueChanged.AddListener(OnAnswerChanged);
            CardsBoard.Selected += SelectSlot;
            Answer.richText = authorLabel.richText = false;
            online.OnError += ShowError;
            online.OnConnectionChanged += Refresh;
            online.OnStateChanged += OnRoomChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (!bound) return;
            DestroyRoundPanel();
            bound = false;
            if (copyButton != null) copyButton.onClick.RemoveListener(CopyRoomCode);
            if (leaveButton != null) leaveButton.onClick.RemoveListener(LeaveRoom);
            if (startButton != null) startButton.onClick.RemoveListener(OpenRoundPanel);
            if (actionButton != null) actionButton.onClick.RemoveListener(HandleAction);
            if (answerInput != null) answerInput.onValueChanged.RemoveListener(OnAnswerChanged);
            if (CardsBoard != null) CardsBoard.Selected -= SelectSlot;
            if (exitButton != null) exitButton.onClick.RemoveListener(QuitGame);
            if (Create != null) Create.onClick.RemoveListener(CreateSession);
            if (Join != null) Join.onClick.RemoveListener(JoinSession);
            if (InputFieldUser != null) InputFieldUser.onValueChanged.RemoveListener(OnInputChanged);
            if (InputFieldCode != null) InputFieldCode.onValueChanged.RemoveListener(OnInputChanged);
            UnbindSettings();
            if (HowToLogo != null) HowToLogo.onClick.RemoveListener(ShowHelp);
            if (HowToText != null && HowToText != HowToLogo) HowToText.onClick.RemoveListener(ShowHelp);
            if (online != null)
            {
                online.OnError -= ShowError;
                online.OnConnectionChanged -= Refresh;
                online.OnStateChanged -= OnRoomChanged;
            }
        }

        // Resolve inactive scene objects once. The existing menu keeps its anchors and pivot.
        private void BindSettings()
        {
            if (settingsMenu == null && Lobby.transform.parent != null)
                settingsMenu = Lobby.transform.parent.Find("SettingsMenu")?.gameObject;
            if (lobbySettingsButton == null)
                lobbySettingsButton = Lobby.transform.Find("Tools/Settings")?.GetComponent<Button>();
            if (gameplaySettingsButton == null)
                gameplaySettingsButton = Gameplay.transform.Find("Tools/Settings")?.GetComponent<Button>();
            if (settingsMenu != null)
            {
                if (menuLeaveButton == null)
                    menuLeaveButton = settingsMenu.transform.Find("ExitButton")?.GetComponent<Button>();
                // A hit surface on the root keeps gaps between controls inside the popup.
                var surface = settingsMenu.GetComponent<Graphic>();
                if (surface == null)
                {
                    surface = settingsMenu.AddComponent<Image>();
                    surface.color = Color.clear;
                }
                surface.raycastTarget = true;
                CloseSettings();
            }
            else Debug.LogWarning("Asigna Settings Menu en OnlineTestPanel.", this);

            foreach (var gear in new[] { Settings, lobbySettingsButton, gameplaySettingsButton })
                if (gear != null && settingsButtons.Add(gear)) gear.onClick.AddListener(ToggleSettings);
            if (menuLeaveButton != null && menuLeaveButton != leaveButton)
                menuLeaveButton.onClick.AddListener(LeaveRoom);
        }

        private void UnbindSettings()
        {
            CloseSettings();
            foreach (var gear in settingsButtons)
                if (gear != null) gear.onClick.RemoveListener(ToggleSettings);
            settingsButtons.Clear();
            if (menuLeaveButton != null && menuLeaveButton != leaveButton)
                menuLeaveButton.onClick.RemoveListener(LeaveRoom);
        }

        private void CreateDismissButton()
        {
            // Consume the outside click, including clicks on the gear, before it reaches gameplay.
            var layer = new GameObject("Settings Dismiss Area", typeof(RectTransform), typeof(Image), typeof(Button));
            layer.layer = settingsMenu.layer;
            var rect = (RectTransform)layer.transform;
            rect.SetParent(settingsMenu.transform.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = layer.GetComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            dismissButton = layer.GetComponent<Button>();
            dismissButton.targetGraphic = image;
            dismissButton.transition = Selectable.Transition.None;
            dismissButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dismissButton.onClick.AddListener(CloseSettings);
        }

        public void ToggleSettings()
        {
            if (settingsMenu == null) { onSettings.Invoke(); return; }
            if (settingsMenu.activeSelf) { CloseSettings(); return; }
            if (dismissButton == null) CreateDismissButton();
            dismissButton.transform.SetAsLastSibling();
            dismissButton.gameObject.SetActive(true);
            settingsMenu.transform.SetAsLastSibling();
            settingsMenu.SetActive(true);
            RefreshMenuExit();
            onSettings.Invoke();
        }

        private void RefreshMenuExit()
        {
            if (menuLeaveButton == null) return;
            bool inRoom = online != null && online.InRoom;
            menuLeaveButton.gameObject.SetActive(inRoom);
            menuLeaveButton.interactable = inRoom && !online.IsClosing && !online.IsBusy;
        }

        public void CloseSettings()
        {
            SetVisible(settingsMenu, false);
            if (dismissButton != null) dismissButton.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (dismissButton != null) Destroy(dismissButton.gameObject);
        }

        private void ShowHelp() => onHowTo.Invoke();
        private void CreateSession() => Connect(true);
        private void JoinSession() => Connect(false);
        private bool CanConnect => online != null && !online.IsBusy && !online.IsClosing && !online.InRoom;

        private async void Connect(bool createRoom)
        {
            if (!CanConnect) return;
            string playerName = InputFieldUser.text.Trim();
            string roomCode = InputFieldCode.text.Trim().ToUpperInvariant();
            if (playerName.Length == 0) { ShowError("Escribe tu nombre."); return; }
            if (!createRoom && !UseLocalMode && roomCode.Length == 0) { ShowError("Introduce el código de sala."); return; }
            try
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if (UseLocalMode)
                {
                    if (createRoom) await online.CreateLocalRoom(playerName);
                    else await online.JoinLocalRoom(playerName);
                    return;
                }
#endif
                if (createRoom) await online.CreateRoom(playerName);
                else await online.JoinRoom(roomCode, playerName);
            }
            catch (Exception ex)
            {
                if (this != null && bound) { Refresh(); ShowError(ex.Message); }
            }
        }

        private void QuitGame() {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnInputChanged(string value)
        {
            if (CanConnect && playersInfo != null) playersInfo.text = originalInfo;
        }

        private void ShowError(string message)
        {
            if (quest != null && overlay.activeSelf) { quest.ShowError(message); return; }
            if (playersInfo != null && online != null && !online.InRoom)
            {
                playersInfo.richText = false;
                playersInfo.text = message;
            }
            else Debug.LogWarning(message, this);
        }

        private void OnRoomChanged(RoomSnapshot state) => Refresh();

        private static void SetVisible(GameObject panel, bool visible)
        {
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
        }

        [Header("Next round")]
        [SerializeField] private QuestToolboxUI questToolboxPrefab;
        [SerializeField, Range(0f, 1f)] private float backdropOpacity = 0.62f;
        private QuestToolboxUI quest;
        private GameObject overlay;
        private RoundPhase openedFrom;
        private int openedRound;

        private bool CanChooseRound()
        {
            var s = online?.CurrentState;
            return bound && s != null && s.IsHost && !online.IsClosing && !online.IsBusy &&
                (s.Phase == RoundPhase.Lobby || s.Phase == RoundPhase.Results) &&
                s.Players.Length >= HostRoom.MinPlayers;
        }

        private void OpenRoundPanel()
        {
            if (!CanChooseRound() || (overlay != null && overlay.activeSelf)) return;
            CloseSettings();
            if (overlay == null)
            {
                var canvas = startButton.GetComponentInParent<Canvas>(true);
                if (canvas == null || questToolboxPrefab == null)
                {
                    Debug.LogError("Asigna Quest Toolbox Prefab y revisa el Canvas del lobby.", this);
                    return;
                }
                var parent = canvas.rootCanvas.transform;
                overlay = new GameObject("Quest Overlay", typeof(RectTransform), typeof(Image));
                overlay.layer = parent.gameObject.layer;
                var area = (RectTransform)overlay.transform;
                area.SetParent(parent, false);
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = area.offsetMax = Vector2.zero;
                var shade = overlay.GetComponent<Image>();
                shade.color = new Color(0,0,0,backdropOpacity);
                shade.raycastTarget = true;

                quest = Instantiate(questToolboxPrefab, area, false);
                var rect = (RectTransform)quest.transform;
                var size = rect.rect.size;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f,0.5f);
                rect.sizeDelta = size;
                rect.anchoredPosition = Vector2.zero;
                quest.gameObject.SetActive(true);
                openedFrom = online.CurrentState.Phase;
                openedRound = online.CurrentState.Round;
                if (!quest.Initialize(HideRoundPanel, ChooseRandom, ChooseCustom, questionBank.Count > 0))
                {
                    DestroyRoundPanel();
                    return;
                }
            }
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
            quest.SetAvailable(true);
        }

        // Keep the same instance and draft until the host actually starts or leaves.
        private void HideRoundPanel()
        {
            if (overlay != null) overlay.SetActive(false);
        }

        private void DestroyRoundPanel()
        {
            HideRoundPanel();
            if (overlay != null) Destroy(overlay);
            overlay = null;
            quest = null;
        }

        private void RefreshRoundPanel(RoomSnapshot state)
        {
            if (overlay == null) return;
            if (state == null || !state.IsHost || online.IsClosing ||
                state.Phase != openedFrom || state.Round != openedRound)
                DestroyRoundPanel();
            else quest.SetAvailable(CanChooseRound());
        }

        private void ChooseRandom()
        {
            if (overlay != null && overlay.activeSelf && CanChooseRound()) StartRandomRound();
        }

        private void ChooseCustom(RoundQuestion question)
        {
            if (overlay != null && overlay.activeSelf && CanChooseRound()) online.StartRound(question);
        }

        public void StartRandomRound()
        {
            if (online == null || online.IsClosing || !online.IsHost || questionBank.Count == 0) return;
            var state = online.CurrentState;
            if (state == null || state.Players.Length < 2 ||
                (state.Phase != RoundPhase.Lobby && state.Phase != RoundPhase.Results)) return;
            int total = questionBank.Count;
            bool excludeLast = total > 1 && lastQuestionIndex >= 0 && lastQuestionIndex < total;
            int index = UnityEngine.Random.Range(0, excludeLast ? total - 1 : total);
            if (excludeLast && index >= lastQuestionIndex) index++;
            var question = questionBank.Get(index);
            string title = question.Text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (online.StartRound(new RoundQuestion(title, question.Low, question.High)))
                lastQuestionIndex = index;
        }

        // For manually wired Canvas buttons. Gameplay stays active through Results.
        public void ReturnToLobby()
        {
            if (online != null && online.IsHost) online.ReturnToLobby();
        }

        private bool CanCopy => online != null && !online.IsClosing &&
            online.CurrentState?.Phase == RoundPhase.Lobby && !online.IsLocalRoom &&
            !string.IsNullOrWhiteSpace(online.RoomCode);

        private void CopyRoomCode()
        {
            if (CanCopy) GUIUtility.systemCopyBuffer = online.RoomCode.Trim();
        }

        public void LeaveRoom()
        {
            if (online == null || online.IsClosing || !online.InRoom) return;
            CloseSettings();
            online.LeaveRoom();
            // Connection events finish the transition if shutdown is asynchronous.
            if (this != null && bound) Refresh();
        }

        private static bool IsAuthor(RoomSnapshot s) => s.ActivePlayerId == s.LocalPlayerId;
        private bool IsAnswerValid() => HostRoom.TryText(answerInput.text,96,false,out _);

        private void OnAnswerChanged(string value)
        {
            var s = online.CurrentState;
            if (s != null && s.CanPlace) actionButton.interactable = IsAnswerValid();
        }

        private void HandleAction()
        {
            var s = online.CurrentState;
            if (s == null || !actionButton.interactable) return;
            switch (s.Phase)
            {
                case RoundPhase.WaitingForPlacement:
                    if (!s.CanPlace || !IsAnswerValid()) return;
                    draft = answerInput.text.Trim();
                    online.RequestPlaceCard();
                    break;
                case RoundPhase.WritingAnswer:
                    if (IsAuthor(s)) online.CancelPlacement();
                    break;
                case RoundPhase.Voting:
                    if (selectedIndex>=0 && s.OwnVote<0) online.VotePosition(selectedIndex);
                    break;
                case RoundPhase.ReadyToReveal:
                    if (s.IsHost) online.RevealCards();
                    break;
                case RoundPhase.Results:
                    OpenRoundPanel();
                    break;
            }
        }

        private void SelectSlot(int position)
        {
            if (!bound) return;
            var s = online.CurrentState;
            if (s == null) return;
            if (s.Phase==RoundPhase.WritingAnswer && IsAuthor(s))
                online.SubmitAnswer(HostRoom.Proposal(position,draft));
            else if (s.Phase==RoundPhase.Voting && s.OwnVote<0 &&
                     Array.IndexOf(s.AvailablePositions,position)>=0)
            {
                selectedIndex = position;
                Refresh();
            }
        }

        private void SetActionButton(string text, bool enabledState)
        {
            actionLabel.text = text;
            actionButton.interactable = enabledState;
        }

        private void Refresh()
        {
            if (!bound || online == null) return;
            var s = online.CurrentState;
            RefreshRoundPanel(s);
            bool lobby = s != null && s.Phase == RoundPhase.Lobby;
            var nextScreen = s == null ? MainMenu : lobby ? Lobby : Gameplay;
            if (currentScreen != nextScreen || online.IsClosing) CloseSettings();
            currentScreen = nextScreen;
            if (settingsMenu != null && settingsMenu.activeSelf) RefreshMenuExit();
            SetVisible(MainMenu,s==null);
            SetVisible(Background,backgroundVisible);
            SetVisible(Lobby,lobby);
            SetVisible(Gameplay,s!=null && !lobby);
            if (s==null || lobby)
            {
                roundNumber = stage = selectedIndex = -1;
                if (lobby)
                {
                    people.text = "Jugadores: " + s.Players.Length + "/" + HostRoom.MaxPlayers;
                    Code.text = online.IsLocalRoom ? "Sala local" : online.RoomCode;
                    if (copyButton != null) copyButton.interactable = CanCopy;
                    if (leaveButton != null) leaveButton.interactable = !online.IsClosing;
                    startButton.interactable = s.IsHost && s.Players.Length >= 2 && !online.IsBusy && !online.IsClosing;
                    if (profiles != null) profiles.Render(s.Players);
                }
                else
                {
                    InputFieldUser.interactable = Create.interactable = Join.interactable = CanConnect;
                    InputFieldCode.interactable = CanConnect && !UseLocalMode;
                    if (playersInfo != null)
                        playersInfo.text = online.IsBusy ? "Conectando…" : online.IsClosing ? "Cerrando sala…" :
                            string.IsNullOrEmpty(online.LastError) ? originalInfo : online.LastError;
                }
                return;
            }
            if (roundNumber!=s.Round)
            {
                roundNumber=s.Round;
                draft="";
                answerInput.SetTextWithoutNotify("");
            }
            if (stage!=s.Stage) { stage=s.Stage; selectedIndex=-1; }
            bool voting=s.Phase==RoundPhase.Voting;
            bool placing=s.Phase==RoundPhase.WritingAnswer;
            bool waiting=s.Phase==RoundPhase.WaitingForPlacement;
            bool isAuthor=IsAuthor(s);
            bool canVote=voting && s.OwnVote<0;
            Title.text="Nivel "+s.Round;
            Question.text=s.Question.Text.Replace(" Tu número", "\n\nTu número");
            lowLabel.text="0 · "+s.Question.Low;
            highLabel.text="100 · "+s.Question.High;
            NUMBER.text=s.OwnNumber.ToString();
            SetVisible(ToType,waiting && s.CanPlace);
            SetVisible(ToVote,!waiting || !s.CanPlace);
            answerInput.interactable=waiting && s.CanPlace;
            SetVisible(peopleWhoVoted.gameObject,voting);
            peopleWhoVoted.text=voting ? $"{s.VotesReceived} de {s.VotesNeeded} votos" : "";
            CardsBoard.Render(s,(placing && isAuthor) || canVote,voting ? (canVote ? selectedIndex : s.OwnVote) : -1, profiles);
            authorLabel.text="";
            switch (s.Phase)
            {
                case RoundPhase.WaitingForPlacement:
                    Answer.text="Tu carta ya está en la mesa";
                    SetActionButton(s.CanPlace ? "Publicar respuesta" : "Esperando…",s.CanPlace && IsAnswerValid());
                    break;
                case RoundPhase.WritingAnswer:
                    Answer.text=isAuthor ? draft : s.ActivePlayerName+" está eligiendo posición";
                    authorLabel.text=isAuthor ? "Pulsa un + para publicar y votar" : "";
                    SetActionButton(isAuthor ? "Cancelar" : "Publicar respuesta",isAuthor);
                    break;
                case RoundPhase.Voting:
                    Answer.text=s.PendingAnswer;
                    authorLabel.text="Por "+s.ActivePlayerName;
                    if (s.IsRunoff) Title.text+=" · Desempate";
                    SetActionButton("Confirmar voto",canVote && selectedIndex>=0);
                    break;
                case RoundPhase.ReadyToReveal:
                    Answer.text="Todas las cartas colocadas";
                    SetActionButton("Revelar cartas",s.IsHost);
                    break;
                case RoundPhase.Results:
                    Answer.text=s.RoundWon ? "¡Orden correcto!" : "Hay cartas fuera de orden";
                    SetActionButton("Siguiente ronda",s.IsHost);
                    break;
            }
        }
    }
}
