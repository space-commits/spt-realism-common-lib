using EFT.InputSystem;

namespace RealismCommonLib.Keybinds
{
    // Sits in EFT's working combinations so a mod chord and a vanilla chord block each other by EFT's own rules
    internal sealed class ModKeyCombination : ToggleInputKeyCombination
    {
        // Never leave UpdateCommand, so they can't clash with real commands
        private const ECommand DownCommand = (ECommand)(-1000);
        private const ECommand UpCommand = (ECommand)(-1001);

        public readonly ModKeybind Bind;

        public ModKeyCombination(ModKeybind bind) : base(EGameKey.None, DownCommand, UpCommand)
        {
            Bind = bind;
        }

        public override bool IsLowerPriority(InputCombination combination)
        {
            // Blind fire is W/S + Alt, so walking would otherwise eat every Alt chord.
            // Vanilla's own Alt actions get priorities to beat it, and axes skip it the same way.
            if (combination is InputKeyCombination { GameKey: EGameKey.BlindShootAbove or EGameKey.BlindShootRight })
                return false;

            // EFT lets a chord ignore an axis whose modifier key is the chord's GameKey. Ours is None,
            // which matches every axis without a modifier, so we'd ignore smooth lean. Use the plain size rule.
            if (combination is InputAxisCombination)
                return combination.IsImportant || combination.GetInputCount() >= GetInputCount();

            return base.IsLowerPriority(combination);
        }

        public override ECommand UpdateCommand(float deltaTime)
        {
            ECommand command = base.UpdateCommand(deltaTime);

            if (command == DownCommand) Bind.OnDown();
            else if (command == UpCommand) Bind.OnUp();

            return ECommand.None;
        }

        // Keys claimed by a combination that's no longer updated would stay blocked for smaller chords
        public void ReleaseKeys()
        {
            if (InputKeys == null) return;

            foreach (IGameKey key in InputKeys)
            {
                if (key.InUseBy == this)
                {
                    key.InUseBy = null;
                    key.ReleaseNextFrame = false;
                }
            }
        }

        public override string ToString()
        {
            return $"Mod keybind {Bind.Name}";
        }
    }
}
