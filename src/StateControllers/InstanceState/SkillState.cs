using System;
using Comfort.Common;
using EFT;
using EFT.Animations;
using System.Numerics;
using UnityEngine;
using static RealismCommonLib.Plugin;
using WeaponSkills = EFT.SkillManager.WeaponBuffsInfo;

namespace RealismCommonLib.StateControllers.InstanceState
{
    public class SkillState : MonoBehaviour
    {
        public SkillState(IntPtr pointer) : base(pointer)
        {
        }

        public WeaponSkills WeaponSkillBuffs
        {
            get
            {
                return PlayerStateInstance.Player.Skills.GetWeaponInfo(WeaponStateInstance.WeaponInstance);
            }

        }

        public float AimSkillADSBuff
        {
            get
            {
                return WeaponSkillBuffs.AimSpeed;
            }
        }

        public float StrengthSkillAimBuff
        {
            get
            {
                return PlayerStateInstance.Player.Skills.StrengthBuffAimFatigue.Value;
            }
        }

        public float StrengthLevel
        {
            get
            {
                return PlayerStateInstance.Player.Skills.Strength.SummaryLevel; 
            }
        }

        public float EndurancLevel
        {
            get
            {
                return PlayerStateInstance.Player.Skills.Endurance.SummaryLevel; 
            }
        }

        public float ReloadSkillMulti
        {
            get
            {
                return WeaponSkillBuffs.ReloadSpeed;
            }
        }

        public float FixSkillMulti
        {
            get
            {
                return WeaponSkillBuffs.FixSpeed;
            }
        }

        public float WeaponSkillErgo
        {
            get
            {
                return WeaponSkillBuffs.DeltaErgonomics;
            }
        }
    }
}
