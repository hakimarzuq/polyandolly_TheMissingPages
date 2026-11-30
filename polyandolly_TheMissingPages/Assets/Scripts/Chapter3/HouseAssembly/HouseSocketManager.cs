using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Pengelola soket pintu dan jendela pada struktur Balok (Beam) rumah.
    /// Mengoordinasikan 3 soket modular (HouseSocket): 1 pintu dan 2 jendela.
    /// Memverifikasi pemasangan lengkap oleh Olly sebelum Derek Gantry mengangkat rumah ke konveyor.
    /// </summary>
    public class HouseSocketManager : MonoBehaviour
    {
        [Header("Sockets (Transforms & HouseSocket Components)")]
        [SerializeField] private Transform socketWindow1;
        [SerializeField] private Transform socketWindow2;
        [SerializeField] private Transform socketDoor;

        [Header("Visibility Control")]
        [Tooltip("Jika true, soket disembunyikan sampai crane meletakkan atap prisma ke atas balok.")]
        [SerializeField] private bool showSocketsOnlyAfterRoofStacked = true;

        [Header("Events")]
        public UnityEvent OnHouseCompleted = new UnityEvent();

        public static event System.Action OnHouseFullyAssembled;

        public bool IsHouseComplete => _window1Snapped && _window2Snapped && _doorSnapped;
        public bool SocketsVisible => _socketsVisible;

        public Transform SocketDoor => socketDoor;
        public Transform SocketWindow1 => socketWindow1;
        public Transform SocketWindow2 => socketWindow2;

        public HouseSocket HouseSocketDoor => _doorSocketComp;
        public HouseSocket HouseSocketWindow1 => _win1SocketComp;
        public HouseSocket HouseSocketWindow2 => _win2SocketComp;

        private bool _window1Snapped = false;
        private bool _window2Snapped = false;
        private bool _doorSnapped = false;
        private bool _socketsVisible = false;

        private HouseSocket _doorSocketComp;
        private HouseSocket _win1SocketComp;
        private HouseSocket _win2SocketComp;

        private void Awake()
        {
            // Hapus BoxCollider raksasa pada root House_Structure jika ada agar tidak menghalangi
            // deteksi soket individual (BridgeSocket Chapter 1 style)
            var rootCol = GetComponent<BoxCollider>();
            if (rootCol != null)
            {
                Destroy(rootCol);
            }

            InitializeSockets();

            // Sembunyikan soket di awal game sampai atap prisma diletakkan oleh derek
            if (showSocketsOnlyAfterRoofStacked && !_socketsVisible)
            {
                SetSocketsActive(false);
            }
        }

        private void OnEnable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
            var crane = FindAnyObjectByType<FactoryCraneController>();
            if (crane != null)
            {
                crane.OnRoofStacked.RemoveListener(OnRoofStackedHandler);
                crane.OnRoofStacked.AddListener(OnRoofStackedHandler);
            }
        }

        private void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
            var crane = FindAnyObjectByType<FactoryCraneController>();
            if (crane != null)
            {
                crane.OnRoofStacked.RemoveListener(OnRoofStackedHandler);
            }
        }

        private void OnRoofStackedHandler()
        {
            EnsureAllSocketsVisible();
        }

        private void Start()
        {
            InitializeSockets();

            if (showSocketsOnlyAfterRoofStacked && !_socketsVisible)
            {
                SetSocketsActive(false);
            }
        }

        private void LateUpdate()
        {
            // Sebelum atap prisma dipasang oleh derek, soket belum aktif dan tidak perlu diposisikan
            if (showSocketsOnlyAfterRoofStacked && !_socketsVisible) return;

            // Selama rumah belum selesai dirakit (1 Pintu + 2 Jendela belum lengkap),
            // pastikan House_Structure selalu berada tepat di posisi Balok (Beam) di atas meja kerja (-2.80, 0.90, 10.00)
            // dan tidak pernah bergeser ke conveyor.
            if (!IsHouseComplete)
            {
                Vector3 targetTablePos = new Vector3(-2.80f, 0.90f, 10.00f);
                if (Vector3.Distance(transform.position, targetTablePos) > 0.01f)
                {
                    transform.position = targetTablePos;
                }
                if (Quaternion.Angle(transform.rotation, Quaternion.identity) > 0.1f)
                {
                    transform.rotation = Quaternion.identity;
                }
            }
        }

        public void SetSocketsActive(bool active)
        {
            _socketsVisible = active;
            if (socketDoor != null) socketDoor.gameObject.SetActive(active);
            if (socketWindow1 != null) socketWindow1.gameObject.SetActive(active);
            if (socketWindow2 != null) socketWindow2.gameObject.SetActive(active);
        }

        public void EnsureAllSocketsVisible()
        {
            _socketsVisible = true;
            gameObject.SetActive(true);
            InitializeSockets();
            SetSocketsActive(true);

            if (_doorSocketComp != null && !_doorSocketComp.IsFilled)
            {
                _doorSocketComp.gameObject.SetActive(true);
                _doorSocketComp.enabled = true;
                _doorSocketComp.EnsureVisualOutlineExists();
                if (_doorSocketComp.OutlineHighlight != null) _doorSocketComp.OutlineHighlight.SetActive(true);
            }
            if (_win1SocketComp != null && !_win1SocketComp.IsFilled)
            {
                _win1SocketComp.gameObject.SetActive(true);
                _win1SocketComp.enabled = true;
                _win1SocketComp.EnsureVisualOutlineExists();
                if (_win1SocketComp.OutlineHighlight != null) _win1SocketComp.OutlineHighlight.SetActive(true);
            }
            if (_win2SocketComp != null && !_win2SocketComp.IsFilled)
            {
                _win2SocketComp.gameObject.SetActive(true);
                _win2SocketComp.enabled = true;
                _win2SocketComp.EnsureVisualOutlineExists();
                if (_win2SocketComp.OutlineHighlight != null) _win2SocketComp.OutlineHighlight.SetActive(true);
            }

            Debug.Log("<color=cyan>[HouseSocketManager]</color> Atap prisma telah terpasang! Ketiga soket merah (Pintu & Jendela) kini aktif dan terlihat di dinding balok.");
        }

        public void SetSockets(Transform door, Transform win1, Transform win2)
        {
            socketDoor = door;
            socketWindow1 = win1;
            socketWindow2 = win2;
            InitializeSockets();
        }

        private void InitializeSockets()
        {
            if (socketDoor != null && _doorSocketComp == null)
            {
                _doorSocketComp = socketDoor.GetComponent<HouseSocket>();
                if (_doorSocketComp == null) _doorSocketComp = socketDoor.gameObject.AddComponent<HouseSocket>();
                _doorSocketComp.enabled = true;
                _doorSocketComp.ExpectedPartType = HousePartType.Door;
                if (_doorSocketComp.OnSocketFilled == null) _doorSocketComp.OnSocketFilled = new UnityEvent<HouseSocket>();
                _doorSocketComp.OnSocketFilled.RemoveListener(OnDoorSocketFilled);
                _doorSocketComp.OnSocketFilled.AddListener(OnDoorSocketFilled);
                _doorSocketComp.EnsureVisualOutlineExists();
            }

            if (socketWindow1 != null && _win1SocketComp == null)
            {
                _win1SocketComp = socketWindow1.GetComponent<HouseSocket>();
                if (_win1SocketComp == null) _win1SocketComp = socketWindow1.gameObject.AddComponent<HouseSocket>();
                _win1SocketComp.enabled = true;
                _win1SocketComp.ExpectedPartType = HousePartType.Window;
                if (_win1SocketComp.OnSocketFilled == null) _win1SocketComp.OnSocketFilled = new UnityEvent<HouseSocket>();
                _win1SocketComp.OnSocketFilled.RemoveListener(OnWindow1SocketFilled);
                _win1SocketComp.OnSocketFilled.AddListener(OnWindow1SocketFilled);
                _win1SocketComp.EnsureVisualOutlineExists();
            }

            if (socketWindow2 != null && _win2SocketComp == null)
            {
                _win2SocketComp = socketWindow2.GetComponent<HouseSocket>();
                if (_win2SocketComp == null) _win2SocketComp = socketWindow2.gameObject.AddComponent<HouseSocket>();
                _win2SocketComp.enabled = true;
                _win2SocketComp.ExpectedPartType = HousePartType.Window;
                if (_win2SocketComp.OnSocketFilled == null) _win2SocketComp.OnSocketFilled = new UnityEvent<HouseSocket>();
                _win2SocketComp.OnSocketFilled.RemoveListener(OnWindow2SocketFilled);
                _win2SocketComp.OnSocketFilled.AddListener(OnWindow2SocketFilled);
                _win2SocketComp.EnsureVisualOutlineExists();
            }
        }

        private void OnDoorSocketFilled(HouseSocket socket)
        {
            _doorSnapped = true;
            Debug.Log("<color=green>[HouseSocketManager]</color> Pintu berhasil dipasang ke soket balok (Beam)!");
            CheckCompletion();
        }

        private void OnWindow1SocketFilled(HouseSocket socket)
        {
            _window1Snapped = true;
            Debug.Log("<color=green>[HouseSocketManager]</color> Jendela 1 berhasil dipasang ke soket balok (Beam)!");
            CheckCompletion();
        }

        private void OnWindow2SocketFilled(HouseSocket socket)
        {
            _window2Snapped = true;
            Debug.Log("<color=green>[HouseSocketManager]</color> Jendela 2 berhasil dipasang ke soket balok (Beam)!");
            CheckCompletion();
        }

        private void OnTriggerEnter(Collider other)
        {
            // Jangan auto-snap saat Olly sedang memegang bagian rumah dengan telekinesis,
            // agar pemain bisa melihat prompt [RB] SNAP dan menekan tombol konfirmasi seperti Chapter 1 BridgeSocket.
            var telekinesis = PolyAndOlly.Player.OllyTelekinesis.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            if (telekinesis != null && telekinesis.IsHoldingObject)
            {
                return;
            }

            var part = other.GetComponent<HousePart>() ?? other.GetComponentInParent<HousePart>();
            if (part != null && !part.IsSnapped)
            {
                HandlePartSnap(part);
            }
        }

        public void DevSnapPart(HousePart part)
        {
            if (!_socketsVisible) EnsureAllSocketsVisible();
            if (part != null && !part.IsSnapped)
            {
                HandlePartSnap(part);
            }
        }

        public void DevCompleteHouse()
        {
            if (!_socketsVisible) EnsureAllSocketsVisible();
            var parts = Object.FindObjectsByType<HousePart>(FindObjectsInactive.Include);
            foreach (var p in parts)
            {
                if (p != null && !p.IsSnapped)
                {
                    HandlePartSnap(p);
                }
            }

            // Failsafe in case parts are not found in scene
            if (!_doorSnapped) _doorSnapped = true;
            if (!_window1Snapped) _window1Snapped = true;
            if (!_window2Snapped) _window2Snapped = true;

            CheckCompletion();
        }

        private void HandlePartSnap(HousePart part)
        {
            if (part == null || part.IsSnapped) return;

            InitializeSockets();

            if (part.PartType == HousePartType.Door)
            {
                if (!_doorSnapped && socketDoor != null)
                {
                    _doorSnapped = true;
                    if (_doorSocketComp != null && !_doorSocketComp.IsFilled)
                    {
                        _doorSocketComp.ForceSnapPart(part);
                    }
                    else
                    {
                        part.SnapToSocket(socketDoor);
                        CheckCompletion();
                    }
                    Debug.Log("<color=green>[HouseSocketManager]</color> Pintu berhasil dipasang ke rumah!");
                }
            }
            else if (part.PartType == HousePartType.Window)
            {
                if (!_window1Snapped && socketWindow1 != null)
                {
                    _window1Snapped = true;
                    if (_win1SocketComp != null && !_win1SocketComp.IsFilled)
                    {
                        _win1SocketComp.ForceSnapPart(part);
                    }
                    else
                    {
                        part.SnapToSocket(socketWindow1);
                        CheckCompletion();
                    }
                    Debug.Log("<color=green>[HouseSocketManager]</color> Jendela 1 berhasil dipasang ke rumah!");
                }
                else if (!_window2Snapped && socketWindow2 != null)
                {
                    _window2Snapped = true;
                    if (_win2SocketComp != null && !_win2SocketComp.IsFilled)
                    {
                        _win2SocketComp.ForceSnapPart(part);
                    }
                    else
                    {
                        part.SnapToSocket(socketWindow2);
                        CheckCompletion();
                    }
                    Debug.Log("<color=green>[HouseSocketManager]</color> Jendela 2 berhasil dipasang ke rumah!");
                }
            }
        }

        private void CheckCompletion()
        {
            if (IsHouseComplete)
            {
                Debug.Log("<color=cyan>[HouseSocketManager]</color> RUMAH LENGKAP DENGAN 2 JENDELA DAN 1 PINTU! SIAP DIPINDAHKAN KE CONVEYOR OLEH CRANE.");
                OnHouseCompleted?.Invoke();
                OnHouseFullyAssembled?.Invoke();
            }
        }
    }
}
