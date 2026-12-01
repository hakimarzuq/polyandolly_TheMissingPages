using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using Chapter1.BridgePatching;
using Chapter1.CliffClimbing;
using Chapter2.Catapult;
using Chapter2.Farmland;
using Chapter3.HouseAssembly;
using Chapter4.Sockets;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Zero-allocation O(1) runtime registry replacing repeated FindObjectsByType/FindAnyObjectByType scans in hot paths.
    /// Entities self-register in OnEnable/OnDisable; EditMode tests cleanly fall back to scene queries.
    /// </summary>
    public static class RuntimeEntityRegistry
    {
        private static PolyController _poly;
        private static OllyController _olly;
        private static OllyTelekinesis _telekinesis;

        private static readonly List<BasePlayerController> _players = new List<BasePlayerController>(4);
        private static readonly List<TutorialNpc> _tutorialNpcs = new List<TutorialNpc>(16);
        private static readonly List<BridgeSocket> _bridgeSockets = new List<BridgeSocket>(8);
        private static readonly List<RampSocket> _rampSockets = new List<RampSocket>(8);
        private static readonly List<CatapultBucketSocket> _catapultSockets = new List<CatapultBucketSocket>(4);
        private static readonly List<FarmPlotSocketManager> _farmPlots = new List<FarmPlotSocketManager>(8);
        private static readonly List<HouseSocket> _houseSockets = new List<HouseSocket>(8);
        private static readonly List<HouseSocketManager> _houseManagers = new List<HouseSocketManager>(4);
        private static readonly List<UfoFloorSocket> _ufoSockets = new List<UfoFloorSocket>(8);

        // Scratch lists reserved for EditMode (!Application.isPlaying) fallback where OnEnable does not execute.
        private static readonly List<BasePlayerController> _editFallbackPlayers = new List<BasePlayerController>(4);
        private static readonly List<TutorialNpc> _editFallbackNpcs = new List<TutorialNpc>(16);
        private static readonly List<BridgeSocket> _editFallbackBridgeSockets = new List<BridgeSocket>(8);
        private static readonly List<RampSocket> _editFallbackRampSockets = new List<RampSocket>(8);
        private static readonly List<CatapultBucketSocket> _editFallbackCatapultSockets = new List<CatapultBucketSocket>(4);
        private static readonly List<FarmPlotSocketManager> _editFallbackFarmPlots = new List<FarmPlotSocketManager>(8);
        private static readonly List<HouseSocket> _editFallbackHouseSockets = new List<HouseSocket>(8);
        private static readonly List<HouseSocketManager> _editFallbackHouseManagers = new List<HouseSocketManager>(4);
        private static readonly List<UfoFloorSocket> _editFallbackUfoSockets = new List<UfoFloorSocket>(8);

        private static Camera _cachedPolyCam;
        private static Camera _cachedOllyCam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            _poly = null;
            _olly = null;
            _telekinesis = null;
            _cachedPolyCam = null;
            _cachedOllyCam = null;

            _players.Clear();
            _tutorialNpcs.Clear();
            _bridgeSockets.Clear();
            _rampSockets.Clear();
            _catapultSockets.Clear();
            _farmPlots.Clear();
            _houseSockets.Clear();
            _houseManagers.Clear();
            _ufoSockets.Clear();
        }

        public static void Register(BasePlayerController player)
        {
            if (player == null) return;
            if (!_players.Contains(player)) _players.Add(player);

            if (player is PolyController poly) _poly = poly;
            else if (player is OllyController olly) _olly = olly;
        }

        public static void Unregister(BasePlayerController player)
        {
            _players.Remove(player);
            if (_poly == player) _poly = null;
            if (_olly == player) _olly = null;
        }

        public static void Register(PolyController poly)
        {
            if (poly == null) return;
            _poly = poly;
            if (!_players.Contains(poly)) _players.Add(poly);
        }

        public static void Unregister(PolyController poly)
        {
            if (_poly == poly) _poly = null;
            _players.Remove(poly);
        }

        public static void Register(OllyController olly)
        {
            if (olly == null) return;
            _olly = olly;
            if (!_players.Contains(olly)) _players.Add(olly);
        }

        public static void Unregister(OllyController olly)
        {
            if (_olly == olly) _olly = null;
            _players.Remove(olly);
        }

        public static void Register(OllyTelekinesis tk)
        {
            if (tk != null) _telekinesis = tk;
        }

        public static void Unregister(OllyTelekinesis tk)
        {
            if (_telekinesis == tk) _telekinesis = null;
        }

        public static void Register(TutorialNpc npc) => AddUnique(_tutorialNpcs, npc);
        public static void Unregister(TutorialNpc npc) => _tutorialNpcs.Remove(npc);

        public static void Register(BridgeSocket s) => AddUnique(_bridgeSockets, s);
        public static void Unregister(BridgeSocket s) => _bridgeSockets.Remove(s);

        public static void Register(RampSocket s) => AddUnique(_rampSockets, s);
        public static void Unregister(RampSocket s) => _rampSockets.Remove(s);

        public static void Register(CatapultBucketSocket s) => AddUnique(_catapultSockets, s);
        public static void Unregister(CatapultBucketSocket s) => _catapultSockets.Remove(s);

        public static void Register(FarmPlotSocketManager s) => AddUnique(_farmPlots, s);
        public static void Unregister(FarmPlotSocketManager s) => _farmPlots.Remove(s);

        public static void Register(HouseSocket s) => AddUnique(_houseSockets, s);
        public static void Unregister(HouseSocket s) => _houseSockets.Remove(s);

        public static void Register(HouseSocketManager m) => AddUnique(_houseManagers, m);
        public static void Unregister(HouseSocketManager m) => _houseManagers.Remove(m);

        public static void Register(UfoFloorSocket s) => AddUnique(_ufoSockets, s);
        public static void Unregister(UfoFloorSocket s) => _ufoSockets.Remove(s);

        public static PolyController GetPoly()
        {
            if (_poly != null) return _poly;

            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i] is PolyController p && p != null)
                {
                    _poly = p;
                    return _poly;
                }
            }

            if (!Application.isPlaying)
            {
                return Object.FindAnyObjectByType<PolyController>();
            }

            if (_players.Count == 0)
            {
                _poly = Object.FindAnyObjectByType<PolyController>();
                if (_poly != null) Register(_poly);
            }
            return _poly;
        }

        public static OllyController GetOlly()
        {
            if (_olly != null) return _olly;

            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i] is OllyController o && o != null)
                {
                    _olly = o;
                    return _olly;
                }
            }

            if (!Application.isPlaying)
            {
                return Object.FindAnyObjectByType<OllyController>();
            }

            if (OllyController.Instance != null)
            {
                _olly = OllyController.Instance;
                return _olly;
            }

            if (_players.Count == 0)
            {
                _olly = Object.FindAnyObjectByType<OllyController>();
                if (_olly != null) Register(_olly);
            }
            return _olly;
        }

        public static OllyTelekinesis GetTelekinesis()
        {
            if (_telekinesis != null) return _telekinesis;

            if (!Application.isPlaying)
            {
                return Object.FindAnyObjectByType<OllyTelekinesis>();
            }

            if (OllyTelekinesis.Instance != null)
            {
                _telekinesis = OllyTelekinesis.Instance;
                return _telekinesis;
            }

            var olly = GetOlly();
            if (olly != null && olly.TelekinesisModule != null)
            {
                _telekinesis = olly.TelekinesisModule;
                return _telekinesis;
            }

            _telekinesis = Object.FindAnyObjectByType<OllyTelekinesis>();
            return _telekinesis;
        }

        public static IReadOnlyList<BasePlayerController> GetPlayers() => GetListOrEditFallback(_players, _editFallbackPlayers);
        public static IReadOnlyList<TutorialNpc> GetTutorialNpcs() => GetListOrEditFallback(_tutorialNpcs, _editFallbackNpcs);
        public static IReadOnlyList<BridgeSocket> GetBridgeSockets() => GetListOrEditFallback(_bridgeSockets, _editFallbackBridgeSockets);
        public static IReadOnlyList<RampSocket> GetRampSockets() => GetListOrEditFallback(_rampSockets, _editFallbackRampSockets);
        public static IReadOnlyList<CatapultBucketSocket> GetCatapultSockets() => GetListOrEditFallback(_catapultSockets, _editFallbackCatapultSockets);
        public static IReadOnlyList<FarmPlotSocketManager> GetFarmPlots() => GetListOrEditFallback(_farmPlots, _editFallbackFarmPlots);
        public static IReadOnlyList<HouseSocket> GetHouseSockets() => GetListOrEditFallback(_houseSockets, _editFallbackHouseSockets);
        public static IReadOnlyList<HouseSocketManager> GetHouseManagers() => GetListOrEditFallback(_houseManagers, _editFallbackHouseManagers);
        public static IReadOnlyList<UfoFloorSocket> GetUfoSockets() => GetListOrEditFallback(_ufoSockets, _editFallbackUfoSockets);

        /// <summary>
        /// Populates a caller-owned Camera[] buffer with all active rendering cameras without per-frame array allocation.
        /// </summary>
        public static int GetActiveCameras(ref Camera[] buffer)
        {
            int count = Camera.allCamerasCount;
            if (count <= 0) return 0;

            if (buffer == null || buffer.Length < count)
            {
                buffer = new Camera[Mathf.NextPowerOfTwo(count)];
            }

            return Camera.GetAllCameras(buffer);
        }

        public static Camera GetPlayerCamera(bool isOlly)
        {
            if (isOlly)
            {
                var olly = GetOlly();
                if (olly != null && olly.CurrentActiveCamera != null && olly.CurrentActiveCamera.isActiveAndEnabled)
                {
                    return olly.CurrentActiveCamera;
                }
                if (_cachedOllyCam == null)
                {
                    var obj = GameObject.Find("Olly Camera");
                    if (obj != null) _cachedOllyCam = obj.GetComponent<Camera>();
                }
                if (_cachedOllyCam != null && _cachedOllyCam.isActiveAndEnabled) return _cachedOllyCam;
            }
            else
            {
                var poly = GetPoly();
                if (poly != null && poly.CurrentActiveCamera != null && poly.CurrentActiveCamera.isActiveAndEnabled)
                {
                    return poly.CurrentActiveCamera;
                }
                if (_cachedPolyCam == null)
                {
                    var obj = GameObject.Find("Poly Camera");
                    if (obj != null) _cachedPolyCam = obj.GetComponent<Camera>();
                }
                if (_cachedPolyCam != null && _cachedPolyCam.isActiveAndEnabled) return _cachedPolyCam;
            }

            return Camera.main;
        }

        private static void AddUnique<T>(List<T> list, T item) where T : Object
        {
            if (item == null) return;
            if (!list.Contains(item)) list.Add(item);
        }

        private static IReadOnlyList<T> GetListOrEditFallback<T>(List<T> runtimeList, List<T> editFallback) where T : Object
        {
            if (Application.isPlaying)
            {
                PruneNulls(runtimeList);
                return runtimeList;
            }

            editFallback.Clear();
#if UNITY_6000_0_OR_NEWER
            T[] found = Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
#else
            T[] found = Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null) editFallback.Add(found[i]);
            }
            return editFallback;
        }

        private static void PruneNulls<T>(List<T> list) where T : Object
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null) list.RemoveAt(i);
            }
        }
    }
}
