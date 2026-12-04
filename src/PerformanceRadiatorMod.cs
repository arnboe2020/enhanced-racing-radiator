using EnhancedRacingRadiator.Cooling;
using MSCLoader;
using UnityEngine;

namespace EnhancedRacingRadiator
{
    /// <summary>
    /// MSCLoader entry point for the Enhanced Racing Radiator mod.
    /// </summary>
    public class EnhancedRacingRadiatorMod : Mod
    {
        public override string ID => "EnhancedRacingRadiator";
        public override string Name => "Enhanced Racing Radiator";
        public override string Author => "arnbo";
        public override string Version => "1.0.0";
        public override string Description => "Makes the Racing Radiator significantly stronger and caps coolant temp below 95°C under rev-limiter load.";

        private readonly RacingRadiatorController _controller = new RacingRadiatorController();

        public override void ModSetup()
        {
            SetupFunction(Setup.OnLoad, OnLoad);
            SetupFunction(Setup.OnNewGame, OnNewGame);
            SetupFunction(Setup.FixedUpdate, OnFixedUpdate);
            SetupFunction(Setup.Update, OnUpdate);
        }

        private void OnLoad()
        {
            _controller.Reset();
            ModConsole.Print("[EnhancedRacingRadiator] Mod loaded and working! Racing Radiator capped under 95°C.");
        }

        private void OnNewGame()
        {
            _controller.Reset();
        }

        private void OnFixedUpdate()
        {
            _controller.EnforceCeilingOnly();
        }

        private void OnUpdate()
        {
            bool justHooked;
            _controller.Update(Time.deltaTime, out justHooked);

            if (justHooked)
            {
                ModConsole.Print("[EnhancedRacingRadiator] Satsuma cooling system hooked (Racing Radiator boost active).");
            }
        }
    }
}
