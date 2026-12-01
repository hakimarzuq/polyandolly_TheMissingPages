using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Menggerakkan susunan pita 4-bone di sekeliling kipas DualSlamWindGenerator:
    /// - WindStrength = 0.0 (mati): pita melengkung turun / tidur melewati bibir kipas.
    /// - WindStrength ~ 0.34 (1 tombol): pita mulai terangkat & bergetar.
    /// - WindStrength = 1.0 (nyala): pita berdiri tegak & melambai S-curve bergelombang.
    /// </summary>
    public class WindFanRibbonVisual : MonoBehaviour
    {
        [Serializable]
        public class RibbonSlot
        {
            public Transform root;
            public Transform bone01;
            public Transform bone02;
            public Transform bone03;
            public Transform bone04;
            public Quaternion restRot01 = Quaternion.identity;
            public Quaternion restRot02 = Quaternion.identity;
            public Quaternion restRot03 = Quaternion.identity;
            public Quaternion restRot04 = Quaternion.identity;
            public float phaseOffset;
            public float speedMultiplier = 1f;
        }

        [Header("Wind Animation Settings")]
        [SerializeField] private float blendSpeed = 2.2f;
        [SerializeField] private float waveFrequency = 5.4f;
        [SerializeField] private List<RibbonSlot> ribbons = new List<RibbonSlot>();

        private float _currentStrength = 0f;
        private float _targetStrength = 0f;
        private bool _initialized = false;

        public int RibbonCount => ribbons != null ? ribbons.Count : 0;
        public float CurrentStrength => _currentStrength;

        private void Awake()
        {
            EnsureInitialized();
            ApplyPose(_currentStrength, 0f);
        }

        public void EnsureInitialized()
        {
            if (_initialized && ribbons != null && ribbons.Count > 0) return;

            if (ribbons == null || ribbons.Count == 0)
            {
                CollectSlotsFromChildren();
            }
            else
            {
                for (int i = 0; i < ribbons.Count; i++)
                {
                    CacheRestRotations(ribbons[i], i);
                }
            }
            _initialized = true;
        }

        public void CollectSlotsFromChildren()
        {
            ribbons = new List<RibbonSlot>();
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                Transform b1 = FindBoneRecursive(child, "Ribbon_Bone_01");
                Transform b2 = FindBoneRecursive(child, "Ribbon_Bone_02");
                Transform b3 = FindBoneRecursive(child, "Ribbon_Bone_03");
                Transform b4 = FindBoneRecursive(child, "Ribbon_Bone_04");
                if (b1 == null || b2 == null || b3 == null || b4 == null) continue;

                var slot = new RibbonSlot
                {
                    root = child,
                    bone01 = b1,
                    bone02 = b2,
                    bone03 = b3,
                    bone04 = b4,
                };
                CacheRestRotations(slot, ribbons.Count);
                ribbons.Add(slot);
            }
        }

        private static void CacheRestRotations(RibbonSlot slot, int index)
        {
            if (slot == null) return;
            if (slot.bone01 != null) slot.restRot01 = slot.bone01.localRotation;
            if (slot.bone02 != null) slot.restRot02 = slot.bone02.localRotation;
            if (slot.bone03 != null) slot.restRot03 = slot.bone03.localRotation;
            if (slot.bone04 != null) slot.restRot04 = slot.bone04.localRotation;
            slot.phaseOffset = index * 0.87f;
            slot.speedMultiplier = 0.88f + (index % 4) * 0.085f;
        }

        private static Transform FindBoneRecursive(Transform parent, string boneName)
        {
            if (parent == null) return null;
            if (parent.name == boneName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindBoneRecursive(parent.GetChild(i), boneName);
                if (found != null) return found;
            }
            return null;
        }

        public void SetTargetWindStrength(float strength)
        {
            _targetStrength = Mathf.Clamp01(strength);
        }

        public void ApplyImmediatePose(float strength)
        {
            EnsureInitialized();
            _targetStrength = Mathf.Clamp01(strength);
            _currentStrength = _targetStrength;
            ApplyPose(_currentStrength, Application.isPlaying ? Time.time : 0f);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();

            float rate = (_targetStrength > _currentStrength) ? blendSpeed * 1.35f : blendSpeed * 0.85f;
            _currentStrength = Mathf.MoveTowards(_currentStrength, _targetStrength, rate * Time.deltaTime);
            ApplyPose(_currentStrength, Time.time);
        }

        private void ApplyPose(float strength, float timeSec)
        {
            if (ribbons == null) return;

            for (int i = 0; i < ribbons.Count; i++)
            {
                var s = ribbons[i];
                if (s == null || s.bone01 == null || s.bone02 == null || s.bone03 == null || s.bone04 == null) continue;

                float t = timeSec * waveFrequency * s.speedMultiplier + s.phaseOffset;

                // Sleep pose: rebahan melengkung ke bawah di atas kipas (+X rotation bends outward & down)
                float sleepRx1 = 72f + Mathf.Sin(t * 0.25f) * 1.2f;
                float sleepRx2 = 34f + Mathf.Sin(t * 0.25f - 0.5f) * 1.4f;
                float sleepRx3 = 28f + Mathf.Sin(t * 0.25f - 1.0f) * 1.5f;
                float sleepRx4 = 20f + Mathf.Sin(t * 0.25f - 1.5f) * 1.6f;

                // Active upright pose: standing up into updraft + traveling S-wave across all 4 bones
                float flutterAmp = Mathf.Lerp(0.15f, 1.0f, strength);
                float waveRx1 = (-4f + 9f * Mathf.Sin(t)) * flutterAmp;
                float waveRx2 = (2f + 16f * Mathf.Sin(t - 1.1f)) * flutterAmp;
                float waveRx3 = (-2f + 24f * Mathf.Sin(t - 2.2f)) * flutterAmp;
                float waveRx4 = (0f + 30f * Mathf.Sin(t - 3.3f)) * flutterAmp;

                float waveRy1 = 4f * Mathf.Sin(t * 1.3f) * strength;
                float waveRy2 = 7f * Mathf.Sin(t * 1.3f - 0.8f) * strength;
                float waveRy3 = 10f * Mathf.Sin(t * 1.3f - 1.6f) * strength;
                float waveRy4 = 12f * Mathf.Sin(t * 1.3f - 2.4f) * strength;

                float waveRz1 = 5f * Mathf.Cos(t * 0.9f) * strength;
                float waveRz2 = 8f * Mathf.Cos(t * 0.9f - 0.8f) * strength;
                float waveRz3 = 12f * Mathf.Cos(t * 0.9f - 1.6f) * strength;
                float waveRz4 = 16f * Mathf.Cos(t * 0.9f - 2.4f) * strength;

                float lift = Mathf.SmoothStep(0f, 1f, strength);
                s.bone01.localRotation = s.restRot01 * Quaternion.Euler(Mathf.Lerp(sleepRx1, waveRx1, lift), waveRy1, waveRz1);
                s.bone02.localRotation = s.restRot02 * Quaternion.Euler(Mathf.Lerp(sleepRx2, waveRx2, lift), waveRy2, waveRz2);
                s.bone03.localRotation = s.restRot03 * Quaternion.Euler(Mathf.Lerp(sleepRx3, waveRx3, lift), waveRy3, waveRz3);
                s.bone04.localRotation = s.restRot04 * Quaternion.Euler(Mathf.Lerp(sleepRx4, waveRx4, lift), waveRy4, waveRz4);
            }
        }
    }
}
