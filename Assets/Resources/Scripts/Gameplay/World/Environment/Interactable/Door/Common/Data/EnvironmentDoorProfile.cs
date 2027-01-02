using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Door_New", menuName = "Data/FlameOfTheLost/World/Environment/Interactable/Door/EnvironmentDoorProfile")]
    public class EnvironmentDoorProfile : FOTLWorldObjectProfile
    {
        // --- Data / Configs ---
        //  1. Door Type
        [Header("Door Type")]
        [SerializeField] private EnvironmentDoorType _doorType = EnvironmentDoorType.SwitchControlled;
        public EnvironmentDoorType DoorType => _doorType;
        public bool IsAlwaysOpen => this.DoorType == EnvironmentDoorType.AlwaysOpen;
        public bool CanChangeState => this.DoorType == EnvironmentDoorType.SwitchControlled;

        //  2. Initial State
        [Header("Initial State")]
        [SerializeField] private bool _initiallyOpen = false;
        public bool InitiallyOpen => this.IsAlwaysOpen || _initiallyOpen;

        //  3. Opening Conditions
        [Header("Opening Conditions")]
        [SerializeField] private List<GameConditionRequirementEntry> _openingConditions = new();
        public IReadOnlyList<GameConditionRequirementEntry> OpeningConditions => _openingConditions;
        public bool HasOpeningConditions => _openingConditions != null && _openingConditions.Count > 0;

        //  4. Locked Interaction
        [Header("Locked Interaction")]
        [SerializeField] private int _interactionPromptPriority = 30;
        [SerializeField] private string _lockedPromptText = "Inspect Door";
        [SerializeField, TextArea(2, 4)] private string _lockedMessageText = "The door is locked for now.";
        public int InteractionPromptPriority => _interactionPromptPriority;
        public string LockedPromptText => _lockedPromptText;
        public string LockedMessageText => _lockedMessageText;

        //  5. Door Tiles
        [Header("Door Tiles")]
        [SerializeField] private List<EnvironmentDoorTileEntry> _tileEntries = new();
        public IReadOnlyList<EnvironmentDoorTileEntry> TileEntries => _tileEntries;

        //  6. Gate Direction
        [Header("Gate Direction")]
        [SerializeField] private EnvironmentDoorGateDirection _gateDirection = EnvironmentDoorGateDirection.LeftToRight;
        public EnvironmentDoorGateDirection GateDirection => _gateDirection;

        //  7. Blocking Colliders
        public bool RequiresBlockingColliders => this.CanChangeState || this.HasOpeningConditions;
    }
}