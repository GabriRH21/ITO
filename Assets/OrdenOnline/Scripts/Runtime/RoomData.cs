using System;

namespace OrdenOnline
{
    public enum RoundPhase
    {
        Lobby, WaitingForPlacement, WritingAnswer, Discussion, Voting, ReadyToReveal, Results
    }

    [Serializable]
    public sealed class RoundQuestion
    {
        public string Text;
        public string Low;
        public string High;

        public RoundQuestion() { }
        public RoundQuestion(string text, string low = "", string high = "")
        {
            Text = text;
            Low = low;
            High = high;
        }
    }

    [Serializable]
    public sealed class PlayerView
    {
        public string Id;
        public string Name;
        public bool IsHost;
        public bool HasPlaced;
        public int ColorIndex;
        public int FaceIndex;
    }

    [Serializable]
    public sealed class CardView
    {
        public string PlayerId;
        public string PlayerName;
        public string Answer;
        // 0 means hidden. All real numbers are between 1 and 100.
        public int Number;
    }

    // One new view per accepted change, personalized for the recipient.
    // Treat as read-only in UI code.
    [Serializable]
    public sealed class RoomSnapshot
    {
        public string LocalPlayerId;
        public PlayerView[] Players = Array.Empty<PlayerView>();
        public CardView[] Board = Array.Empty<CardView>();
        public RoundQuestion Question = new RoundQuestion();
        public RoundPhase Phase;
        public int Round;
        public int Stage;
        public int Revision;
        public string ActivePlayerId = "";
        public string ActivePlayerName = "";
        public string PendingAnswer = "";
        public int OwnNumber;
        public bool IsHost;
        public bool CanPlace;
        public int[] AvailablePositions = Array.Empty<int>();
        public int ProposedPosition = -1;
        public int[] VotesByPosition = Array.Empty<int>();
        public int VotesReceived;
        public int VotesNeeded;
        public int OwnVote = -1;
        public bool IsRunoff;
        public bool RoundWon;
        public string Notice = "";
    }

    // NGO strings use a 4-byte character count followed by UTF-16.
    // Validate the advertised length BEFORE allocating a string.
    internal static class WireGuard
    {
        public static bool FitsUtf16Payload(int remainingBytes, uint characters, int maxBytes)
        {
            return remainingBytes >= 4 && remainingBytes <= maxBytes &&
                   4L + 2L * characters == remainingBytes;
        }
    }

    internal enum ActionKind
    {
        StartRound, Place, SubmitAnswer, StartVoting, Vote, Reveal, Lobby, CancelPlacement, ReopenDiscussion
    }

    [Serializable]
    internal sealed class RoomAction
    {
        public ActionKind Kind;
        public int Stage;
        public string Answer;
        public int Position;
        public RoundQuestion Question;
    }
}
