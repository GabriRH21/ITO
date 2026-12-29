using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OrdenOnline
{
    // Network contract. Never serialize the host itself.
    internal sealed class HostRoom
    {
        internal const int MaxPlayers = 12, MinPlayers = 2, MaxName = 24,
            MaxAnswer = 100, MaxQuestion = 300, MaxScale = 60;
        private sealed class Player
        {
            public ulong Id;
            public string Name;
            public int Number;
            public int ColorIndex, FaceIndex;
            public string Answer;
        }

        private readonly ulong hostId;
        private readonly Random random;
        private readonly List<Player> players = new List<Player>();
        private readonly List<Player> board = new List<Player>();
        private readonly Dictionary<ulong,int> votes = new Dictionary<ulong,int>();
        private Player owner;
        private string answer = "", notice = "";
        private int[] slots = Array.Empty<int>();
        private RoundQuestion question = new RoundQuestion("", "", "");
        private int round, revision;
        private int proposedPosition = -1;
        private bool runoff, won;
        public int Stage { get; private set; }
        public RoundPhase Phase { get; private set; } = RoundPhase.Lobby;
        public int PlayerCount => players.Count;
        public IEnumerable<ulong> PlayerIds => players.Select(p => p.Id).ToArray();
        public HostRoom(ulong owner, Random rng = null)
        {
            hostId = owner;
            random = rng ?? new Random();
        }

        internal static bool TryText(string value, int max, bool allowEmpty, out string clean)
        {
            clean = (value ?? "").Trim();
            if ((!allowEmpty && clean.Length == 0) || clean.Length > max) return false;
            for (int i=0; i<clean.Length; i++)
            {
                char c = clean[i];
                if (char.IsControl(c) || c == '<' || c == '>' || c == '\u2028' || c == '\u2029') return false;
                if (char.IsHighSurrogate(c))
                {
                    if (++i >= clean.Length || !char.IsLowSurrogate(clean[i])) return false;
                }
                else if (char.IsLowSurrogate(c)) return false;
            }
            return true;
        }

        public bool Contains(ulong id) => players.Any(p => p.Id == id);
        public bool CanJoin(string suggestedName, out string name, out string error)
        {
            bool valid = TryText(suggestedName, MaxName, false, out name);
            string candidate = name;
            if (!valid) error = "Escribe un nombre válido de hasta 24 caracteres.";
            else if (Phase != RoundPhase.Lobby) error = "La ronda ya ha empezado.";
            else if (PlayerCount >= MaxPlayers) error = "Sala llena.";
            else if (players.Any(p => string.Equals(candidate,p.Name,StringComparison.OrdinalIgnoreCase)))
                error = "Ese nombre ya está ocupado.";
            else { error = ""; return true; }
            return false;
        }
        public bool AddPlayer(ulong id, string name, out string error)
        {
            if (Contains(id)) { error = ""; return true; }
            if (!CanJoin(name, out string clean, out error)) return false;
            // Only the host assigns appearance. Departures free slots without reshuffling.
            var colors = Enumerable.Range(0, MaxPlayers).Except(players.Select(p => p.ColorIndex)).ToArray();
            var faces = Enumerable.Range(0, MaxPlayers).Except(players.Select(p => p.FaceIndex)).ToArray();
            players.Add(new Player {
                Id=id, Name=clean, ColorIndex=colors[random.Next(colors.Length)],
                FaceIndex=faces[random.Next(faces.Length)]
            });
            notice = clean + " se ha unido.";
            revision++;
            return true;
        }
        public bool RemovePlayer(ulong id)
        {
            var p = players.Find(x => x.Id == id);
            if (p == null) return false;
            players.Remove(p);
            if (Phase != RoundPhase.Lobby)
            {
                Reset();
                notice = p.Name + " se desconectó. Ronda cancelada.";
            }
            else notice = p.Name + " ha salido.";
            revision++;
            return true;
        }

        private void Next(RoundPhase phase, string message = "")
        {
            Phase = phase;
            Stage++;
            notice = message;
        }
        private void ClearTurn()
        {
            proposedPosition = -1;
            owner = null;
            answer = "";
            votes.Clear();
            slots = Array.Empty<int>();
            runoff = false;
        }
        private void Reset()
        {
            ClearTurn();
            board.Clear();
            won = false;
            question = new RoundQuestion("", "", "");
            foreach (var p in players) { p.Number=0; p.Answer=null; }
            Next(RoundPhase.Lobby);
        }

        // Send the clue and slot together using SubmitAnswer.
        // Split once to allow colons inside a clue.
        public static string Proposal(int slot, string text) =>
            slot.ToString(CultureInfo.InvariantCulture) + ":" + text;

        public string Apply(ulong sender, RoomAction action)
        {
            var p = players.Find(x => x.Id == sender);
            if (p == null || action == null) return "Jugador desconocido.";
            if (action.Stage != Stage) return "El turno ha cambiado.";
            bool host = sender == hostId;
            switch (action.Kind)
            {
                case ActionKind.StartRound:
                    if (!host || (Phase != RoundPhase.Lobby && Phase != RoundPhase.Results))
                        return "El anfitrión debe iniciar la ronda desde el lobby o los resultados.";
                    if (PlayerCount < 2) return "Se necesitan dos jugadores.";
                    var q = action.Question;
                    string title = (q?.Text ?? "").Replace("\r\n","\n").Trim();
                    if (title.Length == 0 || title.Length > MaxQuestion ||
                        !TryText(title.Replace('\n',' '),MaxQuestion,false,out _) ||
                        !TryText(q.Low,MaxScale,false,out string low) ||
                        !TryText(q.High,MaxScale,false,out string high)) return "Pregunta o escala no válida.";
                    Reset();
                    question = new RoundQuestion(title, low, high);
                    round++;
                    var deck = Enumerable.Range(1,100).ToArray();
                    for (int i=0; i<players.Count; i++)
                    {
                        int pick = random.Next(i,deck.Length);
                        players[i].Number = deck[pick];
                        deck[pick] = deck[i];
                    }
                    Next(RoundPhase.WaitingForPlacement);
                    break;
                case ActionKind.Place:
                    if (Phase != RoundPhase.WaitingForPlacement || p.Answer != null)
                        return "Ya se ha reservado el turno o has colocado tu carta.";
                    owner = p;
                    Next(RoundPhase.WritingAnswer);
                    break;
                case ActionKind.SubmitAnswer:
                    if (Phase != RoundPhase.WritingAnswer || owner != p) return "No es tu turno.";
                    string packet = action.Answer ?? "";
                    int split = packet.IndexOf(':');
                    if (split < 1 || split > 2 ||
                        !int.TryParse(packet.Substring(0,split),NumberStyles.None,CultureInfo.InvariantCulture,out int slot)
                        || slot < 0 || slot > board.Count) return "Elige un hueco válido.";
                    if (!TryText(packet.Substring(split+1),MaxAnswer,false,out string clean))
                        return "Escribe una respuesta válida de hasta 100 caracteres.";
                    // A tie reopens placement only. Keep the original clue on the host.
                    if (!runoff) answer = clean;
                    slots = Enumerable.Range(0,board.Count+1).ToArray();
                    proposedPosition = slot;
                    votes.Add(sender,slot);
                    Next(RoundPhase.Voting);
                    break;
                case ActionKind.Vote:
                    if (Phase != RoundPhase.Voting || !slots.Contains(action.Position))
                        return "Ese hueco no está disponible.";
                    if (votes.ContainsKey(sender)) return "Ya has votado.";
                    votes.Add(sender,action.Position);
                    if (votes.Count == players.Count) Resolve();
                    break;
                case ActionKind.CancelPlacement:
                    if (Phase != RoundPhase.WritingAnswer || (!host && p != owner))
                        return "No puedes cancelar esta propuesta.";
                    ClearTurn();
                    Next(RoundPhase.WaitingForPlacement);
                    break;
                case ActionKind.Reveal:
                    if (!host || Phase != RoundPhase.ReadyToReveal) return "No se puede revelar todavía.";
                    won = true;
                    for (int i=1;i<board.Count;i++) if (board[i-1].Number >= board[i].Number) won=false;
                    Next(RoundPhase.Results);
                    break;
                case ActionKind.Lobby:
                    if (!host) return "Solo el anfitrión puede volver al lobby.";
                    Reset();
                    break;
                default: return "Acción no disponible en esta versión.";
            }
            revision++;
            return null;
        }
        private void Resolve()
        {
            var groups = votes.Values.GroupBy(i=>i).ToArray();
            int best = groups.Max(g=>g.Count());
            slots = groups.Where(g=>g.Count()==best).Select(g=>g.Key).OrderBy(i=>i).ToArray();
            if (slots.Length > 1)
            {
                votes.Clear();
                proposedPosition = -1;
                slots = Enumerable.Range(0, board.Count + 1).ToArray();
                runoff = true;
                Next(RoundPhase.WritingAnswer, "Empate. El autor vuelve a elegir posición.");
                return;
            }
            owner.Answer = answer;
            board.Insert(slots[0],owner);
            ClearTurn();
            Next(board.Count==players.Count ? RoundPhase.ReadyToReveal : RoundPhase.WaitingForPlacement);
        }

        private static string Id(ulong value) => value.ToString(CultureInfo.InvariantCulture);
        public RoomSnapshot SnapshotFor(ulong receiver)
        {
            var local = players.Find(x=>x.Id==receiver);
            var counts = Phase == RoundPhase.Voting ? new int[board.Count + 1] : Array.Empty<int>();
            if (Phase == RoundPhase.Voting)
                foreach (int position in votes.Values) counts[position]++;
            return new RoomSnapshot {
                ProposedPosition = Phase == RoundPhase.Voting ? proposedPosition : -1,
                VotesByPosition = counts,
                LocalPlayerId=Id(receiver), IsHost=receiver==hostId, Phase=Phase, Stage=Stage,
                Round=round, Revision=revision, Question=new RoundQuestion(question.Text,question.Low,question.High),
                Players=players.Select(x=>new PlayerView {Id=Id(x.Id),Name=x.Name,IsHost=x.Id==hostId,
                    ColorIndex=x.ColorIndex, FaceIndex=x.FaceIndex, HasPlaced=x.Answer!=null}).ToArray(),
                Board=board.Select(x=>new CardView {PlayerId=Id(x.Id),PlayerName=x.Name,Answer=x.Answer,
                    Number=Phase==RoundPhase.Results ? x.Number : 0}).ToArray(),
                ActivePlayerId=owner==null ? "" : Id(owner.Id), ActivePlayerName=owner?.Name ?? "",
                PendingAnswer=answer, OwnNumber=local?.Number ?? 0,
                CanPlace=Phase==RoundPhase.WaitingForPlacement && local!=null && local.Answer==null,
                AvailablePositions=(int[])slots.Clone(), VotesReceived=votes.Count, VotesNeeded=PlayerCount,
                OwnVote=votes.TryGetValue(receiver,out int vote) ? vote : -1,
                IsRunoff=runoff, RoundWon=Phase==RoundPhase.Results && won, Notice=notice
            };
        }
    }
}
