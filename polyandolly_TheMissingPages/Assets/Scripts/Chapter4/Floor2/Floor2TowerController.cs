using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Puzzle;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Menara poros Floor 2, versi koreksi Freddie:
    /// Sebenarnya ada 16 balok, tapi di awal di-lock 2-2, jadi terlihat 8 unit.
    /// Unit genap putar kanan, unit ganjil putar kiri (selang-seling, bukan searah).
    /// KOREKSI Freddie 19:25: porosnya adalah Tower_Poros_Column. Setelah tombol cincin di-smash,
    /// LOKASI balok TETAP di poros (x0, z0, y numpuk 0.5-15.5, tidak pindah ke radius 9),
    /// hanya ROTASI transform-nya yang berubah membentuk tangga: step 0 di 22.5 derajat, step berikutnya
    /// 45, 67.5, dst (tiap 360/16 = 22.5 derajat, total 22.5-360 derajat, satu putaran penuh).
    /// Setelah di-smash, tangga TIDAK lagi berputar
    /// (statis, pivotSpeedStaircase = 0). Balok tetap child dari towerPivot (skala 1, posisi 0),
    /// yang lokasinya sama dengan Tower_Poros_Column, supaya skala balok tidak ikut terdistorsi
    /// oleh skala kolom (4, 8.8, 4).
    ///
    /// Ditambahkan Platform Carriage: Pemain (Poly / Olly) yang berdiri di atas balok menara yang berputar
    /// otomatis terbawa secara mulus mengikuti rotasi melingkar di sekeliling poros tengah tanpa slip,
    /// dan kecepatan tangensial diteruskan ke BasePlayerController sehingga pemain tidak melawan/mengerem
    /// saat idle serta dapat bergerak bebas relatif terhadap balok.
    /// </summary>
    public class Floor2TowerController : MonoBehaviour
    {
        [Header("Unit Menara (8 unit, masing-masing 2 balok lock)")]
        public Transform[] towerUnits;
        public float[] unitSpeeds = new float[] { 30f, -30f, 30f, -30f, 30f, -30f, 30f, -30f };
        [Header("16 Balok (TowerStepBlock_0..15)")]
        public Transform[] towerBlocks;
        [Header("Poros Tangga")]
        public Transform towerPivot;
        public float pivotSpeedStaircase = 20f;
        [Header("Tombol di Cincin")]
        public SlamButton ringButton;
        private bool _transformed = false;
        public bool IsTransformed => _transformed;

        // Rider tracking per tower unit
        private readonly List<HashSet<Rigidbody>> _unitRiders = new List<HashSet<Rigidbody>>();
        private readonly List<Rigidbody> _testRiders = new List<Rigidbody>();
        private readonly Collider[] _overlapBuffer = new Collider[16];

        private void Awake()
        {
            EnsureUnitRiderCollections();
        }

        private void EnsureUnitRiderCollections()
        {
            int count = (towerUnits != null && towerUnits.Length > 0) ? towerUnits.Length : 8;
            while (_unitRiders.Count < count)
            {
                _unitRiders.Add(new HashSet<Rigidbody>());
            }
        }

        private void FixedUpdate()
        {
            if (_transformed) return;
            StepSimulation(Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (_transformed) return;
            if (ringButton != null && ringButton.IsPressed)
            {
                TransformToStaircase();
            }
        }

        /// <summary>
        /// Menjalankan satu langkah simulasi fisika: memutar unit dan membawa pemain yang berdiri di atas balok.
        /// Dapat dipanggil langsung dalam pengujian unit test (EditMode).
        /// </summary>
        public void StepSimulation(float dt)
        {
            if (_transformed || dt <= 0f) return;
            EnsureUnitRiderCollections();

            Vector3 pivotCenter = (towerPivot != null) ? towerPivot.position : (transform != null ? transform.position : Vector3.zero);

            for (int i = 0; i < towerUnits.Length; i++)
            {
                if (towerUnits[i] == null) continue;
                float speed = (unitSpeeds != null && i < unitSpeeds.Length) ? unitSpeeds[i] : 30f;
                float deltaAngle = speed * dt;

                var riders = _unitRiders[i];
                riders.Clear();

                // 1. Deteksi proaktif pemain di atas balok milik unit ini
                if (towerBlocks != null)
                {
                    for (int b = 0; b < towerBlocks.Length; b++)
                    {
                        var block = towerBlocks[b];
                        if (block == null) continue;
                        if (!block.IsChildOf(towerUnits[i]) && (b / 2 != i)) continue;

                        Vector3 boxCenter = block.position + Vector3.up * (block.lossyScale.y * 0.5f + 0.35f);
                        Vector3 boxHalf = new Vector3(block.lossyScale.x * 0.48f, 0.4f, block.lossyScale.z * 0.48f);
                        int hitCount = Physics.OverlapBoxNonAlloc(boxCenter, boxHalf, _overlapBuffer, block.rotation);
                        for (int h = 0; h < hitCount; h++)
                        {
                            var hit = _overlapBuffer[h];
                            if (hit == null) continue;
                            if (IsPlayer(hit.gameObject))
                            {
                                var rb = hit.attachedRigidbody;
                                if (rb != null) riders.Add(rb);
                            }
                        }
                    }
                }

                // Masukkan rider dari injeksi test jika ada
                for (int t = 0; t < _testRiders.Count; t++)
                {
                    if (_testRiders[t] != null) riders.Add(_testRiders[t]);
                }

                // 2. Terapkan perpindahan tangensial melingkar ke setiap rider
                Quaternion rot = Quaternion.Euler(0f, deltaAngle, 0f);
                foreach (var rider in riders)
                {
                    if (rider == null) continue;
                    Vector3 P = rider.transform.position;
                    Vector3 center = new Vector3(pivotCenter.x, P.y, pivotCenter.z);
                    Vector3 offset = P - center;
                    Vector3 newPos = center + (rot * offset);
                    Vector3 deltaPos = newPos - P;

                    if (deltaPos.sqrMagnitude > 0f)
                    {
                        rider.transform.position += deltaPos;
                        rider.position += deltaPos;
                    }

                    // Terapkan rotasi yaw pemain seirama dengan putaran menara
                    rider.transform.rotation = rot * rider.transform.rotation;
                    rider.rotation = rot * rider.rotation;

                    // Kirim kecepatan platform ke BasePlayerController
                    var bpc = rider.GetComponent<BasePlayerController>();
                    if (bpc != null && dt > 0.0001f)
                    {
                        bpc.SetActivePlatformVelocity(deltaPos / dt);
                    }
                }

                // 3. Putar unit menara di ruang dunia
                towerUnits[i].Rotate(0f, deltaAngle, 0f, Space.World);
            }
        }

        private bool IsPlayer(GameObject go)
        {
            if (go == null) return false;
            if (go.CompareTag("Player")) return true;
            if (go.GetComponent<BasePlayerController>() != null) return true;
            string n = go.name.ToLower();
            return n.Contains("poly") || n.Contains("olly");
        }

        public void AddRiderDirectForTesting(Rigidbody rider)
        {
            if (rider != null && !_testRiders.Contains(rider))
            {
                _testRiders.Add(rider);
            }
        }

        public void ClearTestRiders()
        {
            _testRiders.Clear();
        }

        public void TransformToStaircase()
        {
            if (_transformed) return;
            _transformed = true;
            for (int i = 0; i < towerBlocks.Length; i++)
            {
                var b = towerBlocks[i]; if (b == null) continue;
                float stepAngle = 360f / 16f; // 22.5 derajat per step, sampai 360 derajat
                float stepDeg = (i + 1) * stepAngle;
                // Lokasi TETAP di poros: x0, z0, y numpuk dari bawah, tidak pindah ke radius 9.
                Vector3 stairPos = new Vector3(0f, 0.5f + i * 1f, 0f);
                if (towerPivot != null) b.SetParent(towerPivot, true);
                b.position = stairPos;
                // Hanya rotasi yang berubah, membentuk tangga.
                b.eulerAngles = new Vector3(0f, stepDeg, 0f);
            }
            foreach (var u in towerUnits) if (u != null) u.gameObject.SetActive(false);
            Debug.Log("[Floor2Tower] Lock lepas! " + towerBlocks.Length + " balok jadi tangga melingkar. Olly sekarang bisa naik.");
        }
    }
}
