using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OrdenOnline
{
    // Temporary desktop/Editor UI for connection and protocol testing.
    // Replace this component with your own Canvas and scripts.
    public sealed class OnlineTestPanel : MonoBehaviour
    {
        private string playerName = "Jugador";
        private string code = "";
        private Dictionary<string, KeyValuePair<string, string>> questionsBatery = new Dictionary<string, KeyValuePair<string, string>>() {
            {
                "Te enfrentas en un combate de vida o muerte contra cualquier animal real.\nTu numero son las posibilidades que tienes de sobrevivir",
                new KeyValuePair<string, string> ("Sobrevives siempre","Nunca sobrevives") 
            },
            {
                "Te despiertas mañana con un superpoder.\nTu número representa lo útil que sería en tu día a día",
                new KeyValuePair<string, string>("Completamente inútil", "Te soluciona la vida")
            },
            {
                "Estás atrapado en una isla desierta y solo puedes llevarte un objeto.\nTu número representa su utilidad",
                new KeyValuePair<string, string>("No sirve para nada", "Supervivencia garantizada")
            },
            {
                "Tienes que comer el mismo alimento durante el resto de tu vida.\nTu número representa lo feliz que serías",
                new KeyValuePair<string, string>("Una auténtica pesadilla", "Un sueño hecho realidad")
            },
            {
                "Te encuentras a un personaje de real o de ficción en un callejón oscuro.\nTu número representa el miedo que sentirías",
                new KeyValuePair<string, string>("Le pedirías una foto", "Te desmayas del miedo")
            },
            {
                "Tienes que enfrentarte a un personaje de real o de ficción en una pelea.\nTu número representa la dificultad de vencerle",
                new KeyValuePair<string, string>("Ganas sin esfuerzo", "No tienes ninguna posibilidad")
            },
            {
                "Te ocurre algo vergonzoso delante de la persona que te gusta.\nTu número representa la vergüenza que sentirías",
                new KeyValuePair<string, string>("Te da exactamente igual", "Cambias de identidad y de país")
            },
            {
                "Te regalan algo por tu cumpleaños.\nTu número representa la ilusión que te haría recibirlo",
                new KeyValuePair<string, string>("Preferirías no recibir nada", "El mejor regalo de tu vida")
            },
            {
                "Tienes que vivir dentro del universo de una película, serie o videojuego.\nTu número representa lo agradable que sería vivir allí",
                new KeyValuePair<string, string>("Un infierno absoluto", "El paraíso")
            },
            {
                "Empieza un apocalipsis zombi y puedes elegir a un famoso como compañero.\nTu número representa lo útil que sería",
                new KeyValuePair<string, string>("Te condena desde el primer minuto", "sobrevives sin ningun problema")
            },
            {
                "Tienes que utilizar un objeto cotidiano como arma contra zombis.\nTu número representa su efectividad",
                new KeyValuePair<string, string>("Es mejor ir desarmado", "La herramienta definitiva")
            },
            {
                "Te ofrecen un trabajo con el mismo sueldo que cualquier otro.\nTu número representa las ganas que tendrías de aceptarlo",
                new KeyValuePair<string, string>("Ni aunque me paguen el triple", "El trabajo de mis sueños")
            },
            {
                "Tienes una primera cita y la otra persona hace algo inesperado.\nTu número representa lo grande que es la red flag",
                new KeyValuePair<string, string>("Hasta te parece adorable", "Sales corriendo")
            },
            {
                "Te despiertas convertido en un animal durante un año.\nTu número representa lo contento que estarías",
                new KeyValuePair<string, string>("La peor transformación posible", "No quieres volver a ser humano")
            },
            {
                "Tienes que compartir piso con un personaje real o de ficción.\nTu número representa lo buena que sería la convivencia",
                new KeyValuePair<string, string>("No aguantas ni un día", "El compañero perfecto")
            },
            {
                "Estás en una boda y ocurre algo inesperado.\nTu número representa cuánto arruinaría la celebración",
                new KeyValuePair<string, string>("Nadie se da cuenta", "Se cancela la boda")
            },
            {
                "Tienes que explicar un concepto a un niño de cinco años.\nTu número representa la dificultad de conseguir que lo entienda",
                new KeyValuePair<string, string>("Lo entiende al instante", "Ni tú sabes explicarlo")
            },
            {
                "Te quedas encerrado accidentalmente durante 24 horas en un establecimiento.\nTu número representa lo bien que te lo pasarías",
                new KeyValuePair<string, string>("Una tortura", "No quieres que te rescaten")
            },
            {
                "Puedes eliminar para siempre una pequeña molestia de la vida cotidiana.\nTu número representa cuánto mejoraría tu vida",
                new KeyValuePair<string, string>("Apenas notarías la diferencia", "Cambiaría tu vida por completo")
            },
            {
                "Tienes que hacer algo delante de un estadio lleno de gente.\nTu número representa los nervios que sentirías",
                new KeyValuePair<string, string>("Como si estuvieras en casa", "No eres capaz de salir al escenario")
            },
            {
                "Un extraterrestre visita la Tierra y tienes que enseñarle un invento humano.\nTu número representa lo impresionado que quedaría",
                new KeyValuePair<string, string>("Se ríe de nuestra especie", "Nos considera una civilización superior")
            },
            {
                "Tienes que sobrevivir una semana en una época histórica.\nTu número representa la dificultad de sobrevivir",
                new KeyValuePair<string, string>("Unas vacaciones", "No duras ni una hora")
            },
            {
                "Te conceden la habilidad de dominar instantáneamente una disciplina.\nTu número representa cuánto te gustaría dominarla",
                new KeyValuePair<string, string>("No me interesa absolutamente nada", "Daría cualquier cosa por conseguirlo")
            },
            {
                "Estás intentando dormir y escuchas un sonido procedente del salón.\nTu número representa lo preocupado que estarías",
                new KeyValuePair<string, string>("Sigues durmiendo tranquilamente", "Abandonas la casa")
            },
            {
                "Tienes que ponerle a tu hijo el nombre de un objeto cotidiano.\nTu número representa lo mal que quedaría ese nombre",
                new KeyValuePair<string, string>("Hasta suena bonito", "Te lo reprochará toda la vida")
            },
            {
                "Te ofrecen un millón de euros a cambio de renunciar para siempre a algo.\nTu número representa lo difícil que sería aceptar",
                new KeyValuePair<string, string>("¿Dónde tengo que firmar?", "Ni por todo el dinero del mundo")
            },
            {
                "Tienes que organizar una fiesta temática.\nTu número representa lo divertida que sería la temática",
                new KeyValuePair<string, string>("No vendría nadie", "La fiesta del siglo")
            },
            {
                "Se filtra públicamente una parte de tu teléfono móvil.\nTu número representa lo grave que sería para ti",
                new KeyValuePair<string, string>("No tengo nada que ocultar", "Abandono la sociedad")
            },
            {
                "El mundo entero tiene que adoptar una nueva ley absurda.\nTu número representa el caos que provocaría",
                new KeyValuePair<string, string>("La vida sigue igual", "Colapso de la civilización")
            },
            {
                "Tienes que convencer a alguien de que has llegado tarde por un motivo concreto.\nTu número representa lo creíble que sería tu excusa",
                new KeyValuePair<string, string>("No se lo cree nadie", "Imposible ponerlo en duda")
            },
            {
                "Tienes que subir a un ring a pelear contra un personaje real.\n Tu número representa las posibilidades que tienes de ganarle",
                new KeyValuePair<string, string>("Ganas sin esfuerzo", "Imposible ganar socio")
            }
        };
        private string answer = "";
        private int answerStage = -1;
        private Vector2 scroll;

        private async void Create(OnlineManager online) => await online.CreateRoom(playerName);
        private async void Join(OnlineManager online) => await online.JoinRoom(code, playerName);

        private void OnGUI()
        {
            var online = OnlineManager.Instance;
            if (online == null) return;

            GUILayout.BeginArea(new Rect(12, 12, Mathf.Max(200, Screen.width - 24),
                Mathf.Max(200, Screen.height - 24)), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Orden Online 0.4 · Unity " + Application.unityVersion);
            GUILayout.Space(6);
            var state = online.CurrentState;
            if (state == null)
            {
                answerStage = -1;
                GUI.enabled = !online.IsBusy && !online.IsClosing;
                GUILayout.Label("Nombre");
                playerName = GUILayout.TextField(playerName, 24);
#if !UNITY_WEBGL || UNITY_EDITOR
                GUILayout.Label("Prueba en este ordenador · 127.0.0.1");
                if (GUILayout.Button("Crear local")) _ = online.CreateLocalRoom(playerName);
                if (GUILayout.Button("Entrar en local")) _ = online.JoinLocalRoom(playerName);
#endif
                GUILayout.Label("Internet · Unity Relay");
                if (GUILayout.Button("Crear sala privada")) Create(online);
                GUILayout.Label("Código de sala");
                code = GUILayout.TextField(code, 20);
                if (GUILayout.Button("Entrar en sala")) Join(online);
                GUI.enabled = true;
                if (online.IsBusy) GUILayout.Label("Conectando...");
                if (online.CanCancelJoin && GUILayout.Button("Cancelar entrada")) online.LeaveRoom();
            }
            else
            {
                GUILayout.Label(online.IsLocalRoom ? "Sala local · 127.0.0.1" : "Sala: " + online.RoomCode);
                if (!online.IsLocalRoom && GUILayout.Button("Copiar código")) GUIUtility.systemCopyBuffer = online.RoomCode;
                GUILayout.Label("Jugadores: " + state.Players.Length + "/12");
                foreach (var player in state.Players)
                    GUILayout.Label((player.IsHost ? "[Host] " : "") + player.Name +
                        (player.Id == state.LocalPlayerId ? " (tú)" : "") +
                        (player.HasPlaced ? " — colocó" : ""));

                GUILayout.Space(8);
                GUILayout.Label("Fase: " + state.Phase + " · Ronda " + state.Round);
                if (!string.IsNullOrEmpty(state.Notice)) GUILayout.Label(state.Notice);

                if (state.IsHost && (state.Phase == RoundPhase.Lobby || state.Phase == RoundPhase.Results))
                {
                    GUILayout.Label("Pregunta (ejemplo; tu base de preguntas irá aquí)");
                    var actualQuest = questionsBatery.ElementAt(Random.Range(0, questionsBatery.Count));
                    string question = GUILayout.TextField(actualQuest.Key, 180);
                    string low = GUILayout.TextField(actualQuest.Value.Key, 60);
                    string high = GUILayout.TextField(actualQuest.Value.Value, 60);
                    GUI.enabled = state.Players.Length >= 2 && !online.IsBusy;
                    if (GUILayout.Button("Iniciar ronda"))
                        online.StartRound(new RoundQuestion(question, low, high));
                    GUI.enabled = true;
                }
                if (state.Phase != RoundPhase.Lobby)
                {
                    GUILayout.Label(state.Question.Text);
                    GUILayout.Label("1: " + state.Question.Low + "  —  100: " + state.Question.High);
                    GUILayout.Label("Tu número: " + state.OwnNumber);
                    GUILayout.Label("Tablero:");
                    for (int i = 0; i < state.Board.Length; i++)
                    {
                        var card = state.Board[i];
                        GUILayout.Label((i + 1) + ". " + card.Answer + " — " + card.PlayerName +
                            " — " + (card.Number == 0 ? "[oculto]" : card.Number.ToString()));
                    }

                    if (state.Phase == RoundPhase.WaitingForPlacement)
                    {
                        GUI.enabled = state.CanPlace;
                        if (GUILayout.Button("Colocar")) online.RequestPlaceCard();
                        GUI.enabled = true;
                    }
                    if (state.Phase == RoundPhase.WritingAnswer)
                    {
                        GUILayout.Label(state.ActivePlayerName + " está escribiendo.");
                        if (state.ActivePlayerId == state.LocalPlayerId)
                        {
                            if (answerStage != state.Stage) { answerStage = state.Stage; answer = ""; }
                            answer = GUILayout.TextField(answer, 100);
                            if (GUILayout.Button("Publicar respuesta")) online.SubmitAnswer(answer);
                        }
                    }
                    if (state.Phase == RoundPhase.Discussion || state.Phase == RoundPhase.Voting)
                    {
                        GUILayout.Label("Respuesta de " + state.ActivePlayerName + ": " + state.PendingAnswer);
                        GUILayout.Label("Discutid en vuestro canal de voz externo.");
                        if (state.Phase == RoundPhase.Discussion && state.IsHost &&
                            GUILayout.Button("Abrir votación")) online.StartVoting();
                        if (state.Phase == RoundPhase.Voting)
                        {
                            GUILayout.Label(state.IsRunoff ? "Desempate" : "Votación");
                            GUILayout.Label("Votos: " + state.VotesReceived + "/" + state.VotesNeeded);
                            foreach (int slot in state.AvailablePositions)
                            {
                                string label = slot == 0 ? "Antes de todas" :
                                    slot == state.Board.Length ? "Después de todas" :
                                    "Entre " + state.Board[slot - 1].Answer + " y " + state.Board[slot].Answer;
                                GUI.enabled = state.OwnVote < 0;
                                if (GUILayout.Button("Hueco " + slot + ": " +
                                    (state.Board.Length == 0 ? "Única posición" : label)))
                                    online.VotePosition(slot);
                                GUI.enabled = true;
                            }
                            if (state.IsHost && GUILayout.Button("Volver al debate y borrar votos"))
                                online.ReopenDiscussion();
                            if (state.OwnVote >= 0) GUILayout.Label("Tu voto: " + state.OwnVote);
                        }
                    }

                    if ((state.Phase == RoundPhase.WritingAnswer || state.Phase == RoundPhase.Discussion) &&
                        (state.IsHost || state.ActivePlayerId == state.LocalPlayerId) &&
                        GUILayout.Button("Cancelar colocación")) online.CancelPlacement();

                    if (state.Phase == RoundPhase.ReadyToReveal && state.IsHost &&
                        GUILayout.Button("Revelar cartas")) online.RevealCards();
                    if (state.Phase == RoundPhase.Results)
                        GUILayout.Label(state.RoundWon ? "¡Orden correcto!" : "Orden incorrecto.");
                    if (state.IsHost && GUILayout.Button("Volver al lobby (cancela la ronda)"))
                        online.ReturnToLobby();
                }
                GUI.enabled = !online.IsBusy;
                if (GUILayout.Button("Salir de la sala")) online.LeaveRoom();
                GUI.enabled = true;
            }

            if (!string.IsNullOrEmpty(online.LastError)) GUILayout.Label("Mensaje: " + online.LastError);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
