using System.Collections.Generic;
using System.Linq;

namespace OrdenOnline
{
    public sealed class QuestionBank
    {
        public int Count => questions.Count;
        public RoundQuestion Get(int index)
        {
            var q = questions.ElementAt(index);
            return new RoundQuestion(q.Key, q.Value.Key, q.Value.Value);
        }

        private readonly Dictionary<string, KeyValuePair<string, string>> questions = new Dictionary<string, KeyValuePair<string, string>>() {
            {
                "Te enfrentas en un combate de vida o muerte contra cualquier animal real.\n\nTu número representa la dificultad de sobrevivir",
                new KeyValuePair<string, string> ("Sobrevives siempre","Nunca sobrevives") 
            },
            {
                "Te despiertas mañana con un superpoder.\n\nTu número representa lo útil que sería en tu día a día",
                new KeyValuePair<string, string>("Completamente inútil", "Te soluciona la vida")
            },
            {
                "Estás atrapado en una isla desierta y solo puedes llevarte un objeto.\n\nTu número representa su utilidad",
                new KeyValuePair<string, string>("No sirve para nada", "Supervivencia garantizada")
            },
            {
                "Tienes que comer el mismo alimento durante el resto de tu vida.\n\nTu número representa lo feliz que serías",
                new KeyValuePair<string, string>("Una auténtica pesadilla", "Un sueño hecho realidad")
            },
            {
                "Te encuentras a un personaje real o de ficción en un callejón oscuro.\n\nTu número representa el miedo que sentirías",
                new KeyValuePair<string, string>("Le pedirías una foto", "Te desmayas del miedo")
            },
            {
                "Tienes que enfrentarte a un personaje real o de ficción en una pelea.\n\nTu número representa la dificultad de vencerle",
                new KeyValuePair<string, string>("Ganas sin esfuerzo", "No tienes ninguna posibilidad")
            },
            {
                "Te ocurre algo vergonzoso delante de la persona que te gusta.\n\nTu número representa la vergüenza que sentirías",
                new KeyValuePair<string, string>("Te da exactamente igual", "Cambias de identidad y de país")
            },
            {
                "Te regalan algo por tu cumpleaños.\n\nTu número representa la ilusión que te haría recibirlo",
                new KeyValuePair<string, string>("Preferirías no recibir nada", "El mejor regalo de tu vida")
            },
            {
                "Tienes que vivir dentro del universo de una película, serie o videojuego.\n\nTu número representa lo agradable que sería vivir allí",
                new KeyValuePair<string, string>("Un infierno absoluto", "El paraíso")
            },
            {
                "Empieza un apocalipsis zombi y puedes elegir a un famoso como compañero.\n\nTu número representa lo útil que sería",
                new KeyValuePair<string, string>("Te condena desde el primer minuto", "Sobrevives sin ningún problema")
            },
            {
                "Tienes que utilizar un objeto cotidiano como arma contra zombis.\n\nTu número representa su efectividad",
                new KeyValuePair<string, string>("Es mejor ir desarmado", "La herramienta definitiva")
            },
            {
                "Te ofrecen un trabajo con el mismo sueldo que cualquier otro.\n\nTu número representa las ganas que tendrías de aceptarlo",
                new KeyValuePair<string, string>("Ni aunque me paguen el triple", "El trabajo de mis sueños")
            },
            {
                "Tienes una primera cita y la otra persona hace algo inesperado.\n\nTu número representa lo grande que es la red flag",
                new KeyValuePair<string, string>("Hasta te parece adorable", "Sales corriendo")
            },
            {
                "Te despiertas convertido en un animal durante un año.\n\nTu número representa lo contento que estarías",
                new KeyValuePair<string, string>("La peor transformación posible", "No quieres volver a ser humano")
            },
            {
                "Tienes que compartir piso con un personaje real o de ficción.\n\nTu número representa lo buena que sería la convivencia",
                new KeyValuePair<string, string>("No aguantas ni un día", "El compañero perfecto")
            },
            {
                "Estás en una boda y ocurre algo inesperado.\n\nTu número representa cuánto arruinaría la celebración",
                new KeyValuePair<string, string>("Nadie se da cuenta", "Se cancela la boda")
            },
            {
                "Tienes que explicar un concepto a un niño de cinco años.\n\nTu número representa la dificultad de conseguir que lo entienda",
                new KeyValuePair<string, string>("Lo entiende al instante", "Ni tú sabes explicarlo")
            },
            {
                "Te quedas encerrado accidentalmente durante 24 horas en un establecimiento.\n\nTu número representa lo bien que te lo pasarías",
                new KeyValuePair<string, string>("Una tortura", "No quieres que te rescaten")
            },
            {
                "Puedes eliminar para siempre una pequeña molestia de la vida cotidiana.\n\nTu número representa cuánto mejoraría tu vida",
                new KeyValuePair<string, string>("Apenas notarías la diferencia", "Cambiaría tu vida por completo")
            },
            {
                "Tienes que hacer algo delante de un estadio lleno de gente.\n\nTu número representa los nervios que sentirías",
                new KeyValuePair<string, string>("Como si estuvieras en casa", "No eres capaz de salir al escenario")
            },
            {
                "Un extraterrestre visita la Tierra y tienes que enseñarle un invento humano.\n\nTu número representa lo impresionado que quedaría",
                new KeyValuePair<string, string>("Se ríe de nuestra especie", "Nos considera una civilización superior")
            },
            {
                "Tienes que sobrevivir una semana en una época histórica.\n\nTu número representa la dificultad de sobrevivir",
                new KeyValuePair<string, string>("Unas vacaciones", "No duras ni una hora")
            },
            {
                "Te conceden la habilidad de dominar instantáneamente una disciplina.\n\nTu número representa cuánto te gustaría dominarla",
                new KeyValuePair<string, string>("No me interesa absolutamente nada", "Daría cualquier cosa por conseguirlo")
            },
            {
                "Estás intentando dormir y escuchas un sonido procedente del salón.\n\nTu número representa lo preocupado que estarías",
                new KeyValuePair<string, string>("Sigues durmiendo tranquilamente", "Abandonas la casa")
            },
            {
                "Tienes que ponerle a tu hijo el nombre de un objeto cotidiano.\n\nTu número representa lo mal que quedaría ese nombre",
                new KeyValuePair<string, string>("Hasta suena bonito", "Te lo reprochará toda la vida")
            },
            {
                "Te ofrecen un millón de euros a cambio de renunciar para siempre a algo.\n\nTu número representa lo difícil que sería aceptar",
                new KeyValuePair<string, string>("¿Dónde tengo que firmar?", "Ni por todo el dinero del mundo")
            },
            {
                "Tienes que organizar una fiesta temática.\n\nTu número representa lo divertida que sería la temática",
                new KeyValuePair<string, string>("No vendría nadie", "La fiesta del siglo")
            },
            {
                "Se filtra públicamente una parte de tu teléfono móvil.\n\nTu número representa lo grave que sería para ti",
                new KeyValuePair<string, string>("No tengo nada que ocultar", "Abandono la sociedad")
            },
            {
                "El mundo entero tiene que adoptar una nueva ley absurda.\n\nTu número representa el caos que provocaría",
                new KeyValuePair<string, string>("La vida sigue igual", "Colapso de la civilización")
            },
            {
                "Tienes que convencer a alguien de que has llegado tarde por un motivo concreto.\n\nTu número representa lo creíble que sería tu excusa",
                new KeyValuePair<string, string>("No se lo cree nadie", "Imposible ponerlo en duda")
            },
            {
                "Tienes que subir a un ring a pelear contra un personaje real.\n\nTu número representa la dificultad de ganarle",
                new KeyValuePair<string, string>("Ganas sin esfuerzo", "Imposible ganar socio")
            },
            {
                "Te equivocas mandando un WhatsApp y lo mandas al grupo de la familia ¿como de vergonzoso es el mensaje?",
                new KeyValuePair<string, string>("Nada vergonzoso", "Muy vergonzoso")
            }
        };
    }
}
