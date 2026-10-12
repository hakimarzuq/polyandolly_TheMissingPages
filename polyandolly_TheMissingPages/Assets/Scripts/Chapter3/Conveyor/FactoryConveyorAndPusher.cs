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

        private Vector3 _pusherInitialPos;
        private Vector3 _pistonRodInitialPos;
        private Vector3 _pistonRodInitialScale;

        private void Awake()
        {
            if (pusherArm != null) _pusherInitialPos = pusherArm.localPosition;
            if (pistonRod != null)
            {
                _pistonRodInitialPos = pistonRod.localPosition;
                _pistonRodInitialScale = pistonRod.localScale;
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (paintingCraneDipping == null) paintingCraneDipping = FindAnyObjectByType<Chapter3.Painting.PaintingCraneDipping>();
        }

        public void ActivateConveyor(bool active)
        {
            isConveyorActive = active;
        }

        private void Update()
        {
            if (!isConveyorActive) return;

            // Gerakkan rumah di atas conveyor menyusuri jalur pengantaran menuju kolam cat
            if (houseOnConveyor != null && !_houseHandedToPlunge)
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
                            // Rumah tiba di ujung conveyor tepat di atas perosotan kolam cat: langsung nyempulung!
                            _houseHandedToPlunge = true;
                            if (paintingCraneDipping != null)
                            {
                                paintingCraneDipping.TriggerHousePlunge(houseOnConveyor.gameObject);
                            }
                            else
                            {
                                var pcd = FindAnyObjectByType<Chapter3.Painting.PaintingCraneDipping>();
                                if (pcd != null) pcd.TriggerHousePlunge(houseOnConveyor.gameObject);
                            }
                        }
                    }
                }
                else
                {
                    // Fallback gerak maju
                    houseOnConveyor.Translate(Vector3.forward * (conveyorSpeed * Time.deltaTime), Space.World);
                    if (houseOnConveyor.position.z >= 202f)
                    {
                        _houseHandedToPlunge = true;
                        if (paintingCraneDipping != null) paintingCraneDipping.TriggerHousePlunge(houseOnConveyor.gameObject);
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

                var cc = obj.GetComponent<CharacterController>();
                if (cc != null && cc.enabled)
                {
                    cc.Move(Vector3.forward * (conveyorSpeed * Time.deltaTime));
                }
                else
                {
                    obj.transform.Translate(Vector3.forward * (conveyorSpeed * Time.deltaTime), Space.World);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_objectsOnConveyor.Contains(other.gameObject))
            {
                _objectsOnConveyor.Add(other.gameObject);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_objectsOnConveyor.Contains(other.gameObject))
            {
                _objectsOnConveyor.Remove(other.gameObject);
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
            rodScale.x = Mathf.Max(0.1f, _pistonRodInitialScale.x + extension);
            pistonRod.localScale = rodScale;
        }

        private IEnumerator PusherRoutine(GameObject player)
        {
            _isPusherTriggered = true;

            if (warningBeaconLight != null)
            {
                warningBeaconLight.enabled = true;
                warningBeaconLight.color = new Color(1f, 0.45f, 0.1f);
                warningBeaconLight.intensity = 3.5f;
            }

            if (audioSource != null && pusherExtendSound != null)
            {
                audioSource.PlayOneShot(pusherExtendSound);
            }

            // 1. Lengan pendorong melesat cepat ke kanan (+X)
            if (pusherArm != null)
            {
                Vector3 targetLocalPos = _pusherInitialPos + Vector3.right * pushDistance;
                float elapsed = 0f;
                float dur = Mathf.Max(0.05f, pushDistance / pushSpeed);

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / dur);
                    pusherArm.localPosition = Vector3.Lerp(_pusherInitialPos, targetLocalPos, t);
                    UpdatePistonRod(pusherArm.localPosition.x);
                    yield return null;
                }
                pusherArm.localPosition = targetLocalPos;
                UpdatePistonRod(targetLocalPos.x);
            }

            // 2. Lontarkan pemain ke platform samping
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                    player.transform.position += new Vector3(8f, 1f, 0f);
                    cc.enabled = true;
                }
                else
                {
                    var rb = player.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.AddForce(new Vector3(pushForce, 5f, 0f), ForceMode.Impulse);
                    }
                    else
                    {
                        player.transform.position += new Vector3(8f, 1f, 0f);
                    }
                }

                Debug.Log($"[FactoryPusher] Player '{player.name}' TERPENTAL KELUAR DARI CONVEYOR KE AREA SAMPING!");
            }

            // Periksa juga jika ada player kedua di dekatnya
            var allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p != null && p != player && Vector3.Distance(p.transform.position, transform.position) < 8f)
                {
                    var cc2 = p.GetComponent<CharacterController>();
                    if (cc2 != null)
                    {
                        cc2.enabled = false;
                        p.transform.position += new Vector3(8f, 1f, 0f);
                        cc2.enabled = true;
                    }
                }
            }

            yield return new WaitForSeconds(0.8f);

            // 3. Tarik kembali lengan pendorong
            if (pusherArm != null)
            {
                float elapsed = 0f;
                float dur = 0.8f;
                Vector3 currentLocal = pusherArm.localPosition;

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / dur);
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
            }

            // Cooldown singkat sebelum siap mendeteksi dan melontarkan lagi
            yield return new WaitForSeconds(1.0f);
            _isPusherTriggered = false;
        }
    }
}
