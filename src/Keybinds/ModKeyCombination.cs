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
