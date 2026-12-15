using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterTargetDetectionQueryHandler : CharacterTargetDetectionSubBehaviourBase
    {
        // --- Internal APIs ---
        //  1. Character Validation
        internal bool IsPhysicalCandidate(CharacterRootController character)
        {
            if (character == null) return false;

            if (this.CharacterRootController == null) return false;

            if (character == this.CharacterRootController) return false;

            return character.gameObject.activeInHierarchy;
        }

        internal bool IsValidTarget(CharacterRootController target)
        {
            if (!this.IsPhysicalCandidate(target)) return false;

            if (target.HPController != null && target.HPController.IsDead) return false;

            return CharacterTargetValidationUtility.CanTarget(this.CharacterRootController, target);
        }

        //  2. Character Detection Queries
        internal bool ContainsDetectedCharacter(CharacterRootController character, CharacterTargetDetectionRangeType? rangeType, bool requireValidTarget)
        {
            if (!this.CanQuery()) return false;

            if (!this.IsValidCharacterForQuery(character, requireValidTarget)) return false;

            foreach (var entry in this.TargetDetectionHandler.DetectedCharactersBySource)
            {
                CharacterTargetDetectionSourceSubBehaviourBase source = entry.Key;

                if (!this.MatchesSource(source, rangeType)) continue;

                if (entry.Value.Contains(character)) return true;
            }

            return false;
        }

        //  3. Nearest Character Selection
        internal CharacterRootController ResolveNearestCharacter(CharacterTargetDetectionRangeType? rangeType, bool requireValidTarget, Predicate<CharacterRootController> additionalFilter)
        {
            if (!this.CanQuery()) return null;

            Vector2 selfPosition = this.CharacterRootController.transform.position;

            CharacterRootController nearestCharacter = null;

            float nearestSqrDistance = float.MaxValue;

            foreach (var entry in this.TargetDetectionHandler.DetectedCharactersBySource)
            {
                CharacterTargetDetectionSourceSubBehaviourBase source = entry.Key;

                if (!this.MatchesSource(source, rangeType)) continue;

                foreach (CharacterRootController character in entry.Value)
                {
                    if (!this.IsValidCharacterForQuery(character, requireValidTarget, additionalFilter)) continue;

                    Vector2 direction = (Vector2)character.transform.position - selfPosition;

                    float sqrDistance = direction.sqrMagnitude;
                    if (sqrDistance >= nearestSqrDistance) continue;

                    nearestSqrDistance = sqrDistance;
                    nearestCharacter = character;
                }
            }

            return nearestCharacter;
        }

        //  4. Multiple Character Collection
        internal int CollectDetectedCharacters(CharacterTargetDetectionRangeType? rangeType, HashSet<CharacterRootController> results, bool requireValidTarget, Predicate<CharacterRootController> additionalFilter)
        {
            if (results == null) return 0;

            results.Clear();

            if (!this.CanQuery()) return 0;

            foreach (var entry in this.TargetDetectionHandler.DetectedCharactersBySource)
            {
                CharacterTargetDetectionSourceSubBehaviourBase source = entry.Key;

                if (!this.MatchesSource(source, rangeType)) continue;

                foreach (CharacterRootController character in entry.Value)
                {
                    if (!this.IsValidCharacterForQuery(character, requireValidTarget, additionalFilter)) continue;

                    results.Add(character);
                }
            }

            return results.Count;
        }

        // --- Helpers ---
        //  1. Query State
        private bool CanQuery()
        {
            return this.IsBound && this.TargetDetectionHandler.CanDetect;
        }

        //  2. Source Validation
        private bool MatchesSource(CharacterTargetDetectionSourceSubBehaviourBase source, CharacterTargetDetectionRangeType? rangeType)
        {
            if (!this.TargetDetectionHandler.IsSourceActive(source)) return false;

            return !rangeType.HasValue || source.RangeType == rangeType.Value;
        }

        //  3. Character Validation
        private bool IsValidCharacterForQuery(CharacterRootController character, bool requireValidTarget, Predicate<CharacterRootController> additionalFilter = null)
        {
            bool isValid = requireValidTarget
                ? this.IsValidTarget(character)
                : this.IsPhysicalCandidate(character);

            if (!isValid) return false;

            return additionalFilter == null || additionalFilter(character);
        }
    }
}