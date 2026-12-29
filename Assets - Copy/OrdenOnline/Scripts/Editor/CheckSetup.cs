using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using System.Linq;
using System.Text;

namespace OrdenOnline.Editor
{
    internal static class CheckSetup
    {
        [MenuItem("Orden Online/Verificar instalación")]
        public static void Check()
        {
            var installed = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            var info = new StringBuilder();
            bool matches = Application.unityVersion == "6000.0.31f1";
            info.AppendLine("Editor " + Application.unityVersion + " (objetivo 6000.0.31f1)");
            void Inspect(string id, string expected)
            {
                var found = installed.FirstOrDefault(p => p.name == id);
                if (found == null || found.version != expected) matches = false;
                info.AppendLine(id + " = " + (found == null ? "ausente" : found.version)
                    + " (previsto " + expected + ")");
            }
            Inspect("com.unity.netcode.gameobjects", "2.7.0");
            Inspect("com.unity.services.multiplayer", "2.2.0");
            Inspect("com.unity.transport", "2.6.0");
            info.AppendLine(matches ? "Versiones coincidentes." :
                "Hay diferencias. Revisa Package Manager y la consola.");
            info.AppendLine("Este diagnóstico no prueba la conexión a Relay.");
            Debug.Log(info.ToString());
            EditorUtility.DisplayDialog("Orden Online · Instalación", info.ToString(), "Aceptar");
        }
    }
}
