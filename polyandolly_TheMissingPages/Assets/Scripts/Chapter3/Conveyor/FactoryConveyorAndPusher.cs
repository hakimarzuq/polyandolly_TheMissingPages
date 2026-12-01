using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.Conveyor
{
    /// <summary>
    /// Mengatur conveyor panjang dan lengan pendorong mekanik (Player Ejector Pusher).
    /// - Menggerakkan objek & rumah maju menyusuri conveyor belt.
    /// - Melontarkan pemain ke samping (Side Room / Next Area) saat melewati titik pendorong.
    /// </summary>
    public class FactoryConveyorAndPusher : MonoBehaviour
    {
        [Header("Conveyor Settings")]
        [SerializeField] private float conveyorSpeed = 4.5f;
        [SerializeField] private bool isConveyorActive = false;
        [SerializeField] private Transform houseOnConveyor;

        [Header("Pusher Mechanism")]
        [SerializeField] private Transform pusherArm;
        [SerializeField] private Transform pistonRod;
        [SerializeField] private Light warningBeaconLight;
        [SerializeField] private float pushDistance = 7f;
        [SerializeField] private float pushSpeed = 18f;
        [SerializeField] private float pushForce = 15f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pusherExtendSound;

        public bool IsConveyorActive => isConveyorActive;
        public float ConveyorSpeed => conveyorSpeed;

        private readonly List<GameObject> _objectsOnConveyor = new List<GameObject>();
        private bool _isPusherTriggered = false;
        [Header("House Delivery Path")]
        [SerializeField] private Chapter3.Painting.PaintingCraneDipping paintingCraneDipping;
        [SerializeField] private List<Vector3> deliveryPath = new List<Vector3>();

        private int _currentPathIndex = 0;
        private bool _houseHandedToPlunge = false;
        private bool _isHousePlacedOnConveyor = false;

        private Vector3 _pusherInitialPos;
        private Vector3 _pistonRodInitialPos;
        private Vector3 _pistonRodInitialScale;

        private void Awake()
        {
            // Pastikan conveyor tidak langsung menarik House_Structure dari meja kerja saat PlayMode baru dimulai
            _isHousePlacedOnConveyor = false;
            _currentPathIndex = 0;
            _houseHandedToPlunge = false;
            isConveyorActive = false;

            if (pusherArm != null)
            {
                _pusherInitialPos = pusherArm.localPosition;

                // Pastikan pusher arm memiliki Rigidbody kinematik dan BoxCollider solid
                var armRb = pusherArm.GetComponent<Rigidbody>();
                if (armRb == null) armRb = pusherArm.gameObject.AddComponent<Rigidbody>();
                armRb.isKinematic = true;
                armRb.interpolation = RigidbodyInterpolation.Interpolate;

                var armCol = pusherArm.GetComponent<BoxCollider>();
                if (armCol == null) armCol = pusherArm.gameObject.AddComponent<BoxCollider>();
                armCol.isTrigger = false;
            }
            if (pistonRod != null)
            {
                _pistonRodInitialPos = pistonRod.localPosition;
                _pistonRodInitialScale = pistonRod.localScale;

                var rodCol = pistonRod.GetComponent<BoxCollider>();
                if (rodCol == null) rodCol = pistonRod.gameObject.AddComponent<BoxCollider>();
                rodCol.isTrigger = false;
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (paintingCraneDipping == null) paintingCraneDipping = FindAnyObjectByType<Chapter3.Painting.PaintingCraneDipping>();
        }

        public void ActivateConveyor(bool active)
        {
            isConveyorActive = active;
            if (active && houseOnConveyor != null && houseOnConveyor.position.z >= 20f)
            {
                _isHousePlacedOnConveyor = true;
            }
        }

        /// <summary>
        /// Dipanggil oleh FactoryCraneController saat rumah yang sudah dirakit lengkap (balok + atap + pintu + 2 jendela)
        /// diletakkan ke atas titik drop conveyor.
        /// </summary>
        public void PlaceHouseOnConveyor(Transform house)
        {
            if (house != null)
            {
                houseOnConveyor = house;
            }
            _currentPathIndex = 0;
            _houseHandedToPlunge = false;
            _isHousePlacedOnConveyor = true;
            isConveyorActive = true;
        }

        private void Update()
        {
            if (!isConveyorActive) return;

            // Gerakkan rumah di atas conveyor menyusuri jalur pengantaran menuju kolam cat
            // HANYA jika rumah sudah benar-benar diletakkan di conveyor (Z >= 20m atau PlaceHouseOnConveyor dipanggil)
            if (_isHousePlacedOnConveyor && houseOnConveyor != null && !_houseHandedToPlunge)
            {
                if (deliveryPath != null && deliveryPath.Count > 0 && _currentPathIndex < deliveryPath.Count)
                {
                    Vector3 targetWp = deliveryPath[_currentPathIndex];
                    float step = conveyorSpeed * Time.deltaTime;
                    houseOnConveyor.position = Vector3.MoveTowards(houseOnConveyor.position, targetWp, step);

                    Vector3 dir = (targetWp - houseOnConveyor.position);
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        houseOnConveyor.rotation = Quaternion.Slerp(houseOnConveyor.rotation, Quaternion.LookRotation(dir.normalized), 5f * Time.deltaTime);
                    }

                    if (Vector3.Distance(houseOnConveyor.position, targetWp) < 0.4f)
                    {
                        _currentPathIndex++;
                        if (_currentPathIndex >= deliveryPath.Count)
                        {
                            // Rumah tiba di bibir ujung conveyor lurus: berhenti rapi dan tunggu derek mengambilnya!
                            _houseHandedToPlunge = true;
                            houseOnConveyor.position = targetWp;
                            houseOnConveyor.rotation = Quaternion.identity;
                            isConveyorActive = false; // Matikan conveyor saat rumah sudah di bibir ujung

                            if (paintingCraneDipping != null)
                            {
                                paintingCraneDipping.NotifyHouseArrivedAtConveyorLip(houseOnConveyor.gameObject);
                            }
                            else
                            {
                                var pcd = FindAnyObjectByType<Chapter3.Painting.PaintingCraneDipping>();
                                if (pcd != null) pcd.NotifyHouseArrivedAtConveyorLip(houseOnConveyor.gameObject);
                            }
                        }
                    }
                }
                else
                {
                    // Fallback gerak maju
                    houseOnConveyor.Translate(Vector3.forward * (conveyorSpeed * Time.deltaTime), Space.World);
                    if (houseOnConveyor.position.z >= 134.5f)
                    {
                        _houseHandedToPlunge = true;
                        houseOnConveyor.position = new Vector3(houseOnConveyor.position.x, houseOnConveyor.position.y, 134.5f);
                        houseOnConveyor.rotation = Quaternion.identity;
                        isConveyorActive = false;

                        if (paintingCraneDipping != null)
                        {
                            paintingCraneDipping.NotifyHouseArrivedAtConveyorLip(houseOnConveyor.gameObject);
                        }
                        else
                        {
                            var pcd = FindAnyObjectByType<Chapter3.Painting.PaintingCraneDipping>();
                            if (pcd != null) pcd.NotifyHouseArrivedAtConveyorLip(houseOnConveyor.gameObject);
                        }
                    }
                }
            }

            // Gerakkan objek/pemain yang sedang di atas conveyor
            for (int i = _objectsOnConveyor.Count - 1; i >= 0; i--)
            {
                var obj = _objectsOnConveyor[i];
                if (obj == null)
                {
                    _objectsOnConveyor.RemoveAt(i);
                    continue;
                }

                // JANGAN PERNAH menggerakkan bagian pendorong atau mesin pabrik
                if (obj == pusherArm?.gameObject || 
                    obj == pistonRod?.gameObject || 
                    obj.transform.IsChildOf(transform) || 
                    obj.name.StartsWith("Pusher_") || 
                    obj.name.StartsWith("Hazard_") || 
                    obj.name.StartsWith("Conveyor_") || 
                    obj.name.StartsWith("Chute_") || 
                    obj.name.StartsWith("Arch_"))
                {
                    _objectsOnConveyor.RemoveAt(i);
                    continue;
                }

                var rb = obj.GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.MovePosition(rb.position + Vector3.forward * (conveyorSpeed * Time.deltaTime));
                }
                else
                {
                    var cc = obj.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                    {
                        cc.Move(Vector3.forward * (conveyorSpeed * Time.deltaTime));
                    }
                    else if (rb == null || !rb.isKinematic)
                    {
                        obj.transform.Translate(Vector3.forward * (conveyorSpeed * Time.deltaTime), Space.World);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            // Pastikan pusher arm dan piston rod selalu stay di tempatnya (tidak tergeser oleh conveyor)
            if (pusherArm != null)
            {
                if (!_isPusherTriggered)
                {
                    pusherArm.localPosition = _pusherInitialPos;
                    if (pistonRod != null)
                    {
                        pistonRod.localPosition = _pistonRodInitialPos;
                        pistonRod.localScale = _pistonRodInitialScale;
                    }
                }
                else
                {
                    // Saat sedang melontar, kunci posisi Y dan Z agar murni bergerak di sumbu X lokal
                    Vector3 currentArm = pusherArm.localPosition;
                    if (Mathf.Abs(currentArm.y - _pusherInitialPos.y) > 0.0001f || Mathf.Abs(currentArm.z - _pusherInitialPos.z) > 0.0001f)
                    {
                        pusherArm.localPosition = new Vector3(currentArm.x, _pusherInitialPos.y, _pusherInitialPos.z);
                    }
                    if (pistonRod != null)
                    {
                        Vector3 currentRod = pistonRod.localPosition;
                        if (Mathf.Abs(currentRod.y - _pistonRodInitialPos.y) > 0.0001f || Mathf.Abs(currentRod.z - _pistonRodInitialPos.z) > 0.0001f)
                        {
                            pistonRod.localPosition = new Vector3(currentRod.x, _pistonRodInitialPos.y, _pistonRodInitialPos.z);
                        }
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;

            // Abaikan bagian dari mesin pendorong atau conveyor itu sendiri
            if (target == gameObject || 
                target == pusherArm?.gameObject || 
                target == pistonRod?.gameObject ||
                target.transform.IsChildOf(transform) ||
                target.name.StartsWith("Pusher_") ||
                target.name.StartsWith("Hazard_") ||
                target.name.StartsWith("Conveyor_") ||
                target.name.StartsWith("Chute_") ||
                target.name.StartsWith("Arch_"))
            {
                return;
            }

            if (!_objectsOnConveyor.Contains(target))
            {
                _objectsOnConveyor.Add(target);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            if (_objectsOnConveyor.Contains(target))
            {
                _objectsOnConveyor.Remove(target);
            }
        }

        /// <summary>
        /// Dipanggil oleh trigger di depan lengan pendorong saat pemain lewat.
        /// </summary>
        public void TriggerPusher(GameObject player)
        {
            if (_isPusherTriggered) return;
            StartCoroutine(PusherRoutine(player));
        }

        private void UpdatePistonRod(float currentX)
        {
            if (pistonRod == null || pusherArm == null) return;
            float extension = currentX - _pusherInitialPos.x;

            Vector3 rodPos = _pistonRodInitialPos;
            rodPos.x = _pistonRodInitialPos.x + (extension * 0.5f);
            pistonRod.localPosition = rodPos;

            Vector3 rodScale = _pistonRodInitialScale;
            // Piston rod berbentuk tabung silinder (Cylinder): skala panjangnya adalah sumbu Y (scale.y)
            rodScale.y = Mathf.Max(0.05f, _pistonRodInitialScale.y + (extension * 0.5f));
            pistonRod.localScale = rodScale;
        }

        private IEnumerator PusherRoutine(GameObject player)
        {
            _isPusherTriggered = true;

            // FASE 1: ANTISIPASI & PERINGATAN (0.20 detik)
            // Lampu strobo berkedip cepat intens, lengan pendorong sedikit ditarik mundur (cocking/wind-up)
            if (warningBeaconLight != null)
            {
                warningBeaconLight.enabled = true;
                warningBeaconLight.color = new Color(1f, 0.15f, 0.05f);
                warningBeaconLight.intensity = 8.0f;
            }

            if (audioSource != null && pusherExtendSound != null)
            {
                audioSource.PlayOneShot(pusherExtendSound);
            }

            if (pusherArm != null)
            {
                Vector3 windupPos = _pusherInitialPos + Vector3.left * 0.25f;
                float windupElapsed = 0f;
                float windupDur = 0.16f;
                while (windupElapsed < windupDur)
                {
                    windupElapsed += Time.deltaTime;
                    float t = windupElapsed / windupDur;
                    pusherArm.localPosition = Vector3.Lerp(_pusherInitialPos, windupPos, t);
                    UpdatePistonRod(pusherArm.localPosition.x);
                    yield return null;
                }
            }

            yield return new WaitForSeconds(0.04f);

            // FASE 2: HANTAMAN HIDROLIK CEPAT (0.07 detik)
            // Lengan pendorong melesat cepat seperti pukulan palu hidrolik (35 m/s)
            if (pusherArm != null)
            {
                Vector3 targetLocalPos = _pusherInitialPos + Vector3.right * pushDistance;
                float slamElapsed = 0f;
                float slamDur = 0.07f;

                while (slamElapsed < slamDur)
                {
                    slamElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(slamElapsed / slamDur);
                    pusherArm.localPosition = Vector3.Lerp(_pusherInitialPos, targetLocalPos, t);
                    UpdatePistonRod(pusherArm.localPosition.x);
                    yield return null;
                }
                pusherArm.localPosition = targetLocalPos;
                UpdatePistonRod(targetLocalPos.x);
            }

            // FASE 3: PELONTARAN FISIKA BALISTIK PEMAIN KE PLATFORM SAMPING
            // Melontarkan pemain secara berbobot dan natural melintasi jembatan peluncur ke SideRoom_Landing_Platform
            Vector3 targetP1 = new Vector3(13.0f, 0.25f, 75.0f);
            Vector3 targetP2 = new Vector3(15.5f, 0.25f, 75.0f);

            var checkpoint = GameObject.Find("Checkpoint_1_SideRoom")?.GetComponent<Chapter1.Common.SimpleCheckpoint>();
            if (checkpoint != null)
            {
                checkpoint.Activate();
            }

            if (player != null)
            {
                bool isP2 = player.name.ToLower().Contains("olly") || (player.CompareTag("Player") && player.name.Contains("2"));
                Vector3 dest = isP2 ? targetP2 : targetP1;
                StartCoroutine(BallisticEjectionRoutine(player, dest));
                Debug.Log($"[FactoryPusher] Pukulan hidrolik melontarkan '{player.name}' ke {dest}!");
            }

            // Cek pemain kedua di sekitar pendorong
            var allPlayers = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var ctrl = allPlayers[i];
                if (ctrl == null) continue;
                var p = ctrl.gameObject;
                if (p != player && (p.transform.position - new Vector3(0f, 1f, 75f)).sqrMagnitude < 64f)
                {
                    bool isP2 = p.name.ToLower().Contains("olly") || (p.CompareTag("Player") && p.name.Contains("2"));
                    Vector3 dest = isP2 ? targetP2 : targetP1;
                    StartCoroutine(BallisticEjectionRoutine(p, dest));
                    Debug.Log($"[FactoryPusher] Pemain kedua '{p.name}' turut terdorong ke {dest}!");
                }
            }

            // Tahan di ujung ekstensi selama 0.18 detik (Impact follow-through)
            yield return new WaitForSeconds(0.18f);

            // FASE 4: PENARIKAN KEMBALI SECARA HIDROLIK REDAM (0.45 detik)
            if (pusherArm != null)
            {
                float retractElapsed = 0f;
                float retractDur = 0.45f;
                Vector3 currentLocal = pusherArm.localPosition;

                while (retractElapsed < retractDur)
                {
                    retractElapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, retractElapsed / retractDur);
                    pusherArm.localPosition = Vector3.Lerp(currentLocal, _pusherInitialPos, t);
                    UpdatePistonRod(pusherArm.localPosition.x);
                    yield return null;
                }
                pusherArm.localPosition = _pusherInitialPos;
                UpdatePistonRod(_pusherInitialPos.x);
            }

            if (warningBeaconLight != null)
            {
                warningBeaconLight.intensity = 1.0f;
                warningBeaconLight.color = new Color(1f, 0.6f, 0.1f);
            }

            yield return new WaitForSeconds(0.8f);
            _isPusherTriggered = false;
        }

        /// <summary>
        /// Pelontaran balistik fisika berbobot: meluncurkan karakter melintasi jembatan peluncur
        /// dengan lintasan lengkung dinamis, mendarat mantap di atas platform samping.
        /// Mengunci kontrol pemain sementara dan memicu animasi jump agar visual gerakan sangat natural.
        /// </summary>
        private IEnumerator BallisticEjectionRoutine(GameObject p, Vector3 targetWorldPos)
        {
            if (p == null) yield break;

            var rb = p.GetComponent<Rigidbody>();
            var cc = p.GetComponent<CharacterController>();
            var bpc = p.GetComponent<PolyAndOlly.Player.BasePlayerController>();
            var anim = p.GetComponent<Animator>();

            if (bpc != null)
            {
                bpc.IsMovementLocked = true;
            }

            if (anim != null)
            {
                try { anim.SetTrigger("Jump"); } catch { }
                try { anim.SetBool("IsGrounded", false); } catch { }
            }

            if (cc != null && cc.enabled)
            {
                cc.enabled = false;
            }

            Vector3 startPos = p.transform.position;
            float totalDuration = 0.65f;
            float elapsed = 0f;

            bool wasKinematic = false;
            if (rb != null)
            {
                wasKinematic = rb.isKinematic;
                rb.isKinematic = true; // Kinematic selama terbang di udara agar trajektori mulus tanpa interferensi tabrakan lantai
            }

            while (elapsed < totalDuration)
            {
                if (p == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / totalDuration);

                // Kurva percepatan balistik natural
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                Vector3 pos = Vector3.Lerp(startPos, targetWorldPos, smoothT);

                // Tambahkan lengkungan lompatan ke atas (+Y) parabolic
                float jumpArc = Mathf.Sin(t * Mathf.PI) * 2.8f;
                pos.y += jumpArc;

                // Terapkan posisi secara dinamis ke transform dan rigidbody
                p.transform.position = pos;
                if (rb != null)
                {
                    rb.position = pos;
                }

                yield return null;
            }

            // Pendaratan mantap di atas platform samping
            if (p != null)
            {
                p.transform.position = targetWorldPos;
                if (rb != null)
                {
                    rb.position = targetWorldPos;
                    rb.isKinematic = wasKinematic;
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = new Vector3(0.5f, 0f, 0f);
#else
                    rb.velocity = new Vector3(0.5f, 0f, 0f);
#endif
                }

                if (cc != null && !cc.enabled)
                {
                    cc.enabled = true;
                }

                if (bpc != null)
                {
                    bpc.IsMovementLocked = false;
                }

                if (anim != null)
                {
                    try { anim.SetBool("IsGrounded", true); } catch { }
                }

                var checkpoint = GameObject.Find("Checkpoint_1_SideRoom")?.GetComponent<Chapter1.Common.SimpleCheckpoint>();
                if (checkpoint != null)
                {
                    checkpoint.Activate();
                }
            }
        }
    }
}
