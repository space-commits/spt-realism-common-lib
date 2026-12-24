using System;
using Comfort.Common;
using EFT;
using EFT.Animations;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using RealismCommonLib.StateControllers.InstanceState;
using RealismCommonLib.Utils;
using UnityEngine;

namespace RealismCommonLib.StateControllers.GlobalState
{
    public class GameState : MonoBehaviour
    {
        public GameState(IntPtr pointer) : base(pointer)
        {
        }

        private TimeInterval _checkGate = new TimeInterval(0.25f);

        public bool IsInHideout { get; private set; } = false;

        public bool PlayerIsReady { get; private set; } = false;

        public bool PlayerIsInRaidOrHideout 
        {
            get 
            {
                return PlayerIsReady || IsInHideout;
            }     
        }

        void Update()
        {
            if (_checkGate.Ready()) 
               CheckIsReady();
        }

        public Player? GetYourPlayer()
        {
            GameWorld gameWorld = Singleton<GameWorld>.Instance;
            if (gameWorld == null) return null;
            return gameWorld.MainPlayer;
        }

        public Player GetPlayerByProfileId(string id)
        {
            GameWorld gameWorld = Singleton<GameWorld>.Instance;
            return gameWorld.GetAlivePlayerByProfileID(id);
        }

        //TODO: replace this polling with events. Might not be reliable unless it runs every frame, and can leak exceptions.
        public void CheckIsReady()
        {
            GameWorld gameWorld = Singleton<GameWorld>.Instance;
            SessionResultPanel sessionResultPanel = Singleton<SessionResultPanel>.Instance;

            Player? gameWorldPlayer = gameWorld?.MainPlayer;

            if (gameWorld == null || gameWorld.AllAlivePlayersList == null || gameWorldPlayer == null || sessionResultPanel != null)
            {
                PlayerIsReady = false;
                IsInHideout = false;
                return;
            }

            PlayerIsReady = gameWorldPlayer.IsYourPlayer;
            IsInHideout = gameWorldPlayer is HideoutPlayer;
        }
    }
}
