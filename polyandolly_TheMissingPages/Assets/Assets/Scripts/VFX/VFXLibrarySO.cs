using System;
using System.Collections.Generic;
using UnityEngine;

namespace PolyAndOlly.VFX
{
    public enum VFXId
    {
        FootstepCardboard = 0,
        FootstepGrass = 1,
        FootstepWood = 2,
        FootstepStone = 3,
        FootstepMetal = 4,
        FootstepWater = 5,
        SkidPuff = 6,
        JumpPuff = 7,
        DoubleJumpRing = 8,
        LandSoft = 9,
        LandHeavy = 10,
        SlamHangFlash = 11,
        SlamDescentTrail = 12,
        SlamImpact = 13,
        SizeGrow = 14,
        SizeShrink = 15,
        TkGrab = 16,
        TkRelease = 17,
        TkHoldOrbit = 18,
        TkTargetRing = 19,
        CoinCollect = 20,
        OrigamiShatter = 21,
        BouncyLaunch = 22,
        BouncySuperLaunch = 23,
        ButtonPressWave = 24,
        SocketSnap = 25,
        CheckpointConfetti = 26,
        WaterSplash = 27,
        GlassShatter = 28,
        BossExplosion = 29,
        VictoryFireworks = 30
    }

    public enum FeelTier
    {
        Small,
        Medium,
        Large
    }

    [Serializable]
    public struct VFXEntry
    {
        public VFXId id;
        public GameObject prefab;
    }

    /// <summary>
    /// Centralized catalog of all papercraft particle prefabs, stylized materials, and 3D debris meshes
    /// loaded automatically from Resources/VFX/VFXLibrary.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "VFXLibrary", menuName = "Poly & Olly/VFX/VFX Library")]
    public class VFXLibrarySO : ScriptableObject
    {
        [Header("Particle Prefab Catalog")]
        public List<VFXEntry> entries = new List<VFXEntry>();

        [Header("Shared VFX Materials & Blender 3D Debris Meshes")]
        public Material dropShadowMaterial;
        public Material telekinesisBeamMaterial;
        public Material paperDebrisMaterial;
        public Material windRibbonMaterial;
        public Material sparkleStarMaterial;
        public Mesh origamiTriangleMesh;
        public Mesh paperStripMesh;
        public Mesh crumpledPaperMesh;
        public Mesh sparkleStar4Mesh;

        private Dictionary<VFXId, GameObject> _lookup;

        private void OnEnable()
        {
            _lookup = null;
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<VFXId, GameObject>();
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].prefab != null)
                {
                    _lookup[entries[i].id] = entries[i].prefab;
                }
            }
        }

        public GameObject GetPrefab(VFXId id)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(id, out GameObject go) ? go : null;
        }

        public void SetEntry(VFXId id, GameObject prefab)
        {
            if (entries == null) entries = new List<VFXEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].id == id)
                {
                    entries[i] = new VFXEntry { id = id, prefab = prefab };
                    _lookup = null;
                    return;
                }
            }
            entries.Add(new VFXEntry { id = id, prefab = prefab });
            _lookup = null;
        }
    }
}
