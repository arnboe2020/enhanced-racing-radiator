using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace EnhancedRacingRadiator.Cooling
{
    /// <summary>
    /// Upgrades the Racing Radiator's heat rejection so a fully upgraded Satsuma
    /// warms up naturally yet stays strictly under 95°C even on the rev limiter.
    /// </summary>
    internal sealed class RacingRadiatorController
    {
        // Thermal tuning parameters (°C and multiplier).
        private const float CoolingPowerMultiplier = 3.5f;
        private const float HighLoadDissipationStartTemp = 88.0f;
        private const float HighLoadRejectionFactor = 9.0f;
        private const float MaxSafeTempCelsius = 94.5f;
        private const float MaxSafePressure = 0.85f;
        private const float RebindRetryIntervalSeconds = 2.0f;

        private readonly CoolingFsmBinding _binding = new CoolingFsmBinding();
        private readonly Dictionary<FsmFloat, float> _baselineCoolingRates = new Dictionary<FsmFloat, float>();

        private float _rebindTimer;
        private bool _boostApplied;
        private bool _loggedHookSuccess;

        public bool HasLoggedHook => _loggedHookSuccess;

        /// <summary>
        /// Resets cached references when entering a new game or reloading a scene.
        /// </summary>
        public void Reset()
        {
            RestoreBaselineCoolingRates();
            _baselineCoolingRates.Clear();
            _rebindTimer = 0f;
            _boostApplied = false;
            _loggedHookSuccess = false;
        }

        /// <summary>
        /// Updates cooling physics once per frame. Returns true on the first frame the Satsuma hook succeeds.
        /// </summary>
        public bool Update(float deltaTime, out bool justHooked)
        {
            justHooked = false;

            if (!_binding.IsBound)
            {
                _rebindTimer -= deltaTime;
                if (_rebindTimer > 0f)
                {
                    return false;
                }

                _rebindTimer = RebindRetryIntervalSeconds;
                if (!_binding.TryBind())
                {
                    return false;
                }

                if (!_loggedHookSuccess)
                {
                    _loggedHookSuccess = true;
                    justHooked = true;
                }
            }

            bool racingRadiatorReady = _binding.IsRacingRadiatorActive() && _binding.HasCoolant();
            if (!racingRadiatorReady)
            {
                if (_boostApplied)
                {
                    RestoreBaselineCoolingRates();
                    _boostApplied = false;
                }

                return true;
            }

            ApplyCoolingRateBoost();
            ApplyHighLoadThermalClamp(deltaTime);
            return true;
        }

        /// <summary>
        /// Enforces the hard < 95°C cap without re-applying delta-time cooling decay.
        /// </summary>
        public void EnforceCeilingOnly()
        {
            if (!_binding.IsBound || !_binding.IsRacingRadiatorActive() || !_binding.HasCoolant())
            {
                return;
            }

            IList<FsmFloat> tempFloats = _binding.TemperatureFloats;
            for (int i = 0; i < tempFloats.Count; i++)
            {
                if (tempFloats[i].Value > MaxSafeTempCelsius)
                {
                    tempFloats[i].Value = MaxSafeTempCelsius;
                }
            }

            IList<FsmFloat> pressureFloats = _binding.PressureFloats;
            for (int i = 0; i < pressureFloats.Count; i++)
            {
                if (pressureFloats[i].Value > MaxSafePressure)
                {
                    pressureFloats[i].Value = MaxSafePressure;
                }
            }
        }

        private void ApplyCoolingRateBoost()
        {
            if (_boostApplied)
            {
                return;
            }

            IList<FsmFloat> coolingFloats = _binding.CoolingRateFloats;
            for (int i = 0; i < coolingFloats.Count; i++)
            {
                FsmFloat rate = coolingFloats[i];
                if (!_baselineCoolingRates.ContainsKey(rate))
                {
                    _baselineCoolingRates[rate] = rate.Value;
                }

                if (rate.Value > 0f)
                {
                    rate.Value = _baselineCoolingRates[rate] * CoolingPowerMultiplier;
                }
            }

            _boostApplied = true;
        }

        private void RestoreBaselineCoolingRates()
        {
            foreach (KeyValuePair<FsmFloat, float> entry in _baselineCoolingRates)
            {
                if (entry.Key != null)
                {
                    entry.Key.Value = entry.Value;
                }
            }
        }

        private void ApplyHighLoadThermalClamp(float deltaTime)
        {
            IList<FsmFloat> tempFloats = _binding.TemperatureFloats;
            for (int i = 0; i < tempFloats.Count; i++)
            {
                FsmFloat tempVar = tempFloats[i];
                float currentTemp = tempVar.Value;

                // Allow normal warm-up up to 88°C, then bleed excess limiter heat aggressively.
                if (currentTemp > HighLoadDissipationStartTemp)
                {
                    float excess = currentTemp - HighLoadDissipationStartTemp;
                    currentTemp -= excess * HighLoadRejectionFactor * Mathf.Clamp(deltaTime, 0.001f, 0.1f);
                }

                // Hard thermal ceiling strictly below 95°C so coolant never boils or pops the cap.
                if (currentTemp > MaxSafeTempCelsius)
                {
                    currentTemp = MaxSafeTempCelsius;
                }

                tempVar.Value = currentTemp;
            }

            // Keep coolant pressure below boil-over threshold while the racing radiator is active.
            IList<FsmFloat> pressureFloats = _binding.PressureFloats;
            for (int i = 0; i < pressureFloats.Count; i++)
            {
                if (pressureFloats[i].Value > MaxSafePressure)
                {
                    pressureFloats[i].Value = MaxSafePressure;
                }
            }

            // Prevent spurious boil/overheat flags while held below 95°C.
            IList<FsmBool> overheatBools = _binding.OverheatBools;
            for (int i = 0; i < overheatBools.Count; i++)
            {
                if (overheatBools[i].Value)
                {
                    overheatBools[i].Value = false;
                }
            }
        }
    }
}
