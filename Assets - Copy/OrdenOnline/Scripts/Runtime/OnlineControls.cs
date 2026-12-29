using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace OrdenOnline
{
    // Put this on a persistent UI root, outside panels you hide.
    // Supports Unity UI and TMP without taking a package dependency on either.
    public sealed class OnlineControls : MonoBehaviour
    {
        public string PlayerName = "";
        public string Code = "";
        public string Answer = "";
        public RoundQuestion Question = new RoundQuestion("¿Qué animal es más peligroso?", "Inofensivo", "Muy peligroso");

        public UnityEvent<string> RoomCodeChanged = new UnityEvent<string>();
        public UnityEvent<string> PlayersChanged = new UnityEvent<string>();
        public UnityEvent<string> NumberChanged = new UnityEvent<string>();
        public UnityEvent<string> QuestionChanged = new UnityEvent<string>();
        public UnityEvent<string> AnswerChanged = new UnityEvent<string>();
        public UnityEvent<string> BoardChanged = new UnityEvent<string>();
        public UnityEvent<string> StatusChanged = new UnityEvent<string>();
        public UnityEvent<bool> CanConnect = new UnityEvent<bool>();
        public UnityEvent<bool> CanStart = new UnityEvent<bool>();
        public UnityEvent<bool> CanPlace = new UnityEvent<bool>();
        public UnityEvent<bool> CanPublish = new UnityEvent<bool>();
        public UnityEvent<bool> CanOpenVote = new UnityEvent<bool>();
        public UnityEvent<bool> CanReveal = new UnityEvent<bool>();
        private OnlineManager manager;
        private void OnEnable() => Bind();
        private void Start() => Bind();
        private void Bind()
        {
            if (manager != null || OnlineManager.Instance == null) return;
            manager = OnlineManager.Instance;
            manager.OnStateChanged += Render;
            manager.OnConnectionChanged += Refresh;
            manager.OnError += ShowError;
            Refresh();
        }
        private void OnDisable()
        {
            if (manager == null) return;
            manager.OnStateChanged -= Render;
            manager.OnConnectionChanged -= Refresh;
            manager.OnError -= ShowError;
            manager = null;
        }
        private void ShowError(string reason) => StatusChanged.Invoke(reason);
        private void Refresh() => Render(manager.CurrentState);
        private void Render(RoomSnapshot s)
        {
            bool host = s != null && s.IsHost;
            bool writing = s != null && s.Phase == RoundPhase.WritingAnswer &&
                           s.ActivePlayerId == s.LocalPlayerId;
            CanConnect.Invoke(s == null && !manager.IsBusy && !manager.IsClosing);
            CanStart.Invoke(host && s.Players.Length >= 2 &&
                (s.Phase == RoundPhase.Lobby || s.Phase == RoundPhase.Results));
            CanPlace.Invoke(s != null && s.CanPlace);
            CanPublish.Invoke(writing);
            CanOpenVote.Invoke(host && s.Phase == RoundPhase.Discussion);
            CanReveal.Invoke(host && s.Phase == RoundPhase.ReadyToReveal);
            RoomCodeChanged.Invoke(s == null ? "" : manager.RoomCode);
            PlayersChanged.Invoke(s == null ? "" : string.Join(", ", s.Players.Select(p => p.Name)));
            NumberChanged.Invoke(s == null || s.OwnNumber == 0 ? "" : s.OwnNumber.ToString());
            QuestionChanged.Invoke(s?.Question?.Text ?? "");
            AnswerChanged.Invoke(s == null || string.IsNullOrEmpty(s.PendingAnswer)
                ? "" : s.ActivePlayerName + " · " + s.PendingAnswer);
            BoardChanged.Invoke(s == null ? "" : string.Join("\n", s.Board.Select(c =>
                c.PlayerName + " · " + c.Answer + " · " + (c.Number == 0 ? "?" : c.Number.ToString()))));
            string message = s == null ? (manager.IsBusy ? "Conectando…" : "Sin conexión") :
                s.Phase == RoundPhase.Results ? (s.RoundWon ? "Orden correcto" : "Orden incorrecto") :
                s.Phase == RoundPhase.Voting ? $"Votos {s.VotesReceived}/{s.VotesNeeded}" :
                s.Phase.ToString();
            StatusChanged.Invoke(string.IsNullOrEmpty(manager.LastError) ? message : manager.LastError);
        }

        public void SetName(string value) => PlayerName = value;
        public void SetCode(string value) => Code = value;
        public void SetAnswer(string value) => Answer = value;
        public async void Create() { if (manager != null) await manager.CreateRoom(PlayerName); }
        public async void Join() { if (manager != null) await manager.JoinRoom(Code, PlayerName); }
        public void StartRound() => manager?.StartRound(Question);
        public void Place() => manager?.RequestPlaceCard();
        public void Publish() => manager?.SubmitAnswer(Answer);
        public void OpenVote() => manager?.StartVoting();
        public void Vote(int index) => manager?.VotePosition(index);
        public void DiscussAgain() => manager?.ReopenDiscussion();
        public void CancelPlacement() => manager?.CancelPlacement();
        public void Reveal() => manager?.RevealCards();
        public void Lobby() => manager?.ReturnToLobby();
        public void Leave() => manager?.LeaveRoom();
    }
}
