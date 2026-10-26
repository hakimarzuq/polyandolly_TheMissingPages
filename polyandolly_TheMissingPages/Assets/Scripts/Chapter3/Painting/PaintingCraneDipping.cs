using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Chapter3.HouseAssembly;

namespace Chapter3.Painting
{
    /// <summary>
    /// Pengendali derek celup cat (Immersion Dipping Crane) dan derek pemindah ke truk (Truck Loading Crane).
    /// Menggunakan model industrial overhead gantry crane yang identik dengan Area 1 (Factory_Crane_Overhead):
    /// - Gantry bridge frame dengan girder merah ganda, portal leg, bogie wheelset, dan kabin operator.
    /// - Gantry bergerak sepanjang sumbu Z menyusuri rel dari ujung conveyor (Z = 134.5) hingga kolam cat (Z = 142.0).
    /// - Troli winch (Trolley_Carriage) bergerak horizontal di sumbu X sepanjang balok gantry menuju bak truk (X = -7.5).
    /// - Kepala spreader magnet (Crane_Spreader_Head & ToyStoryElectromagnet) bergerak naik/turun di sumbu Y via 4 kabel baja.
    /// 
    /// ALUR GAMEPLAY ELEGAN (Non-Otomatis, Menunggu Pemain):
    /// 1. Rumah tiba dari conveyor lurus dan BERHENTI RAPI di bibir ujung conveyor (Z = 134.5).
    /// 2. Derek dan kolam cat TIDAK BERJALAN OTOMATIS! Kolam cat awalnya kosong.
    /// 3. Pemain berdua bekerja sama menyelesaikan Co-op Volume Slider puzzle (70 m³).
    /// 4. Slider terkunci -> Cairan cat mengisi kolam hingga penuh (OnPaintPoolFilled).
    /// 5. Ketika air/cat SUDAH TERISI dan RUMAH SUDAH DI CONVEYOR:
    ///    - Derek bergeser ke Z = 134.5 di atas ujung conveyor.
    ///    - Derek menurunkan spreader magnet dan mencengkeram rumah.
    ///    - Derek mengangkat rumah ke atas dan membawanya ke atas kolam cat (Z = 142.0).
    ///    - Derek MENYELUPKAN RUMAH KE DALAM KOLAM CAT PENUH (Nyellupin ke Kolam)!
    ///    - Efek cipratan kabyurr (Splash VFX + Audio) & warna material rumah berubah menjadi cat glossy!
    ///    - Derek mengangkat rumah dari kolam, menggeser troli ke samping (X = -7.5), dan menaruhnya di bak truk.
    ///    - Magnet lepas, derek kembali standby, dan Pintu Garasi Besi terbuka!
    /// </summary>
    public class PaintingCraneDipping : MonoBehaviour
    {
        [Header("Targets & Positions")]
        [SerializeField] private Transform houseTransform;
        [SerializeField] private Transform conveyorEndLipPosition;
        [SerializeField] private Transform insidePoolPosition;
        [SerializeField] private Transform truckCargoBedPosition;
        [SerializeField] private Transform truckTransform;

        [Header("Crane Mechanism")]
        [SerializeField] private Transform craneGantry;
        [SerializeField] private Transform craneTrolley;
        [SerializeField] private Transform craneSpreader;
        [SerializeField] private LineRenderer[] hoistCables;
        [SerializeField] private Transform[] cableTopAnchors;
        [SerializeField] private Transform[] cableBottomAnchors;
        [SerializeField] private ToyStoryElectromagnet electromagnet;

        [Header("Standby & Lift Heights")]
        [SerializeField] private float spreaderStandbyY = 7.5f;
        [SerializeField] private float liftClearanceY = 7.2f;

        [Header("Paint Colors")]
        [SerializeField] private Color paintedWallColor = new Color(0.2f, 0.55f, 0.85f); // Sky blue
        [SerializeField] private Color paintedRoofColor = new Color(0.95f, 0.65f, 0.15f); // Golden yellow
        [SerializeField] private Color paintedDoorColor = new Color(0.45f, 0.25f, 0.1f);  // Polished mahogany

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip craneMoveSound;
        [SerializeField] private AudioClip splashSound;
        [SerializeField] private AudioClip clawAttachSound;
        [SerializeField] private AudioClip completionChime;

        [Header("Events")]
        public UnityEvent OnPaintingCompleted;
        public UnityEvent OnHouseLoadedOnTruck;

        public bool IsHouseAtConveyorLip => _isHouseAtConveyorLip;
        public bool IsPoolFilled => _isPoolFilled;
        public bool IsSequenceStarted => _isSequenceStarted;
        public bool IsDipped => _isDipped;

        public Transform CraneGantry => craneGantry;
        public Transform CraneTrolley => craneTrolley;
        public Transform CraneSpreader => craneSpreader;

        private bool _isHouseAtConveyorLip = false;
        private bool _isPoolFilled = false;
        private bool _isSequenceStarted = false;
        private bool _isDipped = false;

        private void OnEnable()
        {
            var pool = FindAnyObjectByType<PaintPoolWaterRise>();
            if (pool != null) pool.OnPaintPoolFilled.AddListener(OnPoolFilledHandler);
        }

        private void OnDisable()
        {
            var pool = FindAnyObjectByType<PaintPoolWaterRise>();
            if (pool != null) pool.OnPaintPoolFilled.RemoveListener(OnPoolFilledHandler);
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            AutoResolveReferences();
        }

        public void AutoResolveReferences()
        {
            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }
            if (conveyorEndLipPosition == null)
            {
                var lipObj = GameObject.Find("Conveyor_Straight_End_Lip");
                if (lipObj != null) conveyorEndLipPosition = lipObj.transform;
            }
            if (insidePoolPosition == null)
            {
                var pObj = GameObject.Find("Paint_Liquid_Mesh") ?? GameObject.Find("Painting_Pool_Structure");
                if (pObj != null) insidePoolPosition = pObj.transform;
            }
            if (truckCargoBedPosition == null)
            {
                var tbObj = GameObject.Find("Truck_Cargo_Bed_Socket") ?? GameObject.Find("Truck_Cargo_Bed");
                if (tbObj != null) truckCargoBedPosition = tbObj.transform;
            }
            if (truckTransform == null)
            {
                var trkObj = GameObject.Find("Delivery_Truck");
                if (trkObj != null) truckTransform = trkObj.transform;
            }
            if (craneGantry == null)
            {
                var gObj = transform.Find("Gantry_Bridge_Frame");
                if (gObj != null) craneGantry = gObj;
            }
            if (craneTrolley == null)
            {
                var tObj = transform.Find("Gantry_Bridge_Frame/Trolley_Carriage");
                if (tObj != null) craneTrolley = tObj;
            }
            if (craneSpreader == null)
            {
                var sObj = transform.Find("Crane_Spreader_Head");
                if (sObj != null) craneSpreader = sObj;
            }
            if (electromagnet == null && craneSpreader != null)
            {
                electromagnet = craneSpreader.GetComponentInChildren<ToyStoryElectromagnet>();
            }
            if ((cableTopAnchors == null || cableTopAnchors.Length == 0) && craneTrolley != null)
            {
                var anchors = new List<Transform>();
                for (int i = 0; i < 4; i++)
                {
                    var a = craneTrolley.Find("Cable_Top_Anchor_" + i);
                    if (a != null) anchors.Add(a);
                }
                if (anchors.Count == 4) cableTopAnchors = anchors.ToArray();
            }
            if ((cableBottomAnchors == null || cableBottomAnchors.Length == 0) && craneSpreader != null)
            {
                var anchors = new List<Transform>();
                for (int i = 0; i < 4; i++)
                {
                    var a = craneSpreader.Find("Cable_Bot_Anchor_" + i);
                    if (a != null) anchors.Add(a);
                }
                if (anchors.Count == 4) cableBottomAnchors = anchors.ToArray();
            }
            if (hoistCables == null || hoistCables.Length == 0)
            {
                var cableParent = transform.Find("Crane_4_Steel_Cables");
                if (cableParent != null)
                {
                    var lines = cableParent.GetComponentsInChildren<LineRenderer>();
                    if (lines.Length > 0) hoistCables = lines;
                }
            }
        }

        private void LateUpdate()
        {
            SynchronizeSpreaderKinematics();
            UpdateHoistCables();
        }

        public void SynchronizeSpreaderKinematics()
        {
            if (craneSpreader != null && craneTrolley != null)
            {
                Vector3 tp = craneTrolley.position;
                Vector3 sp = craneSpreader.position;
                if (Mathf.Abs(sp.x - tp.x) > 0.0001f || Mathf.Abs(sp.z - tp.z) > 0.0001f)
                {
                    craneSpreader.position = new Vector3(tp.x, sp.y, tp.z);
                }
            }
        }

        private void UpdateHoistCables()
        {
            if (hoistCables == null) return;

            if (cableTopAnchors != null && cableBottomAnchors != null &&
                cableTopAnchors.Length == hoistCables.Length && cableBottomAnchors.Length == hoistCables.Length)
            {
                for (int i = 0; i < hoistCables.Length; i++)
                {
                    if (hoistCables[i] != null && cableTopAnchors[i] != null && cableBottomAnchors[i] != null)
                    {
                        hoistCables[i].positionCount = 2;
                        hoistCables[i].SetPosition(0, cableTopAnchors[i].position);
                        hoistCables[i].SetPosition(1, cableBottomAnchors[i].position);
                    }
                }
                return;
            }

            if (craneTrolley == null || craneSpreader == null) return;
            Vector3 tPos = craneTrolley.position;
            Vector3 sPos = craneSpreader.position;

            Vector3[] offsets = new Vector3[] {
                new Vector3(-1.1f, 0f, 0.9f),
                new Vector3(1.1f, 0f, 0.9f),
                new Vector3(-1.1f, 0f, -0.9f),
                new Vector3(1.1f, 0f, -0.9f)
            };

            for (int i = 0; i < hoistCables.Length; i++)
            {
                if (hoistCables[i] == null) continue;
                Vector3 off = (i < offsets.Length) ? offsets[i] : Vector3.zero;
                hoistCables[i].positionCount = 2;
                hoistCables[i].SetPosition(0, tPos + off);
                hoistCables[i].SetPosition(1, sPos + off);
            }
        }

        private void SetMagnet(bool active)
        {
            if (electromagnet != null)
            {
                electromagnet.SetMagnetActive(active);
            }
        }

        /// <summary>
        /// Dipanggil saat cairan kolam cat telah penuh (OnPaintPoolFilled)
        /// setelah pemain menyelesaikan puzzle CoopVolumeSlider (70 m³).
        /// </summary>
        public void OnPoolFilledHandler()
        {
            _isPoolFilled = true;
            Debug.Log("<color=cyan>[PaintingCraneDipping]</color> Kolam cat telah terisi penuh cairan! Mengecek kesiapan rumah di bibir conveyor...");
            CheckAndStartSequence();
        }

        /// <summary>
        /// Dipanggil saat rumah tiba di bibir ujung conveyor lurus (Z ~ 134.5).
        /// Rumah berhenti rapi di conveyor dan menunggu kolam terisi sebelum derek mengambilnya.
        /// </summary>
        public void NotifyHouseArrivedAtConveyorLip(GameObject house)
        {
            _isHouseAtConveyorLip = true;
            if (house != null) houseTransform = house.transform;
            Debug.Log("<color=cyan>[PaintingCraneDipping]</color> Rumah tiba di bibir conveyor (Z ~ 134.5)! Menunggu kolam cat terisi penuh...");
            CheckAndStartSequence();
        }

        /// <summary>
        /// Memeriksa apakah KEDUA syarat terpenuhi:
        /// 1. Rumah sudah berada di ujung conveyor.
        /// 2. Kolam cat sudah terisi penuh oleh puzzle pemain.
        /// </summary>
        public void CheckAndStartSequence()
        {
            if (_isSequenceStarted || _isDipped) return;

            if (_isHouseAtConveyorLip && _isPoolFilled)
            {
                _isSequenceStarted = true;
                StartCoroutine(PickFromConveyorDipAndLoadTruckRoutine());
            }
        }

        /// <summary>
        /// Kompatibilitas mundur / Cheat mode / Event pemicu langsung.
        /// </summary>
        public void StartDippingSequence()
        {
            if (_isSequenceStarted || _isDipped) return;
            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }
            _isHouseAtConveyorLip = true;
            _isPoolFilled = true;
            CheckAndStartSequence();
        }

        /// <summary>
        /// Kompatibilitas mundur / Event trigger.
        /// </summary>
        public void TriggerHousePlunge(GameObject house)
        {
            if (_isSequenceStarted || _isDipped) return;
            if (house != null) houseTransform = house.transform;
            _isHouseAtConveyorLip = true;
            _isPoolFilled = true;
            CheckAndStartSequence();
        }

        /// <summary>
        /// Cheat / Helper untuk langsung menguji sekuens Derek Mengambil Rumah -> Mencelupkan -> Memuat ke Truk.
        /// </summary>
        public void DevTriggerPickDipAndLoad()
        {
            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }
            if (houseTransform != null)
            {
                Vector3 convLip = conveyorEndLipPosition != null ? conveyorEndLipPosition.position : new Vector3(0f, 0.5f, 134.5f);
                houseTransform.position = convLip;
                houseTransform.rotation = Quaternion.identity;
            }
            var poolWater = FindAnyObjectByType<PaintPoolWaterRise>();
            if (poolWater != null && !poolWater.IsFull)
            {
                poolWater.StartFillingPool();
            }
            _isHouseAtConveyorLip = true;
            _isPoolFilled = true;
            _isSequenceStarted = false;
            _isDipped = false;
            CheckAndStartSequence();
        }

        /// <summary>
        /// Sekuens Lengkap Crane Sesuai Instruksi User:
        /// 1. Crane bergerak ke atas bibir conveyor (Z ~ 134.5).
        /// 2. Spreader turun dan magnet mengunci rumah di conveyor.
        /// 3. Angkat rumah dari conveyor ke udara.
        /// 4. Crane bergerak ke atas kolam cat (Z = 142.0).
        /// 5. Crane MENURUNKAN & MENYELUPKAN RUMAH KE DALAM KOLAM CAT PENUH.
        /// 6. Efek cipratan kabyurr + transformasi warna material glossy.
        /// 7. Angkat rumah yang sudah dicat keluar dari kolam.
        /// 8. Geser troli crane ke samping kiri (X = -7.5) di atas bak truk pengiriman.
        /// 9. Turunkan rumah ke atas bak truk, lepaskan magnet, bunyikan lonceng sukses!
        /// 10. Crane kembali standby dan Pintu Garasi Besi terbuka!
        /// </summary>
        private IEnumerator PickFromConveyorDipAndLoadTruckRoutine()
        {
            _isDipped = true;

            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }

            if (houseTransform == null)
            {
                Debug.LogWarning("[PaintingCraneDipping] House_Structure tidak ditemukan!");
                yield break;
            }

            Debug.Log("<color=yellow>[PaintingCraneDipping]</color> Memulai sekuens Crane: Ambil Rumah di Conveyor -> Celup ke Kolam Cat -> Taruh di Truk!");

            Vector3 convLipPos = conveyorEndLipPosition != null ? conveyorEndLipPosition.position : new Vector3(0f, 0.5f, 134.5f);
            Vector3 poolCenter = insidePoolPosition != null ? insidePoolPosition.position : new Vector3(0f, -0.1f, 142f);
            Vector3 truckDockPos = truckCargoBedPosition != null ? truckCargoBedPosition.position : new Vector3(-7.5f, 0.88f, 140.8f);

            // =========================================================================
            // TAHAP 1: GANTRY CRANE BERGESER KE ATAS UJUNG CONVEYOR (Z = 134.5)
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveHorizontal(0f, convLipPos.z, 2.2f));

            // =========================================================================
            // TAHAP 2: SPREADER TURUN MENGAMBIL RUMAH DARI CONVEYOR
            // =========================================================================
            float housePickupY = convLipPos.y + 3.25f; // Spreader docked at roof top
            yield return StartCoroutine(MoveSpreaderY(housePickupY, 1.8f));

            // Aktifkan magnet & cengkeram rumah
            SetMagnet(true);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.4f);

            houseTransform.SetParent(craneSpreader, true);

            // =========================================================================
            // TAHAP 3: ANGKAT RUMAH DARI CONVEYOR KE KETINGGIAN AMAN (Y = 7.5m)
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.8f));

            // =========================================================================
            // TAHAP 4: GANTRY CRANE BERGERAK KE ATAS KOLAM CAT PENUH (Z = 142.0)
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveHorizontal(0f, poolCenter.z, 2.4f));

            // =========================================================================
            // TAHAP 5: CELUPKAN RUMAH KE DALAM KOLAM CAT PENUH (DIPPING & PAINTING)
            // =========================================================================
            // Turunkan rumah ke dalam cairan cat (Y liquid = 0.8, spreader ke ~ 2.4f sehingga rumah terendam penuh)
            float dippingY = 2.4f;
            float dipElapsed = 0f;
            float dipDuration = 1.6f;
            float sStartY = craneSpreader != null ? craneSpreader.position.y : spreaderStandbyY;
            bool splashTriggered = false;

            while (dipElapsed < dipDuration)
            {
                dipElapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, dipElapsed / dipDuration);
                float curY = Mathf.Lerp(sStartY, dippingY, t);

                if (craneSpreader != null && craneTrolley != null)
                {
                    craneSpreader.position = new Vector3(craneTrolley.position.x, curY, craneTrolley.position.z);
                }
                UpdateHoistCables();

                // Saat bagian bawah rumah menyentuh permukaan cat (sekitar t ~ 0.55)
                if (!splashTriggered && t >= 0.55f)
                {
                    splashTriggered = true;
                    PlaySplashSoundEffect();
                    SpawnPaintSplashVFX(new Vector3(poolCenter.x, 0.8f, poolCenter.z));
                    ApplyPaintMaterials();
                    Debug.Log("<color=cyan>[PaintingCraneDipping]</color> KABYURRR! Rumah tercelup ke dalam cat glossy!");
                }

                yield return null;
            }

            if (craneSpreader != null && craneTrolley != null)
            {
                craneSpreader.position = new Vector3(craneTrolley.position.x, dippingY, craneTrolley.position.z);
            }
            UpdateHoistCables();

            if (!splashTriggered)
            {
                PlaySplashSoundEffect();
                SpawnPaintSplashVFX(new Vector3(poolCenter.x, 0.8f, poolCenter.z));
                ApplyPaintMaterials();
            }

            // Efek celup bobbing pelan di dalam cat selama 1.2 detik
            float bobElapsed = 0f;
            float bobDuration = 1.2f;
            while (bobElapsed < bobDuration)
            {
                bobElapsed += Time.deltaTime;
                float bobOffset = Mathf.Sin(bobElapsed * 6f) * 0.12f;
                if (craneSpreader != null && craneTrolley != null)
                {
                    craneSpreader.position = new Vector3(craneTrolley.position.x, dippingY + bobOffset, craneTrolley.position.z);
                }
                UpdateHoistCables();
                yield return null;
            }

            if (craneSpreader != null && craneTrolley != null)
            {
                craneSpreader.position = new Vector3(craneTrolley.position.x, dippingY, craneTrolley.position.z);
            }
            UpdateHoistCables();

            // =========================================================================
            // TAHAP 6: ANGKAT RUMAH YANG SUDAH DICAT KELUAR DARI KOLAM
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 2.0f));

            yield return new WaitForSeconds(0.4f);

            // =========================================================================
            // TAHAP 7: GESER TROLI KE SAMPING KIRI KE ATAS BAK TRUK (X = -7.5, Z = 140.8)
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveHorizontal(truckDockPos.x, truckDockPos.z, 2.8f));

            // =========================================================================
            // TAHAP 8: TURUNKAN RUMAH KE ATAS BAK KARGO TRUK
            // =========================================================================
            float truckDropSpreaderY = truckDockPos.y + 3.25f;
            yield return StartCoroutine(MoveSpreaderY(truckDropSpreaderY, 2.0f));

            // Lepaskan cengkeraman magnet di atas bak truk
            SetMagnet(false);
            PlaySound(clawAttachSound);
            PlaySound(completionChime);
            yield return new WaitForSeconds(0.4f);

            // Lepas parent rumah dari crane, jadikan anak bak kargo truk
            Transform truckParent = truckCargoBedPosition != null ? truckCargoBedPosition : (truckTransform != null ? truckTransform : null);
            if (truckParent != null)
            {
                houseTransform.SetParent(truckParent, true);
            }
            else
            {
                houseTransform.SetParent(null, true);
            }
            houseTransform.position = new Vector3(truckDockPos.x, truckDockPos.y, truckDockPos.z);
            houseTransform.rotation = Quaternion.identity;

            Debug.Log("<color=green>[PaintingCraneDipping]</color> RUMAH SELESAI DICAT & BERHASIL DIMUAT KE BAK TRUK PENGIRIMAN!");
            OnHouseLoadedOnTruck?.Invoke();

            yield return new WaitForSeconds(0.5f);

            // =========================================================================
            // TAHAP 9: KEPALA SPREADER CRANE KEMBALI NAIK & GANTRY KEMBALI KE POSISI TENGAH
            // =========================================================================
            PlaySound(craneMoveSound);
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.8f));
            yield return StartCoroutine(MoveHorizontal(0f, poolCenter.z, 2.2f));

            // =========================================================================
            // TAHAP 10: PINTU GARASI BESI TERBUKA! (ROLLING GARAGE DOOR OPEN)
            // =========================================================================
            Debug.Log("<color=green>[PaintingCraneDipping]</color> MEMICU PEMBUKAAN PINTU GARASI KELUAR PABRIK!");
            OnPaintingCompleted?.Invoke();
        }

        private IEnumerator MoveHorizontal(float targetX, float targetZ, float duration)
        {
            if (craneGantry == null || craneTrolley == null) yield break;

            Vector3 startGantry = craneGantry.position;
            Vector3 startTrolley = craneTrolley.position;
            float el = 0f;
            while (el < duration)
            {
                el += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, el / duration);
                float newZ = Mathf.Lerp(startGantry.z, targetZ, t);
                float newX = Mathf.Lerp(startTrolley.x, targetX, t);

                craneGantry.position = new Vector3(startGantry.x, startGantry.y, newZ);
                craneTrolley.position = new Vector3(newX, startTrolley.y, craneTrolley.position.z);
                SynchronizeSpreaderKinematics();
                UpdateHoistCables();
                yield return null;
            }
            craneGantry.position = new Vector3(startGantry.x, startGantry.y, targetZ);
            craneTrolley.position = new Vector3(targetX, startTrolley.y, craneTrolley.position.z);
            SynchronizeSpreaderKinematics();
            UpdateHoistCables();
        }

        private IEnumerator MoveSpreaderY(float targetY, float duration)
        {
            if (craneSpreader == null) yield break;

            float startY = craneSpreader.position.y;
            float el = 0f;
            while (el < duration)
            {
                el += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, el / duration);
                float newY = Mathf.Lerp(startY, targetY, t);

                float curX = craneTrolley != null ? craneTrolley.position.x : craneSpreader.position.x;
                float curZ = craneTrolley != null ? craneTrolley.position.z : craneSpreader.position.z;
                craneSpreader.position = new Vector3(curX, newY, curZ);
                UpdateHoistCables();
                yield return null;
            }
            float finalX = craneTrolley != null ? craneTrolley.position.x : craneSpreader.position.x;
            float finalZ = craneTrolley != null ? craneTrolley.position.z : craneSpreader.position.z;
            craneSpreader.position = new Vector3(finalX, targetY, finalZ);
            UpdateHoistCables();
        }

        private void PlaySplashSoundEffect()
        {
            if (splashSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(splashSound);
            }
            else if (audioSource != null)
            {
                var clip = AudioClip.Create("ProceduralSplash", 22050, 1, 22050, false);
                float[] data = new float[22050];
                var rand = new System.Random(42);
                for (int i = 0; i < data.Length; i++)
                {
                    float t = (float)i / data.Length;
                    float env = Mathf.Exp(-t * 6f);
                    float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.7f;
                    float lowHum = Mathf.Sin(2f * Mathf.PI * (80f - t * 40f) * t) * 0.5f;
                    data[i] = (noise + lowHum) * env;
                }
                clip.SetData(data, 0);
                audioSource.PlayOneShot(clip, 0.9f);
            }
        }

        private void SpawnPaintSplashVFX(Vector3 pos)
        {
            var splashContainer = new GameObject("PaintSplash_Burst");
            splashContainer.transform.position = pos;

            var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var splashMat = new Material(litShader);
            splashMat.color = new Color(0.15f, 0.7f, 0.95f, 0.95f);
            if (splashMat.HasProperty("_Smoothness")) splashMat.SetFloat("_Smoothness", 0.8f);

            for (int i = 0; i < 14; i++)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.name = "PaintDroplet_" + i;
                drop.transform.SetParent(splashContainer.transform);
                drop.transform.position = pos + Vector3.up * 0.3f;
                drop.transform.localScale = Vector3.one * Random.Range(0.2f, 0.45f);

                var col = drop.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var mr = drop.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = splashMat;

                var rb = drop.AddComponent<Rigidbody>();
                float angle = (i / 14f) * Mathf.PI * 2f;
                Vector3 burstDir = new Vector3(Mathf.Cos(angle), Random.Range(1.2f, 2.2f), Mathf.Sin(angle)).normalized;
                rb.linearVelocity = burstDir * Random.Range(4f, 8f);
            }

            Destroy(splashContainer, 2.5f);
        }

        private void ApplyPaintMaterials()
        {
            if (houseTransform == null) return;

            var renderers = houseTransform.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                string n = r.gameObject.name.ToLower();

                if (n.Contains("roof") || n.Contains("prism"))
                {
                    r.material.color = paintedRoofColor;
                }
                else if (n.Contains("door"))
                {
                    r.material.color = paintedDoorColor;
                }
                else if (n.Contains("window"))
                {
                    r.material.color = Color.white;
                }
                else
                {
                    r.material.color = paintedWallColor;
                }
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
