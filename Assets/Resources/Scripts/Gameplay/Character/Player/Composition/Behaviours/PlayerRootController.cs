using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameOfTheLost
{
    public class PlayerRootController : CharacterRootController<PlayerCharacterProfile>
    {
        // --- Data / Configs ---
        public PlayerCharacterProfile PlayerProfile => this.TypedProfile;

        // --- References ---
        [Header("References (Player-only)")]
        [SerializeField] private PlayerInput _playerInput;
        [SerializeField] private PlayerCarryLoadoutController _playerCarryLoadoutController;
        [SerializeField] private PlayerInteractionHandler _playerInteractionHandler;
        [SerializeField] private PlayerCraftingController _playerCraftingController;
        public PlayerInput PlayerInput => _playerInput;
        public PlayerCarryLoadoutController CarryLoadoutController => _playerCarryLoadoutController;
        public PlayerInteractionHandler InteractionHandler => _playerInteractionHandler;
        public PlayerCraftingController CraftingController => _playerCraftingController;

        public PlayerInputHandler PlayerInputHandler => base.InputHandler as PlayerInputHandler;

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.PlayerInput                    == null) _playerInput                   = this.GetComponentInChildren<PlayerInput>(true);
            if (this.CarryLoadoutController   == null) _playerCarryLoadoutController  = this.GetComponentInChildren<PlayerCarryLoadoutController>(true);
            if (this.InteractionHandler       == null) _playerInteractionHandler      = this.GetComponentInChildren<PlayerInteractionHandler>(true);
            if (this.CraftingController       == null) _playerCraftingController      = this.GetComponentInChildren<PlayerCraftingController>(true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.PlayerInput == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(UnityEngine.InputSystem.PlayerInput)} assigned.", this);
            }   
            
            if (this.PlayerInputHandler == null)
            {
                Debug.LogError($"{this.gameObject.name}.{this.GetType().Name} {nameof(CharacterInputHandler)} must be a {nameof(PlayerInputHandler)}.", this);
            }

            if (this.CarryLoadoutController == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(PlayerCarryLoadoutController)} assigned.", this);
            }

            if (this.InteractionHandler == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(PlayerInteractionHandler)} assigned.", this);
            }

            if (this.CraftingController == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(PlayerCraftingController)} assigned.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.CarryLoadoutController?.Bind(this);
            this.InteractionHandler?.Bind(this);
            this.CraftingController?.Bind(this);
        }
        protected override void UnbindInternalReferences()
        {
            base.UnbindInternalReferences();

            this.CraftingController?.Unbind(this);
            this.InteractionHandler?.Unbind(this);
            this.CarryLoadoutController?.Unbind(this);
        }
    }
}
