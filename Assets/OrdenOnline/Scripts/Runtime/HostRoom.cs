using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OrdenOnline
{
    // Pure C# rules. Only the host owns an instance. Never serialize this class.
    internal sealed class HostRoom
    {
        internal const int MaxPlayers = 12;
        internal const int MinPlayers = 2;
        internal const int MaxName = 24;
        internal const int MaxAnswer = 100;
        internal const int MaxQuestion = 180;
        internal const int MaxScale = 60;

        private sealed class Player
        {
            public ulong Id;
            public string Name;
            public int Number;
            public bool Placed;
        }

        private sealed class Card
        {
            public ulong Owner;
            public string Name;
            public string Answer;
            public int Number;
        }

        private readonly ulong hostId;
        private readonly Random random;
        private readonly List<Player> players = new List<Player>();
        private readonly List<Card> board = new List<Card>();
        private readonly Dictionary<ulong, int> votes = new Dictionary<ulong, int>();
        private int[] positions = Array.Empty<int>();
        private RoundQuestion question = new RoundQuestion("", "", "");
        private ulong? active;
        private string pendingAnswer = "";
        private bool runoff, won;
        private int round, stage, revision;
        private string notice = "";

        public RoundPhase Phase { get; private set; } = RoundPhase.Lobby;
        public int Stage => stage;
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
            if ((!allowEmpty && clean.Length == 0) || clean.Length > max)
                return false;
            // Keep public strings single-line; UI should still disable rich text.
            for (int i = 0; i < clean.Length; i++)
            {
                char c = clean[i];
                if (char.IsControl(c) || c == '<' || c == '>') return false;
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 >= clean.Length || !char.IsLowSurrogate(clean[++i])) return false;
                }
                else if (char.IsLowSurrogate(c)) return false;
            }
            return true;
        }

        public bool Contains(ulong id) => players.Any(p => p.Id == id);

        public bool CanJoin(string suggestedName, out string name, out string error)
        {
            if (!TryText(suggestedName, MaxName, false, out name))
            {
                error = "El nombre debe contener entre 1 y 24 caracteres válidos.";
                return false;
            }
            if (Phase != RoundPhase.Lobby) { error = "La ronda ya ha empezado."; return false; }
            if (players.Count >= MaxPlayers) { error = "La sala está llena."; return false; }
            string candidate = name;
            if (players.Any(p => string.Equals(p.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            { error = "Ese nombre ya está ocupado."; return false; }
            error = "";
            return true;
        }

        public bool AddPlayer(ulong id, string name, out string error)
        {
            if (Contains(id)) { error = ""; return true; }
            if (!CanJoin(name, out string clean, out error)) return false;
            players.Add(new Player { Id = id, Name = clean });
            notice = clean + " se ha unido.";
            revision++;
            return true;
        }

        public bool RemovePlayer(ulong id)
        {
            var player = players.Find(p => p.Id == id);
            if (player == null) return false;
            players.Remove(player);
            if (Phase != RoundPhase.Lobby)
            {
                // A missing participant cannot leave a turn or vote blocked.
                ResetRound();
                notice = player.Name + " se ha desconectado. Ronda cancelada.";
            }
            else notice = player.Name + " ha salido.";
            revision++;
            return true;
        }

        private void Transition(RoundPhase next)
        {
            Phase = next;
            stage++;
            notice = "";
        }

        private void ResetRound()
        {
            board.Clear();
            ClearPending();
            question = new RoundQuestion("", "", "");
            foreach (var p in players) { p.Number = 0; p.Placed = false; }
            won = false;
            Transition(RoundPhase.Lobby);
        }

        private void ClearPending()
        {
            active = null;
            pendingAnswer = "";
            votes.Clear();
            positions = Array.Empty<int>();
            runoff = false;
        }

        public string Apply(ulong sender, RoomAction action)
        {
            Player p = players.Find(player => player.Id == sender);
            if (p == null || action == null) return "Jugador no reconocido.";
            if (action.Stage != stage) return "La fase ya ha cambiado. Inténtalo otra vez.";
            bool host = sender == hostId;

            switch (action.Kind)
            {
                case ActionKind.StartRound:
                    if (!host) return "Solo el anfitrión puede iniciar la ronda.";
                    if (Phase != RoundPhase.Lobby && Phase != RoundPhase.Results)
                        return "La ronda todavía está activa.";
                    if (players.Count < MinPlayers) return "Se necesitan al menos dos jugadores.";
                    var q = action.Question;
                    if (q == null ||
                        !TryText(q.Text, MaxQuestion, false, out string title) ||
                        !TryText(q.Low, MaxScale, true, out string low) ||
                        !TryText(q.High, MaxScale, true, out string high))
                        return "Pregunta o extremos de escala no válidos.";
                    question = new RoundQuestion(title, low, high);
                    board.Clear();
                    ClearPending();
                    won = false;
                    round++;
                    var numbers = Enumerable.Range(1, 100).ToArray();
                    // Partial Fisher-Yates: no duplicates.
                    for (int i = 0; i < players.Count; i++)
                    {
                        int j = random.Next(i, numbers.Length);
                        int temporary = numbers[i]; numbers[i] = numbers[j]; numbers[j] = temporary;
                        players[i].Number = numbers[i];
                        players[i].Placed = false;
                    }
                    Transition(RoundPhase.WaitingForPlacement);
                    break;

                case ActionKind.Place:
                    if (Phase != RoundPhase.WaitingForPlacement || p.Placed)
                        return "No puedes colocar una carta en este momento.";
                    active = sender;
                    Transition(RoundPhase.WritingAnswer);
                    break;

                case ActionKind.SubmitAnswer:
                    if (Phase != RoundPhase.WritingAnswer || active != sender)
                        return "Solo el jugador activo puede escribir la respuesta.";
                    if (!TryText(action.Answer, MaxAnswer, false, out string answer))
                        return "La respuesta debe tener entre 1 y 100 caracteres válidos.";
                    pendingAnswer = answer;
                    Transition(RoundPhase.Discussion);
                    break;

                case ActionKind.StartVoting:
                    if (!host) return "Solo el anfitrión puede abrir la votación.";
                    if (Phase != RoundPhase.Discussion)
                        return "No hay una discusión pendiente.";
                    if (!runoff) positions = Enumerable.Range(0, board.Count + 1).ToArray();
                    votes.Clear();
                    Transition(RoundPhase.Voting);
                    break;

                case ActionKind.ReopenDiscussion:
                    if (!host || Phase != RoundPhase.Voting)
                        return "Solo el anfitrión puede volver al debate durante una votación.";
                    votes.Clear();
                    // Preserve tied slots. Reopening must never reinstate eliminated positions.
                    Transition(RoundPhase.Discussion);
                    notice = "Votación interrumpida. Se conservan la pista y los huecos en disputa.";
                    break;

                case ActionKind.Vote:
                    if (Phase != RoundPhase.Voting || !positions.Contains(action.Position))
                        return "Esa posición no está disponible.";
                    if (votes.ContainsKey(sender)) return "Ya has votado.";
                    votes.Add(sender, action.Position);
                    if (votes.Count == players.Count) ResolveVotes();
                    break;

                case ActionKind.Reveal:
                    if (!host || Phase != RoundPhase.ReadyToReveal)
                        return "Solo el anfitrión puede revelar cuando todas las cartas estén colocadas.";
                    won = true;
                    for (int i = 1; i < board.Count; i++)
                        if (board[i - 1].Number >= board[i].Number) won = false;
                    Transition(RoundPhase.Results);
                    break;

                case ActionKind.Lobby:
                    if (!host) return "Solo el anfitrión puede cancelar o volver a la sala.";
                    ResetRound();
                    break;

                case ActionKind.CancelPlacement:
                    if ((!host && active != sender) ||
                        (Phase != RoundPhase.WritingAnswer && Phase != RoundPhase.Discussion))
                        return "No hay una colocación que puedas cancelar.";
                    ClearPending();
                    Transition(RoundPhase.WaitingForPlacement);
                    notice = "Colocación cancelada.";
                    break;

                default:
                    return "Acción desconocida.";
            }
            revision++;
            return null;
        }

        private void ResolveVotes()
        {
            var groups = votes.Values.GroupBy(x => x)
                .Select(g => new { Slot = g.Key, Count = g.Count() }).ToArray();
            int max = groups.Max(g => g.Count);
            var winners = groups.Where(g => g.Count == max).Select(g => g.Slot).OrderBy(x => x).ToArray();
            if (winners.Length > 1)
            {
                positions = winners;
                votes.Clear();
                runoff = true;
                Transition(RoundPhase.Voting); // New token rejects old votes.
                notice = "Empate: se repite la votación entre las posiciones empatadas.";
                return;
            }

            var owner = players.Find(p => p.Id == active.Value);
            board.Insert(winners[0], new Card
            {
                Owner = owner.Id, Name = owner.Name, Answer = pendingAnswer, Number = owner.Number
            });
            owner.Placed = true;
            ClearPending();
            Transition(players.All(p => p.Placed) ? RoundPhase.ReadyToReveal : RoundPhase.WaitingForPlacement);
            notice = "Carta colocada.";
        }

        private static string Id(ulong id) => id.ToString(CultureInfo.InvariantCulture);

        public RoomSnapshot SnapshotFor(ulong receiver)
        {
            var p = players.Find(x => x.Id == receiver);
            var current = active.HasValue ? players.Find(x => x.Id == active.Value) : null;
            return new RoomSnapshot
            {
                LocalPlayerId = Id(receiver),
                Players = players.Select(x => new PlayerView
                {
                    Id = Id(x.Id), Name = x.Name, IsHost = x.Id == hostId, HasPlaced = x.Placed
                }).ToArray(),
                Board = board.Select(c => new CardView
                {
                    PlayerId = Id(c.Owner), PlayerName = c.Name, Answer = c.Answer,
                    Number = Phase == RoundPhase.Results ? c.Number : 0
                }).ToArray(),
                Question = new RoundQuestion(question.Text, question.Low, question.High),
                Phase = Phase, Round = round, Stage = stage, Revision = revision,
                ActivePlayerId = current == null ? "" : Id(current.Id),
                ActivePlayerName = current == null ? "" : current.Name,
                PendingAnswer = pendingAnswer,
                OwnNumber = p == null ? 0 : p.Number,
                IsHost = receiver == hostId,
                CanPlace = p != null && !p.Placed && Phase == RoundPhase.WaitingForPlacement,
                AvailablePositions = Phase == RoundPhase.Voting ? (int[])positions.Clone() : Array.Empty<int>(),
                VotesReceived = votes.Count, VotesNeeded = players.Count,
                OwnVote = votes.TryGetValue(receiver, out int slot) ? slot : -1,
                IsRunoff = runoff,
                RoundWon = Phase == RoundPhase.Results && won,
                Notice = notice
            };
        }
    }
}
