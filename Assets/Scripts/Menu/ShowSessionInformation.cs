using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wendogo
{
    public class ShowSessionInformation : MonoBehaviour, ISessionLifecycleEvents, IPlayerSessionEvents
    {
        #region Variables

        [Header("References")]
        [Tooltip("Text component displaying the player's name.")]
        public TMP_Text playerNameText;
        
        [Tooltip("Text component displaying the session name.")]
        public TMP_Text sessionNameText;
        
        [Tooltip("Text component displaying the session code.")]
        public TMP_Text codeText;
        
        [Tooltip("Optional: button that copies the session code to clipboard (the joiners' list has none).")]
        public Button copyCodeButton;
        
        [Tooltip("Text component displaying the number of player currently in the session.")]
        public TMP_Text numberOfPlayerText;

        #endregion

        #region Session Events

        public void OnEnable()
        {
            SessionEventDispatcher.Instance.Register(this);
            UpdateNumberOfPlayer();
        }

        public void OnDisable()
        {
            SessionEventDispatcher.Instance.Unregister(this);
            UpdateNumberOfPlayer();
        }

        public void OnJoinedSession()
        {
            UpdateNumberOfPlayer();
            Debug.Log("[ShowSessionInformation] OnJoinedSession called.");
        }

        public void OnLeftSession()
        {
            UpdateNumberOfPlayer();
            Debug.Log("[ShowSessionInformation] OnLeftSession called.");
        }

        public void OnPlayerJoinedSession(string playerId)
        {
            UpdateNumberOfPlayer();
            Debug.Log("[ShowSessionInformation] OnPlayerJoinedSession called.");
        }

        public void OnPlayerLeftSession(string playerId)
        {
            Debug.Log("[ShowSessionInformation] OnPlayerLeftSession called.");
        }

        #endregion

        private void Awake()
        {
            if (playerNameText == null)
                Debug.LogError($"{nameof(playerNameText)} is missing !");
            if (sessionNameText == null)
                Debug.LogError($"{nameof(sessionNameText)} is missing !");
            if (codeText == null)
                Debug.LogError($"{nameof(codeText)} is missing !");
            if (numberOfPlayerText == null)
                Debug.LogError($"{nameof(numberOfPlayerText)} is missing !");
        }

        public void Initialize()
        {
            playerNameText.text = SessionManager.Instance.ActiveSession.CurrentPlayer.Properties[SessionConstants.PlayerNamePropertyKey].Value;
            sessionNameText.text = SessionManager.Instance.ActiveSession.Name;
            codeText.text = SessionManager.Instance.ActiveSession.Code;
            if (copyCodeButton)
                copyCodeButton.onClick.AddListener(CopySessionCodeToClipboard);
        }

        private void CopySessionCodeToClipboard()
        {
            // Deselect the button when clicked.
            EventSystem.current.SetSelectedGameObject(null);
            
            var code = codeText.text;

            if (SessionManager.Instance.ActiveSession?.Code == null || string.IsNullOrEmpty(code))
            {
                return;
            }

            // Copy the text to the clipboard.
            GUIUtility.systemCopyBuffer = code;
        }

        private void UpdateNumberOfPlayer()
        {
            numberOfPlayerText.text = $"{SessionManager.Instance.ActiveSession.PlayerCount} / {MultiConfigManager.Instance.multiplayerConfiguration.maxPlayers}";
        }
    }
}