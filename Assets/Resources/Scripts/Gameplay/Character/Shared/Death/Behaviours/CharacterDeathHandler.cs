using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterDeathHandler : CharacterBehaviourControllerBase, ICharacterRefreshable
    {
        // --- References ---
        //  1. PLayer Spawner
        [Header("References - Player Spawner")]
        [SerializeField] private PlayerSpawnerController _playerSpawnerController;
        private PlayerSpawnerController PlayerSpawnerController => _playerSpawnerController;

        private CharacterResourcesController ResourcesController => this.CharacterRootController?.ResourcesController;
        private HPController HPController => this.ResourcesController?.HP;

        private CharacterVisualController VisualController => this.CharacterRootController.VisualController;

        //  2. Game Save (Player Only)
        [Header("References - Game Save (Player Only)")]
        [SerializeField] private GameSaveController _gameSaveController;
        private GameSaveController GameSaveController => _gameSaveController;

        // --- Runtime ---
        //  1. Runtime Death Cause
        private CharacterDeathCauseEntry LastDeathCause => this.HPController != null
            ? this.HPController.LastDeathCause
            : null;

        //  2. Subscription tracking
        private HPController _subscribedHPController;

        private CharacterVisualController _subscribedVisualController;

        private bool _eventBindingInitialized;

        //  3. Other Runtime States
        private bool _hasHandledTechnicalDeath = false;
        private bool _hasHandledDeathAnimationFinished = false;
        private bool _hasDistributedReward = false;
        private bool HasHandledTechnicalDeath
        {
            get => _hasHandledTechnicalDeath;
            set => _hasHandledTechnicalDeath = value;
        }
        private bool HasHandledDeathAnimationFinished
        {
            get => _hasHandledDeathAnimationFinished;
            set => _hasHandledDeathAnimationFinished = value;
        }
        private bool HasDistributedReward
        {
            get => _hasDistributedReward;
            set => _hasDistributedReward = value;
        }

        // --- Events ---
        public event Action<CharacterDeathContext> OnTechnicalDeath;

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            if (!_eventBindingInitialized) return;

            this.BindEvents();
        }
        private void OnDisable()
        {
            this.UnbindEvents();
        }

        // --- Public Methods ---
        //  1. ICharacterPlacementRefreshable Implementation
        public int RefreshmentConfigurePriority => 9;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.HasHandledTechnicalDeath = false;
            this.HasHandledDeathAnimationFinished = false;
            this.HasDistributedReward = false;
        }

        // --- Helpers ---
        //  1. Event Binding
        private void BindEvents()
        {
            this.UnbindEvents();

            _subscribedHPController = this.HPController;
            _subscribedVisualController = this.VisualController;

            if (_subscribedHPController != null)
            {
                _subscribedHPController.OnDeath += this.HandleTechnicalDeath;
            }

            if (_subscribedVisualController != null)
            {
                _subscribedVisualController.OnDeathAnimationFinished += this.HandleDeathAnimationFinished;
            }
        }
        private void UnbindEvents()
        {
            if (_subscribedHPController != null)
            {
                _subscribedHPController.OnDeath -= this.HandleTechnicalDeath;
            }

            if (_subscribedVisualController != null)
            {
                _subscribedVisualController.OnDeathAnimationFinished -= this.HandleDeathAnimationFinished;
            }

            _subscribedHPController = null;
            _subscribedVisualController = null;
        }

        //  2. Event Handlers
        //      2.1. Stage 1: Handle Death (technically)
        private void HandleTechnicalDeath(CharacterDeathCauseEntry deathCause)
        {
            if (this.HasHandledTechnicalDeath) return;
            this.HasHandledTechnicalDeath = true;

            CharacterDeathContext context = new CharacterDeathContext
            (
                character: this.CharacterRootController,
                deathCause: deathCause
            );

            this.OnTechnicalDeath?.Invoke(context);

            Debug.Log
            (
                $"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Character is technically dead. " +
                $"CauseType: {(deathCause != null ? deathCause.CauseType.ToString() : "None")}. " +
                $"SourceCharacter: {(deathCause?.SourceCharacter != null ? deathCause.SourceCharacter.name : "None")}.",
                this
            );

            // Automatically save persistent Player state before respawning.
            if (this.CharacterRootController is PlayerRootController)
            {
                this.TryAutoSaveOnPlayerDeath();
            }

            this.DisableDeathDisableableSystems(context);
        }

        private void DisableDeathDisableableSystems(CharacterDeathContext context)
        {
            if (this.CharacterRootController == null) return;

            var disableableSystems = this.CharacterRootController
                .GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<ICharacterDeathDisableable>()
                .OrderBy(system => system.DeathDisablePriority)
                .ToArray();

            foreach (ICharacterDeathDisableable disableableSystem in disableableSystems)
            {
                // A callback may have refreshed or removed the character.
                if (this.HPController == null || !this.HPController.IsDead) break;

                if (disableableSystem is UnityEngine.Object obj && obj == null) continue;

                try
                {
                    disableableSystem.DisableAfterCharacterDeath(context);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        //      2.2. Stage 2: Handle Death Animation Finished
        private void HandleDeathAnimationFinished()
        {
            if (!this.HasHandledTechnicalDeath) return;
            if (this.HPController == null) return;
            if (!this.HPController.IsDead) return;

            if (this.HasHandledDeathAnimationFinished) return;
            this.HasHandledDeathAnimationFinished = true;

            CharacterDeathCauseEntry deathCause = this.LastDeathCause;

            switch (this.CharacterRootController.Faction)
            {
                case CharacterFaction.Player:
                    this.RespawnPlayer();
                    break;

                case CharacterFaction.Enemy:
                case CharacterFaction.Ally:
                    this.TryDistributeRewardAfterDeath(deathCause);
                    this.DestroyCharacter();
                    break;

                case CharacterFaction.Neutral:
                default:
                    this.TryDistributeRewardAfterDeath(deathCause);
                    this.DestroyCharacter();
                    break;
            }
        }

        private bool TryDistributeRewardAfterDeath(CharacterDeathCauseEntry deathCause)
        {
            if (this.HasDistributedReward) return true;
            this.HasDistributedReward = true;

            if (deathCause == null) return false;
            if (deathCause.CauseType != CharacterDeathCauseType.OtherCharacter) return false;

            CharacterRootController receiverCharacter = deathCause.SourceCharacter;
            CharacterRootController defeatedCharacter = this.CharacterRootController;

            if (receiverCharacter == null) return false;
            if (defeatedCharacter == null) return false;
            if (receiverCharacter == defeatedCharacter) return false;

            bool distributed = CharacterRewardDistributionUtility.TryDistributeRewardFromDefeatedCharacter
            (
                receiverCharacter: receiverCharacter,
                defeatedCharacter: defeatedCharacter
            );

            //Debug.Log
            //(
            //    $"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Reward distributed. " +
            //    $"Receiver: {receiverCharacter.name}. " +
            //    $"Defeated: {defeatedCharacter.name}.",
            //    this
            //);

            return distributed;
        }

        private void RespawnPlayer()
        {
            if (this.PlayerSpawnerController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Player died, but no {nameof(PlayerSpawnerController)} was found.", this);
                return;
            }

            this.PlayerSpawnerController.RespawnPlayer();
        }

        private void DestroyCharacter()
        {
            if (this.CharacterRootController == null)
            {
                UnityEngine.Object.Destroy(this.gameObject);
                return;
            }

            UnityEngine.Object.Destroy(this.CharacterRootController.gameObject);
        }

        //  3. Automatic Saving (Player Only)
        private void TryAutoSaveOnPlayerDeath()
        {
            if (this.GameSaveController == null)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Cannot autosave player death: {nameof(GameSaveController)} is missing.", this);
                return;
            }

            if (!this.GameSaveController.SaveGame())
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Autosave failed on player death.", this);
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (this.CharacterRootController is not PlayerRootController) return;

            if (this.PlayerSpawnerController == null)
            {
                _playerSpawnerController = UnityEngine.Object.FindFirstObjectByType<PlayerSpawnerController>();
            }

            if (this.GameSaveController == null)
            {
                _gameSaveController = UnityEngine.Object.FindFirstObjectByType<GameSaveController>();
            }
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.CharacterRootController is not PlayerRootController) return;

            if (this.PlayerSpawnerController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Missing {nameof(PlayerSpawnerController)}.", this);
            }

            if (this.GameSaveController == null)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterDeathHandler)}] Missing {nameof(GameSaveController)}.", this);
            }
        }
        protected override void BindExternalReferences()
        {
            base.BindExternalReferences();

            _eventBindingInitialized = true;

            if (this.isActiveAndEnabled)
                this.BindEvents();
        }

        protected override void UnbindExternalReferences()
        {
            this.UnbindEvents();

            _eventBindingInitialized = false;

            base.UnbindExternalReferences();
        }
    }
}
