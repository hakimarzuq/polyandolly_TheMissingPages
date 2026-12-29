using System;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Core;

namespace Chapter1.StudyMonument
{
    /// <summary>
    /// Konfigurasi data halaman materi pembelajaran bergambar yang dapat diatur langsung di Unity Inspector.
    /// Pengguna cukup mengisi Jumlah Halaman, memasukkan Gambar Halaman (Sprite),
    /// mengatur Tombol Geser Kiri/Kanan (On/Off), dan menentukan apakah materi masuk ke dalam Jurnal (Ya/Tidak).
    /// </summary>
    [Serializable]
    public class StudyMaterialConfig
    {
        [Tooltip("ID unik materi untuk penyimpanan Jurnal (contoh: Materi_Fase1, Materi_Fase2)")]
        public string idMateri = "Materi_Fase1";

        [Tooltip("Judul materi yang tampil di atas layar dan di menu Jurnal")]
        public string judulMateri = "MATERI GEOMETRI";

        [Tooltip("Jumlah halaman materi. Boleh 0 jika tidak ada materi (gerbang langsung terbuka saat kedua pemain berdiri di lingkaran).")]
        [Min(0)]
        public int jumlahHalaman = 1;

        [Tooltip("Daftar gambar (Sprite) untuk setiap halaman. Masukkan gambar ke slot-slot ini.")]
        public List<Sprite> gambarHalaman = new List<Sprite>();

        [Tooltip("ON/OFF Tombol Geser Kiri/Kanan (< > pada layar, Keyboard A/D & Panah, serta Gamepad D-Pad Kiri/Kanan).")]
        public bool tombolGeserKiriKanan = true;

        [Tooltip("Ya/Tidak: Apakah materi ini otomatis tersimpan ke dalam Jurnal setelah dipelajari oleh pemain?")]
        public bool masukKeJurnal = true;

        /// <summary>
        /// Mengecek apakah konfigurasi materi ini memiliki konten (halaman > 0).
        /// Jika false (jumlahHalaman == 0), gerbang langsung terbuka tanpa membuka UI materi.
        /// </summary>
        public bool HasMaterial => jumlahHalaman > 0;

        /// <summary>
        /// Menyelaraskan kapasitas list gambarHalaman dengan jumlahHalaman yang diketik di Inspector.
        /// Dipanggil secara otomatis di OnValidate().
        /// </summary>
        public void SyncPageCount()
        {
            if (jumlahHalaman < 0) jumlahHalaman = 0;
            if (gambarHalaman == null) gambarHalaman = new List<Sprite>();

            while (gambarHalaman.Count < jumlahHalaman)
            {
                gambarHalaman.Add(null);
            }
            while (gambarHalaman.Count > jumlahHalaman)
            {
                gambarHalaman.RemoveAt(gambarHalaman.Count - 1);
            }
        }
    }

    /// <summary>
    /// Pengelola runtime dan penyimpanan Jurnal Pembelajaran.
    /// Menyimpan materi-materi yang telah dibuka oleh pemain.
    /// Ketika pemain memilih New Game, materi di jurnal otomatis terhapus / reset.
    /// </summary>
    public static class StudyJournalManager
    {
        private static readonly Dictionary<string, StudyMaterialConfig> _registeredConfigs = new Dictionary<string, StudyMaterialConfig>();
        private static readonly HashSet<string> _unlockedIds = new HashSet<string>();
        private static bool _initialized = false;

        public static event Action OnJournalUpdated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticState()
        {
            _registeredConfigs.Clear();
            _unlockedIds.Clear();
            _initialized = false;
            OnJournalUpdated = null;
        }

        public static void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            SaveService.OnSaveUpdated += HandleSaveUpdated;
            LoadFromSave();
        }

        private static void HandleSaveUpdated()
        {
            LoadFromSave();
        }

        public static void RegisterMaterial(StudyMaterialConfig config)
        {
            if (config == null || string.IsNullOrEmpty(config.idMateri)) return;
            if (!config.HasMaterial)
            {
                _registeredConfigs.Remove(config.idMateri);
                return;
            }
            _registeredConfigs[config.idMateri] = config;
            InitializeIfNeeded();
        }

        public static void UnlockMaterial(string idMateri)
        {
            InitializeIfNeeded();
            if (string.IsNullOrEmpty(idMateri)) return;
            if (_registeredConfigs.TryGetValue(idMateri, out var cfg) && !cfg.HasMaterial) return;

            if (!_unlockedIds.Contains(idMateri))
            {
                _unlockedIds.Add(idMateri);
                Debug.Log($"<color=cyan>[StudyJournalManager]</color> Materi '{idMateri}' berhasil dimasukkan ke dalam Jurnal!");
                SaveToSave();
                OnJournalUpdated?.Invoke();
            }
        }

        public static bool IsMaterialUnlocked(string idMateri)
        {
            InitializeIfNeeded();
            return !string.IsNullOrEmpty(idMateri) && _unlockedIds.Contains(idMateri);
        }

        public static List<StudyMaterialConfig> GetUnlockedMaterials()
        {
            InitializeIfNeeded();
            var list = new List<StudyMaterialConfig>();
            foreach (var kvp in _registeredConfigs)
            {
                if (_unlockedIds.Contains(kvp.Key))
                {
                    list.Add(kvp.Value);
                }
            }
            return list;
        }

        /// <summary>
        /// Menghapus seluruh materi jurnal (dipanggil saat New Game).
        /// </summary>
        public static void ClearJournal()
        {
            _unlockedIds.Clear();
            if (SaveService.HasSave())
            {
                var save = SaveService.Load();
                if (save != null)
                {
                    save.unlockedJournalIds = new List<string>();
                    SaveService.SaveCurrentSaveData(save);
                }
            }
            Debug.Log("<color=yellow>[StudyJournalManager]</color> Seluruh materi jurnal telah di-reset (New Game).");
            OnJournalUpdated?.Invoke();
        }

        private static void LoadFromSave()
        {
            _unlockedIds.Clear();
            if (SaveService.HasSave())
            {
                var save = SaveService.Load();
                if (save != null && save.unlockedJournalIds != null)
                {
                    for (int i = 0; i < save.unlockedJournalIds.Count; i++)
                    {
                        _unlockedIds.Add(save.unlockedJournalIds[i]);
                    }
                }
            }
            OnJournalUpdated?.Invoke();
        }

        private static void SaveToSave()
        {
            var save = SaveService.Load() ?? new SaveData();
            save.unlockedJournalIds = new List<string>(_unlockedIds);
            SaveService.SaveCurrentSaveData(save);
        }
    }
}
