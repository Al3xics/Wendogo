using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wendogo
{
    /// <summary>
    /// Persistent network object created in the menu. It moves every client between the menu and the game scene.
    /// The match itself is run by <see cref="MatchNetwork"/>, in the game scene.
    /// </summary>
    public class ServerManager : NetworkBehaviour
    {
        public static ServerManager Instance { get; private set; }

        public string menuSceneName = "Menu";
        public string gameSceneName = "Game";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>Loads the game scene for everybody (host only).</summary>
        public void LaunchGame()
        {
            if (IsServer && SceneManager.GetActiveScene().name != gameSceneName)
                NetworkManager.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }

        /// <summary>Brings everybody back to the menu once the match is over (host only).</summary>
        public void ReturnToMenu()
        {
            if (IsServer) NetworkManager.SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
        }
    }
}
