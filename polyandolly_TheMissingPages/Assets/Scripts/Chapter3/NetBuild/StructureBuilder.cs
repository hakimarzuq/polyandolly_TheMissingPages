using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.NetBuild
{
    [Serializable]
    public class StructureSlot
    {
        public int slotIndex;
        public string slotName;
        public NetBuildShape requiredShape;
        public Transform targetTransform;
        public Vector3 localPosition;
        public Vector3 localEulerAngles;
        public Vector3 targetScale = Vector3.one;
        public int[] prerequisiteSlotIndices;

        [NonSerialized] public bool isFilled = false;
        [NonSerialized] public bool isReserved = false;
        [NonSerialized] public GameObject placedObject = null;
        [NonSerialized] public GameObject ghostHologram = null;

        public Vector3 WorldPosition => targetTransform != null ? targetTransform.position : localPosition;
        public Quaternion WorldRotation => targetTransform != null ? targetTransform.rotation : Quaternion.Euler(localEulerAngles);
        public Vector3 WorldScale =>
            (targetScale.sqrMagnitude > 0.0001f && (targetScale - Vector3.one).sqrMagnitude > 0.0001f)
                ? targetScale
                : (targetTransform != null ? targetTransform.lossyScale : targetScale);
    }

    /// <summary>
    /// Pengendali perakitan struktur bangunan (Tangga, Jembatan, atau Istana).
    /// Mengelola slot-slot bangunan, verifikasi dependensi/prasyarat perakitan,
    /// dan mengaktifkan collider fisik ketika blok telah terpasang.
    /// </summary>
    [DisallowMultipleComponent]
    public class StructureBuilder : MonoBehaviour
    {
        [Header("Structure Definition")]
        [SerializeField] private string structureName = "Struktur";
        [SerializeField] private List<StructureSlot> slots = new List<StructureSlot>();

        [Header("Audio & FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slotPlacedSound;
        [SerializeField] private AudioClip structureCompletedSound;
        [SerializeField] private ParticleSystem completeFX;

        [Header("Ghost Hologram Material")]
        [SerializeField] private Material ghostMaterial;

        [Header("Magic Monument Transform")]
        [SerializeField] private NetBuildMagicTransform magicTransform;

        public string StructureName => structureName;
        public List<StructureSlot> Slots => slots;
        public NetBuildMagicTransform MagicTransform => magicTransform;
        public int TotalSlots => slots.Count;
        public int FilledCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Count; i++) if (slots[i].isFilled) count++;
                return count;
            }
        }
        public bool IsCompleted => FilledCount >= TotalSlots && TotalSlots > 0;

        public event Action<StructureSlot, GameObject> OnSlotFilled;
        public event Action OnStructureCompleted;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public void InitializeSlots(List<StructureSlot> newSlots)
        {
            slots = newSlots ?? new List<StructureSlot>();
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].slotIndex = i;
                slots[i].isFilled = false;
                slots[i].isReserved = false;
                slots[i].placedObject = null;
            }
        }

        public bool TryAssignSolid(NetBuildShape shape, out StructureSlot assignedSlot)
        {
            assignedSlot = null;

            // Cari slot yang cocok dengan bentuk dan belum terisi/ter-reserve
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.requiredShape != shape) continue;
                if (s.isFilled || s.isReserved) continue;

                // Periksa dependensi prasyarat (misal pilar harus ada sebelum alas jembatan)
                if (!ArePrerequisitesMet(s)) continue;

                s.isReserved = true;
                assignedSlot = s;
                return true;
            }

            // Jika ada slot yang cocok tetapi prasyarat belum lengkap, coba cari slot yang belum lengkap dependensinya
            // untuk di-antrikan (atau tunggu pilar selesai)
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.requiredShape != shape) continue;
                if (s.isFilled || s.isReserved) continue;

                s.isReserved = true;
                assignedSlot = s;
                return true;
            }

            return false;
        }

        private bool ArePrerequisitesMet(StructureSlot slot)
        {
            if (slot.prerequisiteSlotIndices == null || slot.prerequisiteSlotIndices.Length == 0) return true;

            for (int i = 0; i < slot.prerequisiteSlotIndices.Length; i++)
            {
                int prereqIdx = slot.prerequisiteSlotIndices[i];
                if (prereqIdx >= 0 && prereqIdx < slots.Count)
                {
                    if (!slots[prereqIdx].isFilled) return false;
                }
            }

            return true;
        }

        public void PlaceSolidInSlot(StructureSlot slot, GameObject solid)
        {
            if (slot == null || solid == null) return;

            slot.isFilled = true;
            slot.isReserved = false;
            slot.placedObject = solid;

            // Pasang ke builder (skala 1,1,1) lalu atur posisi/rotasi/skala slot agar tidak double-scale oleh parent targetTransform
            solid.transform.SetParent(transform, true);
            solid.transform.position = slot.WorldPosition;
            solid.transform.rotation = slot.WorldRotation;
            solid.transform.localScale = slot.WorldScale;

            // Pastikan solid memiliki collider fisik yang aktif agar bisa dinaiki player
            EnsureSolidCollider(solid, slot.requiredShape);

            // Sembunyikan ghost hologram jika ada
            if (slot.ghostHologram != null)
            {
                slot.ghostHologram.SetActive(false);
            }

            if (audioSource != null && slotPlacedSound != null)
            {
                audioSource.PlayOneShot(slotPlacedSound);
            }

            Debug.Log($"<color=green>[StructureBuilder]</color> Slot '{slot.slotName}' ({slot.requiredShape}) TERISI! Progres: {FilledCount}/{TotalSlots}");

            OnSlotFilled?.Invoke(slot, solid);

            if (IsCompleted)
            {
                HandleStructureCompleted();
            }
        }

        private void EnsureSolidCollider(GameObject solid, NetBuildShape shape)
        {
            Collider col = solid.GetComponent<Collider>();
            if (col == null)
            {
                switch (shape)
                {
                    case NetBuildShape.Balok:
                        BoxCollider bc = solid.AddComponent<BoxCollider>();
                        bc.isTrigger = false;
                        break;
                    case NetBuildShape.Tabung:
                    case NetBuildShape.Kerucut:
                    case NetBuildShape.Prisma:
                        MeshCollider mc = solid.AddComponent<MeshCollider>();
                        mc.convex = true;
                        mc.isTrigger = false;
                        break;
                }
            }
            else
            {
                col.isTrigger = false;
                col.enabled = true;
            }
        }

        private void HandleStructureCompleted()
        {
            Debug.Log($"<color=green>[StructureBuilder]</color> STRUKTUR '{structureName}' SELESAI 100%!");

            if (completeFX != null)
            {
                completeFX.Play();
            }

            if (audioSource != null && structureCompletedSound != null)
            {
                audioSource.PlayOneShot(structureCompletedSound);
            }

            OnStructureCompleted?.Invoke();
        }

        public void GetProgress(NetBuildShape shape, out int current, out int total)
        {
            current = 0;
            total = 0;

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].requiredShape == shape)
                {
                    total++;
                    if (slots[i].isFilled) current++;
                }
            }
        }
    }
}
