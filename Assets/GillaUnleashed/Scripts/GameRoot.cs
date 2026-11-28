using UnityEngine;

namespace GillaUnleashed
{
    /// <summary>
    /// Starts the game automatically in any scene: press Play and the whole world is built.
    /// </summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindObjectOfType<GameRoot>() != null) return;
            new GameObject("Gilla Unleashed").AddComponent<GameRoot>();
        }
    }

    public class GameRoot : MonoBehaviour
    {
        void Awake()
        {
            // We bring our own camera and lights.
            foreach (var c in FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsOfType<Light>()) l.enabled = false;

            VRInput.UseFloorOrigin();
            WorldBuilder.Build(transform);
            PlayerRig.Create(WorldBuilder.SpawnPoint);
            Avatar.Create();

            gameObject.AddComponent<Hud>();
            gameObject.AddComponent<ModMenu>();
            gameObject.AddComponent<ModRunner>();
            gameObject.AddComponent<ModTools>();
            gameObject.AddComponent<UltimateRunner>();
            gameObject.AddComponent<Voice>();
            gameObject.AddComponent<DesktopClicker>();

            Hud.Toast("WELCOME TO GILLA UNLEASHED");
            Hud.Toast("Press X to open your mod menu");
        }
    }
}
