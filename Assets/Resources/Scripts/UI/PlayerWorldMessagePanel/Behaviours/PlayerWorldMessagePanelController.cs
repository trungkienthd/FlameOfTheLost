using TMPro;
using UnityEngine;

namespace FlameOfTheLost
{
    public class PlayerWorldMessagePanelController : FOTLSingletonMonoBehaviour<PlayerWorldMessagePanelController>
    {
        // --- References ---
        [Header("References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _messageText;
        private GameObject PanelRoot => _panelRoot;
        private TMP_Text MessageText => _messageText;

        // --- Data / Configs ---
        [Header("Display")]
        [SerializeField, Min(0.1f)] private float _displayDuration = 3f;

        // --- Runtime ---
        private bool _isShowing;
        public bool IsShowing => _isShowing;

        private float _hideTime;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!this.IsShowing) return;

            if (Time.unscaledTime >= _hideTime)
            {
                this.Hide();
            }
        }

        // --- Public APIs ---
        public void Show(string message)
        {
            this.Show(message, _displayDuration);
        }
        public void Show(string message, float duration)
        {
            if (!this.isActiveAndEnabled) return;
            if (this.PanelRoot == null) return;
            if (this.MessageText == null) return;
            if (string.IsNullOrWhiteSpace(message)) return;

            this.MessageText.text = message;

            this.PanelRoot.SetActive(true);

            _isShowing = true;
            _hideTime = Time.unscaledTime + Mathf.Max(0.1f, duration);
        }
        public void Hide()
        {
            _isShowing = false;
            _hideTime = 0f;

            if (this.MessageText != null)
            {
                this.MessageText.text = string.Empty;
            }

            if (this.PanelRoot != null && this.PanelRoot != this.gameObject)
            {
                this.PanelRoot.SetActive(false);
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.PanelRoot == null || this.PanelRoot == this.gameObject)
            {
                Debug.LogError($"[{this.name}.{nameof(PlayerWorldMessagePanelController)}] Invalid Message Panel Root.", this);
            }

            if (this.MessageText == null)
            {
                Debug.LogError($"[{this.name}.{nameof(PlayerWorldMessagePanelController)}] Message Text is missing.", this);
            }
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.Hide();
        }
        protected override void CleanupStates()
        {
            this.Hide();

            base.CleanupStates();
        }
    }
}