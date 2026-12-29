#if UNITY_EDITOR
using System;
using System.Linq;

namespace OrdenOnline
{
    internal static class HostRoomSelfTest
    {
        private static void Check(bool ok,string message)
        {
            if (!ok) throw new Exception(message);
        }

        [UnityEditor.MenuItem("Orden Online/Comprobar lógica sin conexión")]
        public static void Run()
        {
            var questionBank = new QuestionBank();
            Check(questionBank.Count>0,"Sin preguntas");
            for (int k=0;k<Math.Max(11,questionBank.Count);k++)
            {
                int n=2+k%11;
                var r=new HostRoom(0,new Random(42+k));
                var q=questionBank.Get(k%questionBank.Count);
                string Act(int id,ActionKind kind,int pos=0,string text="",int? stage=null) =>
                    r.Apply((ulong)id,new RoomAction {Kind=kind,Stage=stage ?? r.Stage,
                        Position=pos,Answer=text,Question=q});
                Check(r.AddPlayer(0,"Host",out _),"Host");
                Check(Act(0,ActionKind.StartRound)!=null,"Inicio en solitario");
                for (int i=1;i<n;i++) Check(r.AddPlayer((ulong)i,"Jugador"+i,out _),"Alta");
                if(n==12) Check(!r.AddPlayer(12,"Otro",out _),"Aforo");
                Check(Act(1,ActionKind.StartRound)!=null,"Inicio por invitado");
                Check(Act(0,ActionKind.StartRound)==null,"Pregunta "+k);
                var numbers=Enumerable.Range(0,n).Select(i=>r.SnapshotFor((ulong)i).OwnNumber).ToArray();
                Check(numbers.Distinct().Count()==n && numbers.All(x=>x>=1 && x<=100),"Reparto");
                Check(Act(1,ActionKind.Place)==null && Act(1,ActionKind.CancelPlacement)==null,"Cancelar");
                for(int i=0;i<n;i++)
                {
                    int old=r.Stage;
                    Check(Act(i,ActionKind.Place)==null,"Reservar");
                    int other=(i+1)%n;
                    Check(Act(other,ActionKind.Place,stage:old)!=null && Act(other,ActionKind.Place)!=null,"Carrera");
                    Check(Act(other,ActionKind.SubmitAnswer,0,"0:no")!=null,"Intruso");
                    Check(Act(i,ActionKind.SubmitAnswer,0,"99:no")!=null,"Hueco inválido");
                    int pos=numbers.Take(i).Count(x=>x<numbers[i]);
                    Check(Act(i,ActionKind.SubmitAnswer,0,HostRoom.Proposal(pos,"A:"+i))==null,"Proponer");
                    Check(r.SnapshotFor(0).VotesReceived==1 && Act(i,ActionKind.Vote,pos)!=null,"Voto autor");
                    for (int receiver = 0; receiver < n; receiver++)
                    {
                        var snapshot = r.SnapshotFor((ulong)receiver);
                        Check(snapshot.ProposedPosition == pos && snapshot.VotesByPosition.Length == i+1 &&
                              snapshot.VotesByPosition[pos] == 1 && snapshot.VotesByPosition.Sum() == 1,
                              "El autor ya cuenta como primer voto");
                    }
                    for(int j=0;j<n;j++) if(j!=i)
                    {
                        var before = r.SnapshotFor((ulong)j);
                        Check(before.VotesByPosition.Sum() == before.VotesReceived &&
                              before.VotesByPosition[pos] == before.VotesReceived, "Recuento por posición");
                        Check(Act(j,ActionKind.Vote,n==2 && i==1 ? 1-pos : pos)==null,"Voto");
                    }
                    if(n==2 && i==1)
                    {
                        // The author places again, never sends a separate vote.
                        for (int attempt=0; attempt<2; attempt++)
                        {
                            var tie = r.SnapshotFor(1);
                            Check(tie.IsRunoff && tie.Phase == RoundPhase.WritingAnswer &&
                                  tie.ActivePlayerId == "1" && tie.PendingAnswer == "A:1" &&
                                  tie.Board.Length == 1 && tie.ProposedPosition == -1 &&
                                  tie.VotesReceived == 0 && tie.OwnVote == -1, "Reabrir colocación");
                            Check(Act(0,ActionKind.Vote,pos)!=null &&
                                  Act(0,ActionKind.SubmitAnswer,0,"0:no")!=null, "Solo el autor recoloca");
                            int choice = attempt==0 ? 1-pos : pos;
                            Check(Act(1,ActionKind.SubmitAnswer,0,HostRoom.Proposal(choice,"otra"))==null,
                                  "Recolocar");
                            var retry = r.SnapshotFor(1);
                            Check(retry.Phase == RoundPhase.Voting && retry.PendingAnswer == "A:1" &&
                                  retry.ProposedPosition == choice && retry.OwnVote == choice &&
                                  retry.VotesReceived == 1 && retry.VotesNeeded == 2 &&
                                  retry.VotesByPosition[choice] == 1 && r.SnapshotFor(0).OwnVote == -1,
                                  "Voto automático del autor");
                            Check(Act(1,ActionKind.Vote,pos)!=null &&
                                  Act(0,ActionKind.Vote,pos,stage:tie.Stage-1)!=null, "Voto duplicado o antiguo");
                            Check(Act(0,ActionKind.Vote,pos)==null,"Votar tras empate");
                        }
                    }
                    var s=r.SnapshotFor(0);
                    Check(s.VotesByPosition.Length == 0 && s.ProposedPosition == -1, "Limpiar recuento");
                    Check(s.Board.Length==i+1 && s.Board[pos].Answer=="A:"+i && s.Board.All(c=>c.Number==0),"Tablero");
                    Check(Act(i,ActionKind.Place)!=null,"Segunda carta");
                }
                Check(Act(0,ActionKind.Reveal)==null && r.SnapshotFor(1).RoundWon,"Revelado");
                Check(Act(0,ActionKind.StartRound)==null && r.SnapshotFor(0).Board.Length==0,"Reinicio");
                r.RemovePlayer(1);
                Check(r.Phase==RoundPhase.Lobby,"Desconexión");
            }
            UnityEngine.Debug.Log("OK: banco, salas de 2 a 12, reserva, votos, cartas y reinicio.");
        }
    }
}
#endif
