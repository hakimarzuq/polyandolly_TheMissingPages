using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Pengendali Derek Gantry Raksasa Otomatis (Industrial Gantry Crane).
    /// - Meniru derek pelabuhan/pabrik kontainer (RMGC / Rail Mounted Gantry Crane) asli.
    /// - Menggunakan 4 tali kawat baja (steel wire cables) yang bergerak dinamis naik/turun.
    /// - Gerakan multi-axis halus: Gantry maju/mundur (Z), Trolley kiri/kanan (X), Spreader naik/turun (Y).
    /// - Tahap 1: Menurunkan jaring-jaring geometri dari langit-langit ke meja kerja & membuka minigame.
    /// - Tahap 2: Mengangkat atap prisma terlipat dan menumpuknya presisi di atas balok kubus.
    /// - Tahap 3: Mengangkat rumah lengkap ke atas conveyor belt & membuka gerbang pabrik (Blast Gate).
    /// </summary>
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

        [Header("Blast Gate")]
        [SerializeField] private Transform blastGateDoor;
        [SerializeField] private float blastGateOpenHeight = 5.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip craneMoveSound;
        [SerializeField] private AudioClip clawAttachSound;
        [SerializeField] private AudioClip gateOpenSound;

        [Header("Events")]
        public UnityEvent OnNetsDelivered;
        public UnityEvent OnRoofStacked;
        public UnityEvent OnHousePlacedOnConveyor;

        public bool IsBusy { get; private set; } = false;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (electromagnet == null && craneSpreader != null)
            {
                electromagnet = craneSpreader.GetComponentInChildren<ToyStoryElectromagnet>();
            }
        }

        private void OnEnable()
        {
            var actManager = FindAnyObjectByType<Factory.FactoryActivationManager>();
            if (actManager != null)
            {
                actManager.OnFactoryActivated.AddListener(DeliverNets);
            }

            NetFolding.NetFoldingMinigame.OnBothNetsFolded += HandleNetsFolded;
            HouseSocketManager.OnHouseFullyAssembled += HandleHouseAssembled;
        }

        private void OnDisable()
        {
            var actManager = FindAnyObjectByType<Factory.FactoryActivationManager>();
            if (actManager != null)
            {
                actManager.OnFactoryActivated.RemoveListener(DeliverNets);
            }

            NetFolding.NetFoldingMinigame.OnBothNetsFolded -= HandleNetsFolded;
            HouseSocketManager.OnHouseFullyAssembled -= HandleHouseAssembled;
        }

        private void LateUpdate()
        {
            UpdateCables();
        }

        /// <summary>
        /// Memperbarui 4 tali kawat baja setiap frame agar selalu terhubung presisi
        /// antara winch drum di troli dan 4 sudut spreader magnet tanpa ada celah atau terlepas.
        /// </summary>
        public void UpdateCables()
        {
            if (cableLines == null) return;

            for (int i = 0; i < cableLines.Length; i++)
            {
                if (cableLines[i] == null) continue;

                Vector3 topPos = (cableTopAnchors != null && i < cableTopAnchors.Length && cableTopAnchors[i] != null)
                    ? cableTopAnchors[i].position
                    : (craneTrolley != null ? craneTrolley.position : transform.position);

                Vector3 botPos = (cableBottomAnchors != null && i < cableBottomAnchors.Length && cableBottomAnchors[i] != null)
                    ? cableBottomAnchors[i].position
                    : (craneSpreader != null ? craneSpreader.position : transform.position);

                cableLines[i].positionCount = 2;
                cableLines[i].SetPosition(0, topPos);
                cableLines[i].SetPosition(1, botPos);
            }
        }

        // =========================================================================
        // TAHAP 1: Menurunkan Jaring-Jaring Geometri ke Meja Kerja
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

            if (netsContainer != null) netsContainer.SetActive(true);

            Vector3 tablePos = foldingTablePosition != null ? foldingTablePosition.position : new Vector3(0f, 0.4f, 10f);
            Vector3 netsStartPos = netsContainer != null ? netsContainer.transform.position : new Vector3(0f, 12f, 10f);

            // 1. Geser Gantry & Trolley ke posisi di atas rak jaring (Z=netsStartPos.z, X=netsStartPos.x)
            yield return StartCoroutine(MoveGantryZ(netsStartPos.z, 1.2f));
            yield return StartCoroutine(MoveTrolleyX(netsStartPos.x, 1.0f));

            // 2. Turunkan spreader magnet ke posisi jaring di langit-langit
            yield return StartCoroutine(MoveSpreaderY(netsStartPos.y + 0.6f, 1.8f));

            // 3. Kunci magnet (lampu hijau, suara magnet menyala)
            SetMagnet(true);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.4f);

            // Pasang jaring sebagai child dari spreader
            if (netsContainer != null && craneSpreader != null)
            {
                netsContainer.transform.SetParent(craneSpreader, true);
            }

            // 4. Angkat sedikit untuk clearance
            yield return StartCoroutine(MoveSpreaderY(netsStartPos.y + 1.5f, 0.8f));

            // 5. Pindahkan gantry & troli ke tepat di atas meja kerja (WorkTable)
            yield return StartCoroutine(MoveGantryZ(tablePos.z, 1.6f));
            yield return StartCoroutine(MoveTrolleyX(tablePos.x, 1.2f));

            // 6. Turunkan spreader dan jaring-jaring dengan mulus sampai mendarat di meja (Y=tablePos.y + 0.65f)
            float tableDockY = tablePos.y + 1.1f;
            yield return StartCoroutine(MoveSpreaderY(tableDockY, 2.2f));

            // 7. Lepaskan magnet di atas meja
            SetMagnet(false);
            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.3f);

            // Lepaskan parenting agar stabil di atas meja
            if (netsContainer != null)
            {
                Transform parentTarget = foldingTablePosition != null ? foldingTablePosition.parent : null;
                netsContainer.transform.SetParent(parentTarget, true);
                netsContainer.transform.position = new Vector3(tablePos.x, tablePos.y + 0.5f, tablePos.z);
            }

            // 8. Tarik spreader kawat kembali ke atas (ketinggian aman Y=7.5f)
            yield return StartCoroutine(MoveSpreaderY(7.5f, 1.5f));

            IsBusy = false;
            Debug.Log("[FactoryCrane] JARING-JARING GEOMETRI TELAH DITURUNKAN KE MEJA SECARA RAPI!");
            OnNetsDelivered?.Invoke();

            // Aktifkan minigame pelipatan di meja
            var minigame = FindAnyObjectByType<NetFolding.NetFoldingMinigame>(FindObjectsInactive.Include);
            if (minigame != null)
            {
                minigame.ActivateMinigame(true);
            }
        }

        // =========================================================================
        // TAHAP 2: Menumpuk Atap Prisma di atas Balok Kubus
        // =========================================================================
        private void HandleNetsFolded()
        {
            if (IsBusy) return;
            StartCoroutine(StackRoofRoutine());
        }

        private IEnumerator StackRoofRoutine()
        {
            IsBusy = true;
            yield return new WaitForSeconds(0.5f);
            PlaySound(craneMoveSound);

            if (prismRoofObject != null && cubeBaseObject != null)
            {
                Vector3 roofPos = prismRoofObject.position;
                Vector3 cubePos = cubeBaseObject.position;
                Vector3 targetStackPos = cubePos + Vector3.up * 2.0f; // Presisi di atas kubus

                // 1. Geser gantry & troli ke atas posisi Atap Prisma
                yield return StartCoroutine(MoveGantryZ(roofPos.z, 1.2f));
                yield return StartCoroutine(MoveTrolleyX(roofPos.x, 1.2f));

                // 2. Turunkan spreader magnet ke atap prisma
                yield return StartCoroutine(MoveSpreaderY(roofPos.y + 0.6f, 1.4f));

                // 3. Kunci magnet
                SetMagnet(true);
                PlaySound(clawAttachSound);
                yield return new WaitForSeconds(0.3f);

                // Parent prisma ke spreader
                if (craneSpreader != null)
                {
                    prismRoofObject.SetParent(craneSpreader, true);
                }

                // 4. Angkat atap prisma ke udara (Y=5.5f)
                yield return StartCoroutine(MoveSpreaderY(5.5f, 1.2f));

                // 5. Geser troli ke atas balok kubus
                yield return StartCoroutine(MoveTrolleyX(cubePos.x, 1.5f));
                yield return StartCoroutine(MoveGantryZ(cubePos.z, 1.2f));

                // 6. Turunkan atap prisma tepat di atas kubus
                yield return StartCoroutine(MoveSpreaderY(targetStackPos.y + 0.6f, 1.6f));

                // 7. Lepaskan magnet
                SetMagnet(false);
                PlaySound(clawAttachSound);
                yield return new WaitForSeconds(0.3f);

                // Gabungkan kedua bagian ke struktur rumah
                if (houseStructureObject != null)
                {
                    prismRoofObject.SetParent(houseStructureObject, true);
                    cubeBaseObject.SetParent(houseStructureObject, true);
                    prismRoofObject.position = targetStackPos;
                }

                // 8. Tarik spreader kembali ke ketinggian aman
                yield return StartCoroutine(MoveSpreaderY(7.5f, 1.5f));

                Debug.Log("[FactoryCrane] ATAP PRISMA BERHASIL DITUMPUK RAPI DI ATAS BALOK KUBUS!");
                OnRoofStacked?.Invoke();
            }

            IsBusy = false;
        }

        // =========================================================================
        // TAHAP 3: Mengangkat Rumah Lengkap ke Atas Conveyor & Buka Gerbang
        // =========================================================================
        private void HandleHouseAssembled()
        {
            if (IsBusy) return;
            StartCoroutine(MoveHouseToConveyorRoutine());
        }

        private IEnumerator MoveHouseToConveyorRoutine()
        {
            IsBusy = true;
            yield return new WaitForSeconds(0.6f);
            PlaySound(craneMoveSound);

            if (houseStructureObject != null)
            {
                Vector3 housePos = houseStructureObject.position;
                Vector3 conveyorPos = conveyorDropPosition != null 
                    ? conveyorDropPosition.position 
                    : new Vector3(0f, 0f, 27.5f);

                Vector3 targetConveyorDock = new Vector3(conveyorPos.x, 1.0f, conveyorPos.z);

                // 1. Posisikan crane di atas rumah yang sudah terpasang pintu/jendela
                yield return StartCoroutine(MoveGantryZ(housePos.z, 1.4f));
                yield return StartCoroutine(MoveTrolleyX(housePos.x, 1.2f));

                // 2. Turunkan spreader ke atas atap rumah
                yield return StartCoroutine(MoveSpreaderY(housePos.y + 3.2f, 1.6f));

                // 3. Kunci magnet
                SetMagnet(true);
                PlaySound(clawAttachSound);
                yield return new WaitForSeconds(0.4f);

                // Parent rumah ke spreader
                if (craneSpreader != null)
                {
                    houseStructureObject.SetParent(craneSpreader, true);
                }

                // 4. Angkat seluruh rumah tinggi ke udara (Y=6.5f) untuk clearance
                yield return StartCoroutine(MoveSpreaderY(6.5f, 1.6f));

                // 5. Geser gantry meluncur di rel Z menuju pintu masuk conveyor
                yield return StartCoroutine(MoveGantryZ(conveyorPos.z, 2.5f));
                yield return StartCoroutine(MoveTrolleyX(conveyorPos.x, 1.2f));

                // 6. Turunkan rumah perlahan ke atas lintasan conveyor
                yield return StartCoroutine(MoveSpreaderY(targetConveyorDock.y + 1.2f, 2.0f));

                // 7. Lepaskan magnet
                SetMagnet(false);
                PlaySound(clawAttachSound);
                yield return new WaitForSeconds(0.4f);

                if (conveyorDropPosition != null)
                {
                    houseStructureObject.SetParent(conveyorDropPosition.parent != null ? conveyorDropPosition.parent : null, true);
                }
                else
                {
                    houseStructureObject.SetParent(null, true);
                }
                houseStructureObject.position = targetConveyorDock;

                // 8. Angkat spreader kembali ke atas
                yield return StartCoroutine(MoveSpreaderY(8.0f, 1.5f));

                Debug.Log("[FactoryCrane] RUMAH LENGKAP TELAH BERHASIL DILETAKKAN DI ATAS CONVEYOR!");
                OnHousePlacedOnConveyor?.Invoke();

                // 9. Buka pintu gerbang pabrik (Blast Gate)
                yield return StartCoroutine(OpenBlastGateRoutine());
            }

            IsBusy = false;
        }

        private IEnumerator OpenBlastGateRoutine()
        {
            PlaySound(gateOpenSound);
            if (blastGateDoor != null)
            {
                Vector3 start = blastGateDoor.position;
                Vector3 end = start + Vector3.up * blastGateOpenHeight;
                float dur = 2.5f;
                float el = 0f;
                while (el < dur)
                {
                    el += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, el / dur);
                    blastGateDoor.position = Vector3.Lerp(start, end, t);
                    yield return null;
                }
                blastGateDoor.position = end;
                Debug.Log("[FactoryCrane] GERBANG BESAR PABRIK TERBUKA! CONVEYOR AKTIF.");
            }
        }

        // =========================================================================
        // HELPER ANIMASI MULTI-AXIS GANTRY / TROLLEY / SPREADER
        // =========================================================================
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
                yield return null;
            }
            craneGantry.position = new Vector3(start.x, start.y, targetZ);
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
                yield return null;
            }
            craneTrolley.position = new Vector3(targetX, start.y, start.z);
        }

        private IEnumerator MoveSpreaderY(float targetY, float duration)
        {
            if (craneSpreader == null) yield break;

            Vector3 start = craneSpreader.position;
            float el = 0f;
            while (el < duration)
            {
                el += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, el / duration);
                float newY = Mathf.Lerp(start.y, targetY, t);
                craneSpreader.position = new Vector3(start.x, newY, start.z);
                yield return null;
            }
            craneSpreader.position = new Vector3(start.x, targetY, start.z);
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
