using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class ColliderConfigurationEntry
    {
        // --- Configs ---
        [SerializeField] private ColliderType _colliderType = ColliderType.Box;

        [SerializeField] private BoxColliderConfigurationRecord     _boxConfiguration = new();
        [SerializeField] private CircleColliderConfigurationRecord  _circleConfiguration = new();
        [SerializeField] private CapsuleColliderConfigurationRecord _capsuleConfiguration = new();
        [SerializeField] private PolygonColliderConfigurationRecord _polygonConfiguration = new();

        public ColliderType ColliderType => _colliderType;

        // --- Public APIs ---
        public bool IsValid
        {
            get
            {
                ColliderConfigurationRecord configuration = this.ResolveConfiguration();

                return configuration != null && this.IsConfigurationValid(configuration);
            }
        }

        public Collider2D ConfigureCollider(GameObject targetGameObject)
        {
            return this.ConfigureCollider(targetGameObject, null, enableOnCompletion: true);
        }

        public Collider2D ConfigureCollider(GameObject targetGameObject, bool? forceTrigger)
        {
            return this.ConfigureCollider(targetGameObject, forceTrigger, enableOnCompletion: true);
        }
        public Collider2D ConfigureCollider(GameObject targetGameObject, bool? forceTrigger, bool enableOnCompletion)
        {
            if (targetGameObject == null) return null;

            ColliderConfigurationRecord configuration = this.ResolveConfiguration();

            if (configuration == null) return null;

            if (!this.IsConfigurationValid(configuration))
            {
                Debug.LogError($"[{targetGameObject.name}] Invalid Collider Configuration.", targetGameObject);
                return null;
            }

            this.DisableExistingColliders(targetGameObject);

            Collider2D collider = configuration.ConfigureCollider(targetGameObject);
            if (collider == null) return null;

            if (forceTrigger.HasValue)
            {
                collider.isTrigger = forceTrigger.Value;
            }

            this.DestroyUnexpectedColliders(targetGameObject, collider);

            collider.enabled = enableOnCompletion;

            return collider;
        }

        // --- Helpers ---
        //  1. Configuration
        private ColliderConfigurationRecord ResolveConfiguration()
        {
            return this.ColliderType switch
            {
                ColliderType.Box        => _boxConfiguration,
                ColliderType.Circle     => _circleConfiguration,
                ColliderType.Capsule    => _capsuleConfiguration,
                ColliderType.Polygon    => _polygonConfiguration,

                _ => null
            };
        }

        private bool IsConfigurationValid(ColliderConfigurationRecord configuration)
        {
            return configuration switch
            {
                BoxColliderConfigurationRecord      box     => box.Size.x > 0f && box.Size.y > 0f && box.EdgeRadius >= 0f,
                CircleColliderConfigurationRecord   circle  => circle.Radius > 0f,
                CapsuleColliderConfigurationRecord  capsule => capsule.Size.x > 0f && capsule.Size.y > 0f,
                PolygonColliderConfigurationRecord  polygon => this.IsPolygonConfigurationValid(polygon),

                _ => false
            };
        }

        private bool IsPolygonConfigurationValid(PolygonColliderConfigurationRecord configuration)
        {
            if (configuration.Paths == null || configuration.Paths.Count == 0) return false;

            foreach (PolygonColliderPathConfigurationEntry path in configuration.Paths)
            {
                if (path == null) return false;
                if (path.Points == null || path.Points.Count < 3) return false;
            }

            return true;
        }

        //  2. Collider Management
        private void DisableExistingColliders(GameObject targetGameObject)
        {
            Collider2D[] colliders = targetGameObject.GetComponents<Collider2D>();

            foreach (Collider2D collider in colliders)
            {
                collider.enabled = false;
            }
        }

        private void DestroyUnexpectedColliders(GameObject targetGameObject, Collider2D configuredCollider)
        {
            Collider2D[] colliders = targetGameObject.GetComponents<Collider2D>();

            foreach (Collider2D collider in colliders)
            {
                if (collider == configuredCollider) continue;

                collider.enabled = false;

                UnityEngine.Object.Destroy(collider);
            }
        }
    }
}