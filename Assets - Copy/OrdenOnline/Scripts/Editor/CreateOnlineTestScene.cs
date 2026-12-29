using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrdenOnline.Editor
{
    public static class CreateOnlineTestScene
    {
        [MenuItem("Orden Online/Crear escena de prueba")]
        public static void Create()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Orden Online", "Sal del modo Play antes de crear la escena.", "Aceptar");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Online");
            var transport = root.AddComponent<UnityTransport>();
            var network = root.AddComponent<NetworkManager>();
            if (network.NetworkConfig == null) network.NetworkConfig = new NetworkConfig();
            network.NetworkConfig.NetworkTransport = transport;
            network.NetworkConfig.EnableSceneManagement = false;
            network.NetworkConfig.ConnectionApproval = true;
            network.NetworkConfig.PlayerPrefab = null;
            transport.UseWebSockets = true;
            root.AddComponent<OnlineManager>();
            root.AddComponent<OnlineTestPanel>();

            var cameraObject = new GameObject("Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.13f, 0.15f, 0.19f);
            camera.orthographic = true;
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/OrdenOnlineTest.unity");
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                Debug.LogError("No se pudo guardar la escena.");
                return;
            }
            Selection.activeGameObject = root;
            Debug.Log("Escena de prueba creada: " + path + ". Añádela al perfil de compilación si vas a hacer un build.");
        }
    }
}
