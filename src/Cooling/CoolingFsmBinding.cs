using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace EnhancedRacingRadiator.Cooling
{
    /// <summary>
    /// Discovers and binds to Satsuma's PlayMaker cooling FSMs and Racing Radiator state
    /// without hard-failing if MSC updates or part instances shift in hierarchy.
    /// </summary>
    internal sealed class CoolingFsmBinding
    {
        private const string SatsumaObjectName = "SATSUMA(557kg, 248)";

        private static readonly string[] TempFloatNames =
        {
            "EngineTemp",
            "WaterTemp",
            "CoolantTemp",
            "Temperature",
            "Temp"
        };

        private static readonly string[] CoolingRateFloatNames =
        {
            "CoolingPower",
            "CoolingRate",
            "RadiatorCooling",
            "Cooling"
        };

        private static readonly string[] CoolantLevelFloatNames =
        {
            "Coolant",
            "Water",
            "CoolantLevel",
            "Fluid"
        };

        private static readonly string[] PressureFloatNames =
        {
            "Pressure",
            "CoolantPressure",
            "RadiatorPressure"
        };

        private readonly List<FsmFloat> _temperatureFloats = new List<FsmFloat>();
        private readonly List<FsmFloat> _coolingRateFloats = new List<FsmFloat>();
        private readonly List<FsmFloat> _coolantLevelFloats = new List<FsmFloat>();
        private readonly List<FsmFloat> _pressureFloats = new List<FsmFloat>();
        private readonly List<FsmBool> _overheatBools = new List<FsmBool>();

        private GameObject _satsuma;
        private GameObject _racingRadiator;
        private FsmBool _racingRadiatorInstalledBool;
        private FsmBool _racingRadiatorBoltedBool;

        public bool IsBound { get; private set; }

        public IList<FsmFloat> TemperatureFloats => _temperatureFloats;
        public IList<FsmFloat> CoolingRateFloats => _coolingRateFloats;
        public IList<FsmFloat> CoolantLevelFloats => _coolantLevelFloats;
        public IList<FsmFloat> PressureFloats => _pressureFloats;
        public IList<FsmBool> OverheatBools => _overheatBools;

        /// <summary>
        /// Attempts to locate the Satsuma, its Cooling FSM variables, and the Racing Radiator.
        /// </summary>
        public bool TryBind()
        {
            _satsuma = GameObject.Find(SatsumaObjectName);
            if (_satsuma == null)
            {
                return false;
            }

            ClearBindings();

            PlayMakerFSM[] satsumaFsms = _satsuma.GetComponentsInChildren<PlayMakerFSM>(true);
            for (int i = 0; i < satsumaFsms.Length; i++)
            {
                PlayMakerFSM fsm = satsumaFsms[i];
                if (fsm == null || fsm.FsmVariables == null)
                {
                    continue;
                }

                string fsmName = fsm.FsmName ?? string.Empty;
                string goName = fsm.gameObject != null ? (fsm.gameObject.name ?? string.Empty) : string.Empty;

                bool isCoolingContext =
                    fsmName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    fsmName.IndexOf("Radiator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Cool", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    goName.IndexOf("Radiator", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isCoolingContext)
                {
                    continue;
                }

                CollectMatchingFloats(fsm, TempFloatNames, _temperatureFloats);
                CollectMatchingFloats(fsm, CoolingRateFloatNames, _coolingRateFloats);
                CollectMatchingFloats(fsm, CoolantLevelFloatNames, _coolantLevelFloats);
                CollectMatchingFloats(fsm, PressureFloatNames, _pressureFloats);

                FsmBool overheat = fsm.FsmVariables.FindFsmBool("Overheat");
                if (overheat != null && !_overheatBools.Contains(overheat))
                {
                    _overheatBools.Add(overheat);
                }

                FsmBool boiling = fsm.FsmVariables.FindFsmBool("Boiling");
                if (boiling != null && !_overheatBools.Contains(boiling))
                {
                    _overheatBools.Add(boiling);
                }
            }

            // Fallback: check PlayMaker global variables in case MSC exposes EngineTemp/Coolant globally.
            if (PlayMakerGlobals.Instance != null && PlayMakerGlobals.Instance.Variables != null)
            {
                CollectGlobalFloats(PlayMakerGlobals.Instance.Variables, TempFloatNames, _temperatureFloats);
                CollectGlobalFloats(PlayMakerGlobals.Instance.Variables, CoolantLevelFloatNames, _coolantLevelFloats);
            }

            RefreshRacingRadiatorReference();

            IsBound = _temperatureFloats.Count > 0;
            return IsBound;
        }

        /// <summary>
        /// Checks whether the aftermarket Racing Radiator is currently installed (and bolted if tracked)
        /// on the Satsuma rather than sitting uninstalled or swapped for the stock radiator.
        /// </summary>
        public bool IsRacingRadiatorActive()
        {
            if (_satsuma == null)
            {
                return false;
            }

            if (_racingRadiator == null)
            {
                RefreshRacingRadiatorReference();
            }

            if (_racingRadiator != null)
            {
                bool isMountedOnSatsuma =
                    _racingRadiator.activeInHierarchy &&
                    _racingRadiator.transform.IsChildOf(_satsuma.transform);

                if (!isMountedOnSatsuma)
                {
                    return false;
                }

                if (_racingRadiatorBoltedBool != null && !_racingRadiatorBoltedBool.Value)
                {
                    return false;
                }

                return true;
            }

            // Fallback to DatabaseOrders FSM flags if the clone object was renamed.
            if (_racingRadiatorInstalledBool != null)
            {
                bool boltedOk = _racingRadiatorBoltedBool == null || _racingRadiatorBoltedBool.Value;
                return _racingRadiatorInstalledBool.Value && boltedOk;
            }

            return false;
        }

        /// <summary>
        /// Verifies the cooling loop contains coolant so an empty radiator still behaves realistically.
        /// </summary>
        public bool HasCoolant()
        {
            if (_coolantLevelFloats.Count == 0)
            {
                // If no explicit fluid float was found, do not block cooling boost.
                return true;
            }

            for (int i = 0; i < _coolantLevelFloats.Count; i++)
            {
                if (_coolantLevelFloats[i].Value > 0.25f)
                {
                    return true;
                }
            }

            return false;
        }

        private void RefreshRacingRadiatorReference()
        {
            _racingRadiator =
                GameObject.Find("racing radiator(Clone)") ??
                GameObject.Find("racing radiator");

            if (_racingRadiator != null)
            {
                PlayMakerFSM[] radiatorFsms = _racingRadiator.GetComponentsInChildren<PlayMakerFSM>(true);
                for (int i = 0; i < radiatorFsms.Length; i++)
                {
                    PlayMakerFSM fsm = radiatorFsms[i];
                    if (fsm == null || fsm.FsmVariables == null)
                    {
                        continue;
                    }

                    _racingRadiatorInstalledBool =
                        _racingRadiatorInstalledBool ??
                        fsm.FsmVariables.FindFsmBool("Installed");

                    _racingRadiatorBoltedBool =
                        _racingRadiatorBoltedBool ??
                        fsm.FsmVariables.FindFsmBool("Bolted");
                }
            }

            GameObject dbRacingRadiator = GameObject.Find("Database/DatabaseOrders/Racing Radiator");
            if (dbRacingRadiator != null)
            {
                PlayMakerFSM[] dbFsms = dbRacingRadiator.GetComponents<PlayMakerFSM>();
                for (int i = 0; i < dbFsms.Length; i++)
                {
                    PlayMakerFSM fsm = dbFsms[i];
                    if (fsm == null || fsm.FsmVariables == null)
                    {
                        continue;
                    }

                    _racingRadiatorInstalledBool =
                        _racingRadiatorInstalledBool ??
                        fsm.FsmVariables.FindFsmBool("Installed");

                    _racingRadiatorBoltedBool =
                        _racingRadiatorBoltedBool ??
                        fsm.FsmVariables.FindFsmBool("Bolted");
                }
            }
        }

        private static void CollectMatchingFloats(PlayMakerFSM fsm, string[] candidateNames, List<FsmFloat> target)
        {
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat variable = fsm.FsmVariables.FindFsmFloat(candidateNames[i]);
                if (variable != null && !target.Contains(variable))
                {
                    target.Add(variable);
                }
            }
        }

        private static void CollectGlobalFloats(FsmVariables globals, string[] candidateNames, List<FsmFloat> target)
        {
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat variable = globals.FindFsmFloat(candidateNames[i]);
                if (variable != null && !target.Contains(variable))
                {
                    target.Add(variable);
                }
            }
        }

        private void ClearBindings()
        {
            _temperatureFloats.Clear();
            _coolingRateFloats.Clear();
            _coolantLevelFloats.Clear();
            _pressureFloats.Clear();
            _overheatBools.Clear();
            _racingRadiator = null;
            _racingRadiatorInstalledBool = null;
            _racingRadiatorBoltedBool = null;
            IsBound = false;
        }
    }
}
