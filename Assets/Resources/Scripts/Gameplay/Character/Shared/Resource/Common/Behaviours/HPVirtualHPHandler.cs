using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class HPVirtualHPHandler : HPSubBehaviourBase
    {
        // --- Public APIs ---
        //  1. Virtual HP Grant
        public void SetVirtualHPGranted(int grantedMaxVirtualHP)
        {
            if (!this.EnsureBound()) return;

            int oldMaxVirtualHP = this.HPController.MaxVirtualHP;

            int newMaxVirtualHP = Mathf.Clamp(grantedMaxVirtualHP, 0, this.HPController.MaxValue);

            int delta = newMaxVirtualHP - oldMaxVirtualHP;

            int newCurrentVirtualHP = this.HPController.IsAlive && !this.HPController.IsDeathDisabled
                ? Mathf.Clamp(this.HPController.CurrentVirtualHP + delta, 0, newMaxVirtualHP)
                : 0;

            this.SetVirtualHP(newCurrentVirtualHP, newMaxVirtualHP);
        }

        //  2. Virtual HP Restoration
        public void RestoreVirtualHP(int amount)
        {
            if (!this.EnsureBound()) return;
            if (!this.HPController.IsAlive) return;
            if (this.HPController.IsDeathDisabled) return;
            if (amount <= 0) return;

            this.SetVirtualHP(this.HPController.CurrentVirtualHP + amount, this.HPController.MaxVirtualHP);
        }

        //  3. Max HP Adjustment
        public void ClampVirtualHPToMaxHP()
        {
            if (!this.EnsureBound()) return;

            int maxVirtualHP = Mathf.Min(this.HPController.MaxVirtualHP, this.HPController.MaxValue);

            int currentVirtualHP = Mathf.Min(this.HPController.CurrentVirtualHP, maxVirtualHP);

            this.SetVirtualHP(currentVirtualHP, maxVirtualHP);
        }

        // --- Internal APIs ---
        // Returns the remaining damage after Virtual HP absorption.
        internal int AbsorbDamageWithoutNotification(int damageAmount)
        {
            if (!this.EnsureBound()) return damageAmount;

            if (damageAmount <= 0) return 0;

            if (this.HPController.CurrentVirtualHP <= 0) return damageAmount;

            int absorbedDamage = Mathf.Min(damageAmount, this.HPController.CurrentVirtualHP);

            this.HPController.SetVirtualHPValuesWithoutNotification(this.HPController.CurrentVirtualHP - absorbedDamage, this.HPController.MaxVirtualHP);

            return damageAmount - absorbedDamage;
        }

        // --- Helpers ---
        private void SetVirtualHP(int currentVirtualHP, int maxVirtualHP)
        {
            int previousCurrent = this.HPController.CurrentVirtualHP;

            int previousMax = this.HPController.MaxVirtualHP;

            this.HPController.SetVirtualHPValuesWithoutNotification(currentVirtualHP, maxVirtualHP);

            if (previousCurrent == this.HPController.CurrentVirtualHP && previousMax == this.HPController.MaxVirtualHP) return;

            this.HPController.PublishVirtualHPChanged();
        }
    }
}