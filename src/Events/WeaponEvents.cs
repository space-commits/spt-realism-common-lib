using EFT.InventoryLogic;
using System;

namespace RealismCommonLib.Events
{
    public readonly struct WeaponDrawArgs
    {
        public readonly Weapon Weapon;

        /// <summary>
        /// Double tap to the holster. EFT plays these faster.
        /// </summary>
        public readonly bool IsQuickDraw;

        /// <summary>
        /// The speed EFT picked, weapon skill included.
        /// </summary>
        public readonly float BaseSpeed;

        public WeaponDrawArgs(Weapon weapon, bool isQuickDraw, float baseSpeed)
        {
            Weapon = weapon;
            IsQuickDraw = isQuickDraw;
            BaseSpeed = baseSpeed;
        }
    }

    public static class WeaponEvents
    {
        /// <summary>
        /// A gun is about to be drawn and StatModifiers.DrawSpeed is applied right after this.
        /// The weapon state can still be the last gun's, so use the weapon passed in.
        /// </summary>
        public static event Action<WeaponDrawArgs>? WeaponDraw;

        internal static void RaiseWeaponDraw(WeaponDrawArgs args)
        {
            BaseEventHandler.RaiseEvent(WeaponDraw, args);
        }
    }
}
