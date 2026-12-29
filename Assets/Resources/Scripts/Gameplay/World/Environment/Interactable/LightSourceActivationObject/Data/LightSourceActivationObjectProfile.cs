using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "LSActObj_New", menuName = "Data/FlameOfTheLost/World/Environment/Interactable/LightSourceActivationObjectProfile")]
    public class LightSourceActivationObjectProfile : FOTLWorldObjectProfile
    {
        // --- Data / Configs ---
        //  1. Light Source Requirements
        [Header("Light Source Requirements")]
        [SerializeField] private bool _acceptAnyLightSource = true;
        [SerializeField] private List<LightSourceType> _acceptedLightSourceTypes = new();
        public bool AcceptAnyLightSource => _acceptAnyLightSource;
        public IReadOnlyList<LightSourceType> AcceptedLightSourceTypes => _acceptedLightSourceTypes;

        //  2. Interaction
        [Header("Interaction")]
        [SerializeField] private PlayerInteractionType _interactionType = PlayerInteractionType.Hold;
        [SerializeField, Min(0.1f)] private float _holdDuration = 1.5f;
        [SerializeField] private int _interactionPromptPriority = 100;
        public PlayerInteractionType InteractionType => _interactionType;
        public float HoldDuration => Mathf.Max(0.1f, _holdDuration);
        public int InteractionPromptPriority => _interactionPromptPriority;

        // --- Public APIs ---
        //  1. Light Source Validation
        public bool IsLightSourceAccepted(LightSourceType lightSourceType)
        {
            if (lightSourceType == LightSourceType.None) return false;

            if (this.AcceptAnyLightSource) return true;

            if (this.AcceptedLightSourceTypes == null) return false;

            for (int i = 0; i < this.AcceptedLightSourceTypes.Count; i++)
            {
                if (this.AcceptedLightSourceTypes[i] == lightSourceType) return true;
            }

            return false;
        }

        //  2. Configuration Validation
        public bool HasValidLightSourceRequirement
        {
            get
            {
                if (this.AcceptAnyLightSource) return true;

                if (this.AcceptedLightSourceTypes == null) return false;
                if (this.AcceptedLightSourceTypes.Count == 0) return false;

                foreach (LightSourceType type in this.AcceptedLightSourceTypes)
                {
                    if (type == LightSourceType.None) return false;
                    if (!System.Enum.IsDefined(typeof(LightSourceType), type)) return false;
                }

                return true;
            }
        }
    }
}