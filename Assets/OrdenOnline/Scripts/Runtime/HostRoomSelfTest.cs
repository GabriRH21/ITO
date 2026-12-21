#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OrdenOnline
{
    // Runs pure C# tests without Relay credentials or the NUnit package.
    internal static class HostRoomSelfTest
    {
        [MenuItem("Orden Online/Comprobar lógica sin conexión")]
        private static void Run()
        {
            TestTwoPlayers();
            TestCapacityAndTwelvePlayers();
            TestDisconnect();
            TestWireGuard();
            Debug.Log("Orden Online: todas las comprobaciones de lógica han pasado.");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Orden Online test fallido: " + message);
        }

        private static HostRoom NewRoom(int players)
        {
            var room = new HostRoom(0, new System.Random(12345));
            for (ulong i = 0; i < (ulong)players; i++)
                Check(room.AddPlayer(i, "P" + i, out _), "alta de jugador");
            return room;
        }

        private static string Act(HostRoom room, ulong id, ActionKind kind, int slot = 0,
                                  string answer = "Pista", int? stage = null)
        {
            return room.Apply(id, new RoomAction
            {
                Stage = stage ?? room.SnapshotFor(id).Stage,
                Kind = kind, Answer = answer, Position = slot,
                Question = new RoundQuestion("Pregunta de prueba", "Poco", "Mucho")
            });
        }

        private static void Ok(HostRoom r, ulong id, ActionKind kind, int slot = 0,
                               string answer = "Pista")
        {
            string error = Act(r, id, kind, slot, answer);
            Check(error == null, kind + ": " + error);
        }

        private static void TestTwoPlayers()
        {
            var r = NewRoom(2);
            Check(!r.AddPlayer(2, "p0", out _), "nombres no duplicados");
            Check(Act(r, 1, ActionKind.StartRound) != null, "inicio exclusivo del host");
            Ok(r, 0, ActionKind.StartRound);
            int n0 = r.SnapshotFor(0).OwnNumber, n1 = r.SnapshotFor(1).OwnNumber;
            Check(n0 >= 1 && n0 <= 100 && n1 >= 1 && n1 <= 100 && n0 != n1, "números únicos");
            int oldStage = r.SnapshotFor(1).Stage;
            Ok(r, 0, ActionKind.Place);
            Check(Act(r, 1, ActionKind.Place, stage: oldStage) != null, "bloqueo simultáneo");
            Check(Act(r, 1, ActionKind.SubmitAnswer) != null, "solo escribe el activo");
            Check(Act(r, 0, ActionKind.SubmitAnswer, answer: "") != null, "respuesta vacía");
            Ok(r, 0, ActionKind.SubmitAnswer, answer: "Uno");
            Check(Act(r, 1, ActionKind.StartVoting) != null, "votación exclusiva del host");
            Ok(r, 0, ActionKind.StartVoting);
            Check(Act(r, 0, ActionKind.Vote, 1) != null, "hueco inválido");
            Ok(r, 0, ActionKind.Vote, 0);
            Check(Act(r, 0, ActionKind.Vote, 0) != null, "un voto por jugador");
            Ok(r, 1, ActionKind.Vote, 0);
            Check(r.SnapshotFor(1).Board[0].Number == 0, "carta oculta");
            Check(Act(r, 0, ActionKind.Place) != null, "no se coloca dos veces");
            Ok(r, 1, ActionKind.Place);
            Ok(r, 1, ActionKind.SubmitAnswer, answer: "Otro");
            Ok(r, 0, ActionKind.StartVoting);
            int ballot = r.SnapshotFor(0).Stage;
            Ok(r, 0, ActionKind.Vote, 0);
            Ok(r, 1, ActionKind.Vote, 1);
            Check(r.Phase == RoundPhase.Voting && r.SnapshotFor(0).IsRunoff, "desempate");
            Check(r.SnapshotFor(0).VotesReceived == 0, "se reinician los votos");
            string tieNotice = r.SnapshotFor(0).Notice;
            Check(Act(r, 1, ActionKind.Vote, 0, stage: ballot) != null, "voto antiguo");
            Check(r.SnapshotFor(0).Notice == tieNotice, "una acción rechazada no borra el aviso");
            int correctSlot = n1 < n0 ? 0 : 1;
            Ok(r, 0, ActionKind.Vote, correctSlot);
            Ok(r, 1, ActionKind.Vote, correctSlot);
            Check(r.Phase == RoundPhase.ReadyToReveal && r.SnapshotFor(0).Board.All(c => c.Number == 0),
                "espera de revelación");
            Check(Act(r, 1, ActionKind.Reveal) != null, "revelación exclusiva del host");
            Ok(r, 0, ActionKind.Reveal);
            var view = r.SnapshotFor(1);
            Check(view.RoundWon && view.Board[0].Number < view.Board[1].Number, "resultado");
        }

        private static void TestCapacityAndTwelvePlayers()
        {
            var r = NewRoom(12);
            Check(!r.AddPlayer(12, "Extra", out _), "límite de sala");
            Ok(r, 0, ActionKind.StartRound);
            Check(!r.CanJoin("Tarde", out _, out _), "no entrar en ronda");
            var ascending = Enumerable.Range(0, 12).Select(i => (ulong)i)
                .OrderBy(i => r.SnapshotFor(i).OwnNumber).ToArray();
            Check(ascending.Select(i => r.SnapshotFor(i).OwnNumber).Distinct().Count() == 12, "reparto");
            for (int i = 0; i < 12; i++)
            {
                ulong id = ascending[i];
                Ok(r, id, ActionKind.Place);
                Ok(r, id, ActionKind.SubmitAnswer);
                Ok(r, 0, ActionKind.StartVoting);
                Check(r.SnapshotFor(id).AvailablePositions.Length == i + 1, "huecos");
                // Insert in reverse order to force a loss.
                for (ulong voter = 0; voter < 12; voter++) Ok(r, voter, ActionKind.Vote, 0);
                Check(r.SnapshotFor(id).Board.All(c => c.Number == 0), "secreto hasta el final");
            }
            Ok(r, 0, ActionKind.Reveal);
            Check(!r.SnapshotFor(0).RoundWon && r.SnapshotFor(0).Board.Length == 12, "resultado fallido");
            Ok(r, 0, ActionKind.StartRound);
            Check(r.SnapshotFor(0).Board.Length == 0 && r.SnapshotFor(0).Round == 2, "segunda ronda");
        }

        private static void TestWireGuard()
        {
            Check(WireGuard.FitsUtf16Payload(4, 0, 4096), "texto vacío en protocolo");
            Check(WireGuard.FitsUtf16Payload(12, 4, 4096), "longitud correcta");
            Check(!WireGuard.FitsUtf16Payload(12, uint.MaxValue, 4096), "longitud falsificada");
            Check(!WireGuard.FitsUtf16Payload(4, 0x80000000u, 4096), "sin overflow");
            Check(!WireGuard.FitsUtf16Payload(4098, 2047, 4096), "límite de mensaje");
            Check(!WireGuard.FitsUtf16Payload(13, 4, 4096), "sin bytes sobrantes");
            Check(!WireGuard.FitsUtf16Payload(2, 0, 4096), "sin prefijo truncado");
        }

        private static void TestDisconnect()
        {
            var r = NewRoom(3);
            Ok(r, 0, ActionKind.StartRound);
            Ok(r, 2, ActionKind.Place);
            Ok(r, 2, ActionKind.SubmitAnswer);
            Ok(r, 0, ActionKind.StartVoting);
            Ok(r, 1, ActionKind.Vote);
            Check(r.RemovePlayer(2), "baja");
            var state = r.SnapshotFor(0);
            Check(state.Phase == RoundPhase.Lobby && state.Players.Length == 2 &&
                state.Board.Length == 0 && state.OwnNumber == 0 && state.VotesReceived == 0,
                "cancelación de ronda sin atasco de votos");
            Check(r.AddPlayer(3, "Nuevo", out _), "volver a admitir en lobby");
        }
    }
}
#endif
