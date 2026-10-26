using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Chapter3.Conveyor;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Pengendali Derek Gantry Raksasa Otomatis (Industrial Gantry Crane).
    /// - Menggunakan 4 tali kawat baja (dynamic steel wire cables) yang menghubungkan troli dan spreader magnet.
    /// - Multi-axis: Gantry maju/mundur (Z), Trolley kiri/kanan (X), Spreader naik/turun (Y).
    /// - Tahap 1: Jaring-jaring sudah menempel di magnet spreader sejak awal di atas meja kerja. Begitu tombol slam aktif,
    ///   derek langsung menurunkan spreader secara vertikal ke meja, melepas magnet, dan spreader naik kembali.
    /// - Tahap 2 & 3: Sekuens pasca-lipatan jaring (OnBothNetsFolded):
    ///   1. Menjemput Atap Prisma, magnet aktif, mengangkat ke udara.
    ///   2. Menurunkan atap prisma presisi di atas Balok (membentuk kerangka rumah utuh).
    ///   3. Magnet mengunci kerangka rumah utuh.
    ///   4. Mengangkat rumah tinggi ke udara (clearance aman Y ~ 6.5f).
    ///   5. Bergerak maju menyusuri rel Z menuju pintu gerbang (Blast Gate) / conveyor.
    ///   6. Membuka pintu gerbang ke atas.
    ///   7. Menurunkan rumah ke atas dudukan platform scaffolding / conveyor belt.
    ///   8. Magnet dilepas.
    ///   9. Scaffolding / conveyor aktif bergerak membawa rumah maju menyusuri pabrik.
    ///   10. Spreader ditarik naik dan bergerak mundur kembali ke posisi standby di atas meja kerja.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class FactoryCraneController : MonoBehaviour
    {
        [Header("Crane Multi-Axis Transforms")]
        [Tooltip("Rangka utama gantry bridge (bergerak maju/mundur di sumbu Z)")]
        [SerializeField] private Transform craneGantry;

        [Tooltip("Kereta troli winch (bergerak kiri/kanan di sumbu X sepanjang balok gantry)")]
        [SerializeField] private Transform craneTrolley;

        [Tooltip("Kepala pengait/spreader magnet (bergerak naik/turun di sumbu Y via kabel)")]
        [SerializeField] private Transform craneSpreader;

        [Header("Dynamic 4-Cable Rig")]
        [SerializeField] private LineRenderer[] cableLines = new LineRenderer[4];
        [SerializeField] private Transform[] cableTopAnchors = new Transform[4];
        [SerializeField] private Transform[] cableBottomAnchors = new Transform[4];

        [Header("Electromagnet Head")]
        [SerializeField] private ToyStoryElectromagnet electromagnet;

        [Header("Targets & Objects")]
        [SerializeField] private GameObject netsContainer;
        [SerializeField] private Transform foldingTablePosition;
        [SerializeField] private Transform prismRoofObject;
        [SerializeField] private Transform cubeBaseObject;
        [SerializeField] private Transform houseStructureObject;
        [SerializeField] private Transform conveyorDropPosition;
        [SerializeField] private FactoryConveyorAndPusher conveyorController;

        [Header("Blast Gate")]
        [SerializeField] private Transform blastGateDoor;
        [SerializeField] private float blastGateOpenHeight = 5.5f;

        [Header("Standby Heights & Speeds")]
        [SerializeField] private float spreaderStandbyY = 7.5f;
        [SerializeField] private float liftClearanceY = 6.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip craneMoveSound;
        [SerializeField] private AudioClip clawAttachSound;
        [SerializeField] private AudioClip gateOpenSound;

        [Header("Events")]
        public UnityEvent OnNetsDelivered = new UnityEvent();
        public UnityEvent OnRoofStacked = new UnityEvent();
        public UnityEvent OnHousePlacedOnConveyor = new UnityEvent();

        public bool IsBusy { get; private set; } = false;

        private Vector3 _gantryStandbyPos;
        private Vector3 _trolleyStandbyPos;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (electromagnet == null && craneSpreader != null)
            {
                electromagnet = craneSpreader.GetComponentInChildren<ToyStoryElectromagnet>();
            }

            if (conveyorController == null)
            {
                conveyorController = Object.FindAnyObjectByType<FactoryConveyorAndPusher>();
            }

            if (craneGantry != null) _gantryStandbyPos = craneGantry.position;
            if (craneTrolley != null) _trolleyStandbyPos = craneTrolley.position;

            // Fitur 3: Pastikan netsContainer sejak awal menempel di craneSpreader menggantung di atas meja
            EnsureNetsAttachedToSpreaderAtStart();
        }

        private void EnsureNetsAttachedToSpreaderAtStart()
        {
            if (netsContainer == null)
            {
                GameObject nc = GameObject.Find("Nets_Container");
                if (nc != null) netsContainer = nc;
            }

            if (netsContainer != null && craneSpreader != null)
            {
                if (netsContainer.transform.parent != craneSpreader)
                {
                    netsContainer.transform.SetParent(craneSpreader, false);
                }

                // Cari Copper_Induction_Coil untuk memastikan jaring berada persis di bawahnya
                GameObject coilObj = GameObject.Find("Copper_Induction_Coil");
                if (coilObj != null)
                {
                    Renderer coilRenderer = coilObj.GetComponent<Renderer>();
                    if (coilRenderer != null)
                    {
                        float bottomY = coilRenderer.bounds.min.y;
                        netsContainer.transform.position = new Vector3(craneSpreader.position.x, bottomY - 0.05f, craneSpreader.position.z);
                    }
                    else
                    {
                        netsContainer.transform.localPosition = new Vector3(0f, -0.72f, 0f);
                    }
                }
                else
                {
                    netsContainer.transform.localPosition = new Vector3(0f, -0.72f, 0f);
                }

                netsContainer.transform.localRotation = Quaternion.identity;
                SetMagnet(true);
            }
        }

        private void OnEnable()
        {
            var actManager = Object.FindAnyObjectByType<Factory.FactoryActivationManager>();
            if (actManager != null)
            {
                actManager.OnFactoryActivated.AddListener(DeliverNets);
            }

            NetFolding.NetFoldingMinigame.OnBothNetsFolded += HandleNetsFolded;
            HouseSocketManager.OnHouseFullyAssembled += HandleHouseAssembled;
        }

        private void OnDisable()
        {
            var actManager = Object.FindAnyObjectByType<Factory.FactoryActivationManager>();
            if (actManager != null)
            {
                actManager.OnFactoryActivated.RemoveListener(DeliverNets);
            }

            NetFolding.NetFoldingMinigame.OnBothNetsFolded -= HandleNetsFolded;
            HouseSocketManager.OnHouseFullyAssembled -= HandleHouseAssembled;
        }

        private void LateUpdate()
        {
            SynchronizeSpreaderKinematics();
            UpdateCables();
        }

        /// <summary>
        /// Mengunci posisi horizontal Spreader Head persis di bawah Trolley Carriage secara real-time.
        /// Menurut prinsip fisika derek gantry (overhead gantry crane), kepala spreader menggantung murni
        /// di bawah troli karena tarikan gravitasi, sehingga koordinat horizontal X dan Z spreader harus
        /// SELALU identik dengan troli setiap frame tanpa miring atau tertinggal.
        /// </summary>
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

        /// <summary>
        /// Memperbarui 4 tali kawat baja setiap frame agar selalu terhubung presisi
        /// antara winch drum di troli dan 4 sudut spreader magnet.
        /// </summary>
        private void UpdateCables()
        {
            if (cableLines == null || cableTopAnchors == null || cableBottomAnchors == null) return;

            for (int i = 0; i < cableLines.Length; i++)
            {
                if (cableLines[i] != null && cableTopAnchors[i] != null && cableBottomAnchors[i] != null)
                {
                    cableLines[i].positionCount = 2;
                    cableLines[i].SetPosition(0, cableTopAnchors[i].position);
                    cableLines[i].SetPosition(1, cableBottomAnchors[i].position);
                }
            }
        }

        // =========================================================================
        // TAHAP 1: Menurunkan Jaring-Jaring Geometri ke Meja Kerja (Animasi Tinggal Turun)
        // =========================================================================
        public void DeliverNets()
        {
            if (IsBusy) return;
            StartCoroutine(DeliverNetsRoutine());
        }

        private IEnumerator DeliverNetsRoutine()
        {
            IsBusy = true;
            PlaySound(craneMoveSound);

            SynchronizeSpreaderKinematics();
            UpdateCables();

            Vector3 tablePos = foldingTablePosition != null ? foldingTablePosition.position : new Vector3(0f, 0.4f, 10f);

            // Jaring sudah berada di bawah spreader. Derek langsung menurunkan spreader secara vertikal (-Y) ke atas meja kerja.
            float tableDockY = tablePos.y + 1.1f;
            yield return StartCoroutine(MoveSpreaderY(tableDockY, 2.2f));

            // Lepaskan magnet di atas meja
            SetMagnet(false);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.3f);

            // Lepaskan parenting jaring agar stabil di atas meja kerja
            if (netsContainer != null)
            {
                Transform parentTarget = foldingTablePosition != null ? foldingTablePosition.parent : null;
                netsContainer.transform.SetParent(parentTarget, true);
                netsContainer.transform.position = new Vector3(tablePos.x, tablePos.y + 0.5f, tablePos.z);
            }

            // Tarik spreader kawat kembali ke atas (ketinggian aman Y = standby)
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.5f));

            IsBusy = false;
            Debug.Log("<color=green>[FactoryCrane]</color> JARING-JARING DITURUNKAN KE MEJA! SPREADER KEMBALI STANDBY.");
            OnNetsDelivered?.Invoke();

            // Aktifkan minigame pelipatan di meja
            var minigame = Object.FindAnyObjectByType<NetFolding.NetFoldingMinigame>(FindObjectsInactive.Include);
            if (minigame != null)
            {
                minigame.ActivateMinigame(true);
            }
        }

        // =========================================================================
        // TAHAP 2: Mengambil Atap Prisma, Meletakkan di Atas Balok, Lalu Head Naik Standby
        // =========================================================================
        private void HandleNetsFolded()
        {
            if (IsBusy) return;
            StartCoroutine(StackRoofOnBeamRoutine());
        }

        // =========================================================================
        // TAHAP 3 & 4: Setelah Pintu & Jendela Terpasang oleh Olly, Bawa Rumah ke Conveyor
        // =========================================================================
        private void HandleHouseAssembled()
        {
            if (IsBusy) return;
            StartCoroutine(TransportHouseToConveyorRoutine());
        }

        private IEnumerator StackRoofOnBeamRoutine()
        {
            IsBusy = true;
            yield return new WaitForSeconds(0.4f);
            PlaySound(craneMoveSound);

            ResolveObjectReferences();

            Vector3 roofPos = prismRoofObject != null ? prismRoofObject.position : new Vector3(2.8f, 0.9f, 10f);
            Vector3 basePos = cubeBaseObject != null ? cubeBaseObject.position : new Vector3(-2.8f, 0.9f, 10f);

            // 1. Geser troli di sumbu X ke posisi Atap Prisma (Gantry tetap di Z = 10)
            yield return StartCoroutine(MoveTrolleyX(roofPos.x, 1.4f));

            // 2. Turunkan spreader ke atas Atap Prisma
            float roofPickupY = roofPos.y + 0.9f;
            yield return StartCoroutine(MoveSpreaderY(roofPickupY, 1.4f));

            // 3. Magnet aktif mencengkeram atap prisma
            SetMagnet(true);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.35f);

            if (prismRoofObject != null && craneSpreader != null)
            {
                prismRoofObject.SetParent(craneSpreader, true);
            }

            // 4. Angkat atap prisma ke udara
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.4f));

            // 5. Geser troli di sumbu X ke atas Balok (Beam)
            yield return StartCoroutine(MoveTrolleyX(basePos.x, 1.8f));

            // 6. Turunkan atap prisma tepat di atas Balok (Balok tinggi 2.0m -> basePos.y + 2.0m)
            Vector3 targetStackPos = new Vector3(basePos.x, basePos.y + 2.0f, basePos.z);
            float stackDockY = targetStackPos.y + 0.9f;
            yield return StartCoroutine(MoveSpreaderY(stackDockY, 1.6f));

            // 7. Lepaskan cengkeraman magnet di atas balok
            SetMagnet(false);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.35f);

            // Pastikan House_Structure berada tepat di posisi Balok (basePos) dengan rotasi identity
            if (houseStructureObject != null)
            {
                houseStructureObject.gameObject.SetActive(true);
                houseStructureObject.position = basePos;
                houseStructureObject.rotation = Quaternion.identity;

                if (cubeBaseObject != null)
                {
                    cubeBaseObject.SetParent(houseStructureObject, true);
                    cubeBaseObject.localPosition = Vector3.zero;
                    cubeBaseObject.localRotation = Quaternion.identity;
                }
            }

            // Lepaskan atap prisma dari spreader dan pasang di atas balok / struktur rumah
            if (prismRoofObject != null)
            {
                prismRoofObject.position = targetStackPos;
                prismRoofObject.rotation = Quaternion.identity;
                if (houseStructureObject != null)
                {
                    prismRoofObject.SetParent(houseStructureObject, true);
                    prismRoofObject.localPosition = new Vector3(0f, 2.0f, 0f);
                    prismRoofObject.localRotation = Quaternion.identity;
                }
                else if (cubeBaseObject != null)
                {
                    prismRoofObject.SetParent(cubeBaseObject, true);
                }
                else
                {
                    prismRoofObject.SetParent(null, true);
                }
            }

            // Pastikan ketiga soket merah (1 Pintu + 2 Jendela) di dinding samping kanan balok aktif & terlihat jelas
            if (houseStructureObject != null)
            {
                var socketMgr = houseStructureObject.GetComponent<HouseSocketManager>();
                if (socketMgr != null)
                {
                    socketMgr.EnsureAllSocketsVisible();
                }
            }

            OnRoofStacked?.Invoke();
            Debug.Log("<color=green>[FactoryCrane]</color> TAHAP 2 SELESAI: ATAP PRISMA DI ATAS BALOK & MAGNET DILEPAS! HEAD KEMBALI KE ATAS.");

            // 8. Head spreader kembali naik ke atas (standby height)
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.4f));

            // 9. Geser troli kembali ke posisi tengah (standby X = 0)
            yield return StartCoroutine(MoveTrolleyX(_trolleyStandbyPos.x, 1.2f));

            IsBusy = false;
            // Derek berhenti di sini dan standby!
            // Pemain kini leluasa memasang pintu dan 2 jendela menggunakan telekinesis Olly.
        }

        private IEnumerator TransportHouseToConveyorRoutine()
        {
            IsBusy = true;
            yield return new WaitForSeconds(0.5f);
            PlaySound(craneMoveSound);

            ResolveObjectReferences();

            Vector3 basePos = cubeBaseObject != null ? cubeBaseObject.position : new Vector3(-2.8f, 0.9f, 10f);
            Vector3 housePos = houseStructureObject != null ? houseStructureObject.position : basePos;
            Vector3 conveyorPos = conveyorDropPosition != null ? conveyorDropPosition.position : new Vector3(0f, 0.5f, 27.5f);

            // 1. Geser troli di sumbu X ke posisi rumah lengkap di atas meja kerja (X = housePos.x)
            yield return StartCoroutine(MoveTrolleyX(housePos.x, 1.4f));

            // 2. Head crane turun mengambil rumah lengkap
            float housePickupY = housePos.y + 3.25f;
            yield return StartCoroutine(MoveSpreaderY(housePickupY, 1.6f));

            // 3. Magnet aktif mengunci seluruh kerangka rumah
            SetMagnet(true);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.4f);

            if (houseStructureObject != null && craneSpreader != null)
            {
                if (cubeBaseObject != null)
                {
                    cubeBaseObject.SetParent(houseStructureObject, true);
                    cubeBaseObject.localPosition = Vector3.zero;
                    cubeBaseObject.localRotation = Quaternion.identity;
                }
                if (prismRoofObject != null)
                {
                    prismRoofObject.SetParent(houseStructureObject, true);
                    prismRoofObject.localPosition = new Vector3(0f, 2.0f, 0f);
                    prismRoofObject.localRotation = Quaternion.identity;
                }
                houseStructureObject.SetParent(craneSpreader, true);
            }
            else if (craneSpreader != null)
            {
                if (cubeBaseObject != null) cubeBaseObject.SetParent(craneSpreader, true);
                if (prismRoofObject != null) prismRoofObject.SetParent(craneSpreader, true);
            }

            // 4. Angkat rumah tinggi ke udara (clearance aman Y ~ 6.5f)
            yield return StartCoroutine(MoveSpreaderY(liftClearanceY, 1.6f));

            // 5. Geser troli ke posisi tengah (X = 0) agar sejajar dengan jalur conveyor
            yield return StartCoroutine(MoveTrolleyX(0f, 1.2f));

            // 6. Buka pintu gerbang besar conveyor (Blast Gate) ke atas
            StartCoroutine(OpenBlastGateRoutine());

            // 7. Seluruh komponen crane (Gantry frame, troli, tali kawat baja, head spreader, dan rumah)
            //    bergeser bersama-sama secara sinkron menyusuri sumbu Z menuju conveyor (Z = 27.5)
            yield return StartCoroutine(MoveGantryZ(conveyorPos.z, 3.2f));

            // 8. Derek menurunkan rumah ke atas dudukan platform scaffolding / conveyor belt
            Vector3 targetConveyorDock = new Vector3(conveyorPos.x, 0.85f, conveyorPos.z);
            float dropY = targetConveyorDock.y + 3.25f;
            yield return StartCoroutine(MoveSpreaderY(dropY, 2.0f));

            // 9. Magnet dilepas di atas conveyor
            SetMagnet(false);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.4f);

            Transform dropParent = conveyorDropPosition != null ? conveyorDropPosition.parent : null;
            if (houseStructureObject != null)
            {
                houseStructureObject.SetParent(dropParent, true);
                houseStructureObject.position = targetConveyorDock;
                houseStructureObject.rotation = Quaternion.identity;
                if (cubeBaseObject != null)
                {
                    cubeBaseObject.SetParent(houseStructureObject, false);
                    cubeBaseObject.localPosition = Vector3.zero;
                    cubeBaseObject.localRotation = Quaternion.identity;
                }
                if (prismRoofObject != null)
                {
                    prismRoofObject.SetParent(houseStructureObject, false);
                    prismRoofObject.localPosition = new Vector3(0f, 2.0f, 0f);
                    prismRoofObject.localRotation = Quaternion.identity;
                }
            }
            else if (cubeBaseObject != null)
            {
                cubeBaseObject.SetParent(dropParent, true);
                cubeBaseObject.position = targetConveyorDock;
                if (prismRoofObject != null)
                {
                    prismRoofObject.SetParent(cubeBaseObject, true);
                }
            }

            OnHousePlacedOnConveyor?.Invoke();

            // 10. Scaffolding / conveyor mulai bergerak membawa rumah maju menyusuri lintasan pabrik
            if (conveyorController != null)
            {
                conveyorController.PlaceHouseOnConveyor(houseStructureObject != null ? houseStructureObject : cubeBaseObject);
            }

            // 11. Head spreader ditarik naik kembali ke standby height
            yield return StartCoroutine(MoveSpreaderY(spreaderStandbyY, 1.5f));

            // 12. Crane secara keseluruhan kembali ke posisi awal di atas meja kerja (Z = 10, X = 0)
            yield return StartCoroutine(MoveHorizontal(_trolleyStandbyPos.x, _gantryStandbyPos.z, 2.8f));

            IsBusy = false;
            Debug.Log("<color=green>[FactoryCrane]</color> SEKUENS TAHAP 4 SELESAI: RUMAH DILETAKKAN DI CONVEYOR & DEREK KEMBALI KE POSISI AWAL!");
        }

        private void ResolveObjectReferences()
        {
            if (prismRoofObject == null)
            {
                GameObject pGo = GameObject.Find("Prism_Net_Object");
                if (pGo != null) prismRoofObject = pGo.transform;
            }

            if (cubeBaseObject == null)
            {
                GameObject cGo = GameObject.Find("Cube_Net_Object") ?? GameObject.Find("Cuboid_Net_Object");
                if (cGo != null) cubeBaseObject = cGo.transform;
            }

            if (houseStructureObject == null)
            {
                GameObject hGo = GameObject.Find("House_Structure");
                if (hGo != null) houseStructureObject = hGo.transform;
            }

            if (conveyorController == null)
            {
                conveyorController = Object.FindAnyObjectByType<FactoryConveyorAndPusher>();
            }
        }

        private IEnumerator OpenBlastGateRoutine()
        {
            PlaySound(gateOpenSound);
            if (blastGateDoor != null)
            {
                Vector3 start = blastGateDoor.position;
                Vector3 end = start + Vector3.up * blastGateOpenHeight;
                float dur = 2.2f;
                float el = 0f;
                while (el < dur)
                {
                    el += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, el / dur);
                    blastGateDoor.position = Vector3.Lerp(start, end, t);
                    yield return null;
                }
                blastGateDoor.position = end;
                Debug.Log("<color=green>[FactoryCrane]</color> PINTU GERBANG BESAR (BLAST GATE) TERBUKA KE ATAS!");
            }
        }

        /// <summary>
        /// Menggerakkan Gantry (sumbu Z) dan Trolley (sumbu X) secara simultan dan halus
        /// sembari mempertahankan spreader head dan 4 kabel baja selalu tegak lurus vertikal.
        /// </summary>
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
                craneTrolley.position = new Vector3(newX, startTrolley.y, startTrolley.z);
                SynchronizeSpreaderKinematics();
                UpdateCables();
                yield return null;
            }
            craneGantry.position = new Vector3(startGantry.x, startGantry.y, targetZ);
            craneTrolley.position = new Vector3(targetX, startTrolley.y, startTrolley.z);
            SynchronizeSpreaderKinematics();
            UpdateCables();
        }

        private IEnumerator MoveGantryZ(float targetZ, float duration)
        {
            if (craneGantry == null) yield break;

            Vector3 start = craneGantry.position;
            float el = 0f;
            while (el < duration)
            {
                el += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, el / duration);
                float newZ = Mathf.Lerp(start.z, targetZ, t);
                craneGantry.position = new Vector3(start.x, start.y, newZ);
                SynchronizeSpreaderKinematics();
                UpdateCables();
                yield return null;
            }
            craneGantry.position = new Vector3(start.x, start.y, targetZ);
            SynchronizeSpreaderKinematics();
            UpdateCables();
        }

        private IEnumerator MoveTrolleyX(float targetX, float duration)
        {
            if (craneTrolley == null) yield break;

            Vector3 start = craneTrolley.position;
            float el = 0f;
            while (el < duration)
            {
                el += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, el / duration);
                float newX = Mathf.Lerp(start.x, targetX, t);
                craneTrolley.position = new Vector3(newX, start.y, start.z);
                SynchronizeSpreaderKinematics();
                UpdateCables();
                yield return null;
            }
            craneTrolley.position = new Vector3(targetX, start.y, start.z);
            SynchronizeSpreaderKinematics();
            UpdateCables();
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
                UpdateCables();
                yield return null;
            }
            float finalX = craneTrolley != null ? craneTrolley.position.x : craneSpreader.position.x;
            float finalZ = craneTrolley != null ? craneTrolley.position.z : craneSpreader.position.z;
            craneSpreader.position = new Vector3(finalX, targetY, finalZ);
            UpdateCables();
        }

        private void SetMagnet(bool active)
        {
            if (electromagnet != null)
            {
                electromagnet.SetMagnetActive(active);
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
