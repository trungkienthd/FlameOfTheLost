using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GorVakhCombatHandler : GorVakhBrainSubBehaviourBase
    {
        // --- Statics ---
        //  1. Combo Definitions
        private static readonly GorVakhAttackType[] RelentlessAssault =
        {
            GorVakhAttackType.Normal,
            GorVakhAttackType.Normal,
            GorVakhAttackType.InnateSpecial
        };

        private static readonly GorVakhAttackType[] CrushingAssault =
        {
            GorVakhAttackType.Normal,
            GorVakhAttackType.InnateSpecial
        };

        private static readonly GorVakhAttackType[] Earthbreaker =
        {
            GorVakhAttackType.Normal,
            GorVakhAttackType.SeismicRupture
        };

        private static readonly GorVakhAttackType[] DoubleSweep =
        {
            GorVakhAttackType.Normal,
            GorVakhAttackType.Normal
        };

        private static readonly GorVakhAttackType[] SingleSweep =
        {
            GorVakhAttackType.Normal
        };

        private static readonly GorVakhAttackType[] SingleCrush =
        {
            GorVakhAttackType.InnateSpecial
        };

        private static readonly GorVakhAttackType[] SingleRupture =
        {
            GorVakhAttackType.SeismicRupture
        };

        private static readonly GorVakhAttackType[] Fury =
        {
            GorVakhAttackType.WarlordsFury
        };

        // --- Runtime ---
        private readonly HashSet<CharacterRootController> _detectedOpponents = new();

        private GorVakhAttackType[] _activeCombo;

        [Header("Runtime")]
        [SerializeField] private int _currentComboIndex;
        [SerializeField] private bool _waitingForAttackCompletion;
        [SerializeField] private uint _activeAttackSequence;
        [SerializeField] private float _nextComboAttackTime;
        [SerializeField] private float _nextInnateSpecialTime;
        [SerializeField] private float _nextSeismicRuptureTime;
        [SerializeField] private float _nextWarlordsFuryTime;

        public bool IsComboActive => _activeCombo != null;

        private RuntimeWeapon ActiveWeapon => this.CombatLoadoutController?.ActiveEquippedRuntimeWeapon;

        // --- Public APIs ---
        public bool EnsureWeaponEquipped()
        {
            if (this.ActiveWeapon != null) return true;

            if (this.EnemyInputHandler == null) return false;

            this.EnemyInputHandler.TryRequestQuickEquipWeapon();

            return this.ActiveWeapon != null;
        }

        public bool TryBeginCombo()
        {
            if (!this.IsBound || this.Config == null) return false;

            if (this.IsComboActive) return false;
            if (!this.EnsureWeaponEquipped()) return false;

            if (!this.GorVakhBrain.HasValidEngagedTarget()) return false;

            float distance = this.GorVakhBrain.GetTargetDistance();

            // a. Empowerment opportunity.
            if (this.ShouldUseWarlordsFury() && this.TryBegin(Fury)) return true;

            bool normalAvailable    = this.CanExecute(GorVakhAttackType.Normal);
            bool heavyAvailable     = this.CanExecute(GorVakhAttackType.InnateSpecial);
            bool areaAvailable      = this.CanExecute(GorVakhAttackType.SeismicRupture);

            // b. Melee combos.
            if (normalAvailable)
            {
                if (areaAvailable && this.CountNearbyOpponents() >= this.Config.EarthbreakerMinimumOpponentCount && Random.value < this.Config.EarthbreakerComboChance)
                {
                    if (this.TryBegin(Earthbreaker)) return true;
                }

                if (heavyAvailable)
                {
                    if (Random.value < this.Config.LongComboChance)
                    {
                        if (this.TryBegin(RelentlessAssault)) return true;
                    }

                    if (this.TryBegin(CrushingAssault)) return true;
                }

                if (Random.value < this.Config.LongComboChance)
                {
                    if (this.TryBegin(DoubleSweep)) return true;
                }

                return this.TryBegin(SingleSweep);
            }

            // c. Independent innate special attack.
            if (heavyAvailable)
            {
                if (this.TryBegin(SingleCrush)) return true;
            }

            // d. Ground-targeted skill outside ordinary melee range.
            if (distance > this.Config.NormalAttackRange && areaAvailable)
            {
                return this.TryBegin(SingleRupture);
            }

            return false;
        }

        public void TickActiveCombo()
        {
            if (!this.IsComboActive) return;

            if (this.CombatController == null)
            {
                this.FinishCombo();
                return;
            }

            // Wait until the currently committed attack ends.
            if (_waitingForAttackCompletion)
            {
                if (this.CombatController.IsInAttackWindow) return;

                bool completedNaturally = this.CombatController.AttackSequence == _activeAttackSequence && this.CombatController.DidLastAttackWindowComplete;

                _waitingForAttackCompletion = false;

                if (!completedNaturally)
                {
                    this.FinishCombo();
                    return;
                }

                _currentComboIndex++;

                if (_currentComboIndex >= _activeCombo.Length)
                {
                    this.FinishCombo();
                    return;
                }

                _nextComboAttackTime = Time.time + this.Config.ComboAttackInterval;

                this.GorVakhBrain.SetAIState(GorVakhAIState.PreparingAttack);

                return;
            }

            // The target has escaped or is no longer valid.
            if (!this.GorVakhBrain.HasValidEngagedTarget())
            {
                this.FinishCombo();
                return;
            }

            // A hit reaction between committed attacks breaks the combo.
            if (this.EnemyInputHandler != null && this.EnemyInputHandler.IsHitSequenceInputBlocked)
            {
                this.FinishCombo();
                return;
            }

            if (Time.time < _nextComboAttackTime) return;

            // Each subsequent attack must independently pass range, progression, input and resource gates.
            if (!this.TryStartCurrentAttack())
            {
                this.FinishCombo();
            }
        }

        public void CancelCombo()
        {
            _activeCombo = null;
            _currentComboIndex = 0;
            _waitingForAttackCompletion = false;
            _activeAttackSequence = 0;
            _nextComboAttackTime = 0f;
        }

        public void ResetCombatRuntime()
        {
            this.CancelCombo();

            _nextInnateSpecialTime = 0f;
            _nextSeismicRuptureTime = 0f;
            _nextWarlordsFuryTime = 0f;

            _detectedOpponents.Clear();
        }

        // --- Helpers ---
        //  1. Combo Execution
        private bool TryBegin(GorVakhAttackType[] combo)
        {
            if (combo == null || combo.Length == 0) return false;

            _activeCombo = combo;
            _currentComboIndex = 0;
            _waitingForAttackCompletion = false;

            if (this.TryStartCurrentAttack()) return true;

            this.CancelCombo();
            return false;
        }

        private bool TryStartCurrentAttack()
        {
            if (!this.IsComboActive) return false;

            if (_currentComboIndex >= _activeCombo.Length) return false;

            GorVakhAttackType attackType = _activeCombo[_currentComboIndex];

            if (!this.CanExecute(attackType)) return false;

            SkillProfile skill = this.ResolveSkill(attackType);

            if (skill == null) return false;

            this.GorVakhBrain.StopMovement();
            this.GorVakhBrain.FaceEngagedTarget();

            bool accepted;

            if (attackType == GorVakhAttackType.Normal)
            {
                accepted = this.EnemyInputHandler.TryRequestNormalAttack(this.Config.AttackSide);
            }
            else
            {
                if (this.ActiveWeapon.ActiveSpecialSkill != skill)
                {
                    if (!this.EnemyInputHandler.TryRequestSetActiveWeaponSpecialSkill(skill)) return false;
                }

                accepted = this.EnemyInputHandler.TryRequestSpecialAttack(this.Config.AttackSide);
            }

            if (!accepted) return false;

            // Resource payment or an attack-start effect may synchronously change the character's life state.
            if (!this.IsComboActive || this.GorVakhBrain.IsBrainActivityBlocked) return true;

            _activeAttackSequence = this.CombatController.AttackSequence;

            _waitingForAttackCompletion = true;

            this.CommitSkillReuseDelay(attackType);

            this.GorVakhBrain.SetAIState(GorVakhAIState.ExecutingCombo);

            return true;
        }

        private void FinishCombo()
        {
            this.CancelCombo();

            if (!this.GorVakhBrain.IsBrainActivityBlocked)
            {
                this.GorVakhBrain.BeginRecovery();
            }
        }

        //  2. Skill Resolution
        private SkillProfile ResolveSkill(GorVakhAttackType attackType)
        {
            RuntimeWeapon weapon = this.ActiveWeapon;

            if (weapon == null) return null;

            return attackType switch
            {
                GorVakhAttackType.Normal            => weapon.NormalSkill,
                GorVakhAttackType.InnateSpecial     => weapon.Profile.InnateSpecialSkill,
                GorVakhAttackType.SeismicRupture    => this.Config.SeismicRupture,
                GorVakhAttackType.WarlordsFury      => this.Config.WarlordsFury,

                _ => null
            };
        }

        private bool CanExecute(GorVakhAttackType attackType)
        {
            if (this.CombatController == null || this.EnemyInputHandler == null || this.ActiveWeapon == null) return false;

            if (!this.GorVakhBrain.HasValidEngagedTarget()) return false;

            if (this.GorVakhBrain.IsBrainActivityBlocked) return false;

            if (this.EnemyInputHandler.IsHitSequenceInputBlocked) return false;

            if (this.CombatController.IsInAttackWindow) return false;

            if (attackType == GorVakhAttackType.Normal)
            {
                if (this.CombatController.IsAttackLocked) return false;
            }
            else if (this.CombatController.IsSpecialAttackLocked)
            {
                return false;
            }

            SkillProfile skill = this.ResolveSkill(attackType);

            if (skill == null) return false;

            if (!skill.IsCompatibleWithWeaponType(this.ActiveWeapon.Profile.Type)) return false;

            if (skill.DefaultProvisionType == SkillProvisionType.CharacterLearned)
            {
                if (this.InventoryController == null || !this.InventoryController.HasLearnedSpecialSkill(skill)) return false;
            }

            var progression = this.BossRootController?.ProgressionController;
            if (progression != null && !skill.CanBeUsedBy(progression)) return false;

            if (!this.IsSkillReuseAvailable(attackType)) return false;

            if (!this.IsTargetWithinSkillRange(attackType)) return false;

            // Planning check only. The Combat system remains responsible for paying the actual resource cost.
            return this.ResourcesController != null && this.ResourcesController.CheckCost(skill.ResourceCost).IsAccepted;
        }

        private bool IsTargetWithinSkillRange(GorVakhAttackType attackType)
        {
            float distance = this.GorVakhBrain.GetTargetDistance();

            return attackType switch
            {
                GorVakhAttackType.Normal            => distance <= this.Config.NormalAttackRange,
                GorVakhAttackType.InnateSpecial     => distance <= this.Config.InnateSpecialRange,
                GorVakhAttackType.SeismicRupture    => distance <= this.Config.SeismicRuptureRange,
                GorVakhAttackType.WarlordsFury => true,

                _ => false
            };
        }

        //  3. Skill Reuse Policies
        private bool IsSkillReuseAvailable(GorVakhAttackType attackType)
        {
            return attackType switch
            {
                GorVakhAttackType.Normal => true,
                GorVakhAttackType.InnateSpecial     => Time.time >= _nextInnateSpecialTime,
                GorVakhAttackType.SeismicRupture    => Time.time >= _nextSeismicRuptureTime,
                GorVakhAttackType.WarlordsFury      => Time.time >= _nextWarlordsFuryTime,

                _ => false
            };
        }

        private void CommitSkillReuseDelay(GorVakhAttackType attackType)
        {
            switch (attackType)
            {
                case GorVakhAttackType.InnateSpecial:
                    _nextInnateSpecialTime = Time.time + this.Config.InnateSpecialReuseDelay;
                    break;

                case GorVakhAttackType.SeismicRupture:
                    _nextSeismicRuptureTime = Time.time + this.Config.SeismicRuptureReuseDelay;
                    break;

                case GorVakhAttackType.WarlordsFury:
                    _nextWarlordsFuryTime = Time.time + this.Config.WarlordsFuryReuseDelay;
                    break;
            }
        }

        //  4. Situational Decisions
        private bool ShouldUseWarlordsFury()
        {
            if (this.ResourcesController?.HP == null) return false;

            int maximumHP = this.ResourcesController.HP.MaxValue;
            if (maximumHP <= 0) return false;

            float hpRatio = (float)this.ResourcesController.HP.CurrentValue / maximumHP;
            if (hpRatio > this.Config.WarlordsFuryHPThreshold) return false;

            return this.CanExecute(GorVakhAttackType.WarlordsFury);
        }

        private int CountNearbyOpponents()
        {
            if (this.TargetDetectionHandler == null) return 0;

            _detectedOpponents.Clear();

            this.TargetDetectionHandler.CollectDetectedTargets
            (
                _detectedOpponents,
                target => target != null && target.IsAlive && Vector2.Distance(this.GorVakhBrain.CurrentPosition, target.transform.position) <= this.Config.NearbyOpponentRadius
            );

            return _detectedOpponents.Count;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CleanupStates()
        {
            this.ResetCombatRuntime();

            base.CleanupStates();
        }
    }
}