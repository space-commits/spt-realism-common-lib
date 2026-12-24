using System;
using RealismCommonLib.Patches;
using UnityEngine;

namespace RealismCommonLib
{
    // A BepInEx 6 plugin isn't a MonoBehaviour, so its per-frame work lives here
    internal class PluginBehaviour : MonoBehaviour
    {
        public PluginBehaviour(IntPtr pointer) : base(pointer)
        {
        }

        void Update()
        {
            Plugin.UpdateFps();
            Utils.CurveDrawer.HandleInput();
            PlateTypesCheckPatch.ShowPendingNotice();
        }

        void OnGUI()
        {
            Utils.CurveDrawer.DrawGUI();
        }
    }
}
