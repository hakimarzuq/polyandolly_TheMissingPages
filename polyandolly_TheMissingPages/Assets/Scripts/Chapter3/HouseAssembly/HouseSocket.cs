using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Soket modular pada struktur Balok (Beam) rumah untuk menempelkan pintu atau jendela.
    /// Mengadopsi arsitektur BridgeSocket dari Chapter 1 secara penuh:
    /// - Deteksi proximity akurat saat Olly membawa bagian rumah (HousePart) dengan telekinesis.
    /// - BoxCollider trigger pada soket untuk deteksi fisik dan gizmo seleksi.
    /// - Menampilkan visual outline & bingkai 3D serta hologram slot penempatan yang mencolok di dinding samping balok.
    /// - Menampilkan label nama permanen [ TEMPAT PINTU ] / [ TEMPAT JENDELA ] agar terlihat jelas dari jauh.
    /// - Menampilkan floating billboard prompt badge dan OnGUI 2D HUD badge [RB] SNAP / [E] SNAP saat part berada dalam jangkauan (Chapter 1 standard).
    /// - Konfirmasi penempelan via tombol [RB] / [E] / [Enter] dengan animasi lerp halus ke snap point.
    /// - Melepaskan objek dari telekinesis Olly dengan cooldown anti-regrab.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class HouseSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [Tooltip("Jenis bagian rumah yang harus dipasang ke soket ini (Door atau Window).")]
        [SerializeField] private HousePartType expectedPartType = HousePartType.Door;

        [Tooltip("Titik penempatan tepat bagian rumah saat terpasang (defaults to transform ini).")]
        [SerializeField] private Transform snapPoint;

        [Header("Visual & Audio Feedback")]
        [Tooltip("Outline atau bingkai penanda slot di dinding balok rumah.")]
        [SerializeField] private GameObject outlineHighlight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;

        [Header("Floating Prompt UI")]
        [Tooltip("Offset ketinggian UI prompt di atas socket.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.9f, 0f);

        [Header("Detection Range")]
        [Tooltip("Jarak deteksi horizontal maksimum saat membawa bagian rumah (meter).")]
        [SerializeField] private float horizontalDetectionRadius = 1.15f;

        [Tooltip("Jarak deteksi vertikal maksimum saat membawa bagian rumah (meter).")]
        [SerializeField] private float verticalDetectionRange = 3.0f;

        [Header("Events")]
        public UnityEvent<HouseSocket> OnSocketFilled = new UnityEvent<HouseSocket>();
        public UnityEvent<HouseSocket> OnSocketUnfilled = new UnityEvent<HouseSocket>();

        public HousePartType ExpectedPartType
        {
            get => expectedPartType;
            set => expectedPartType = value;
        }

        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;
        public bool IsFilled { get; private set; }
        public bool IsReadyToSnap { get; private set; }
        public HousePart CurrentPart { get; private set; }
        public GameObject OutlineHighlight => outlineHighlight;

        private HousePart _candidatePart;
        private GameObject _worldPromptObj;
        private GameObject _titleLabelObj;
        private MeshRenderer _slotHologramRenderer;
        private bool _hasExitedSinceDetach = true;
        private MaterialPropertyBlock _holoMpb;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");

        private void OnEnable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
        }

        private void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
        }

        private void Awake()
        {
            if (snapPoint == null)
            {
                snapPoint = transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0.5f;
            }

            EnsureTriggerColliderExists();
            EnsureVisualOutlineExists();
            CreateWorldPromptBadge();
        }

        /// <summary>
        /// Memastikan soket memiliki Trigger Collider (BoxCollider) agar kompatibel dengan sistem deteksi Chapter 1.
        /// </summary>
        public void EnsureTriggerColliderExists()
        {
            var col = GetComponent<BoxCollider>();
            if (col == null)
            {
                var existingCol = GetComponent<Collider>();
                if (existingCol != null)
                {
                    if (Application.isPlaying) Destroy(existingCol);
                    else DestroyImmediate(existingCol);
                }
                col = gameObject.AddComponent<BoxCollider>();
            }
            col.isTrigger = true;
            if (expectedPartType == HousePartType.Door)
            {
                col.size = new Vector3(1.4f, 1.6f, 2.0f);
                col.center = new Vector3(0f, 0f, 0.6f);
            }
            else
            {
                col.size = new Vector3(1.2f, 1.2f, 2.0f);
                col.center = new Vector3(0f, 0f, 0.6f);
            }
        }

        /// <summary>
        /// Membuat visual outline/frame serta zona merah semi-transparan (SnapVisualizer_Red)
        /// yang mencolok pada dinding balok (Beam), mengadopsi standar Chapter 1 secara presisi:
        /// 1. Zona Merah Semi-Transparan 3D (SnapVisualizer_Red) dengan Mat_SnapZone_RedTransparent.mat.
        /// 2. Bingkai 3D (Frame Border) dengan trim arsitektural.
        /// 3. Label teks 3D [ TEMPAT PINTU ] / [ TEMPAT JENDELA ] yang selalu menghadap kamera pemain.
        /// </summary>
        public void EnsureVisualOutlineExists(bool forceRebuild = false)
        {
            Transform existing = transform.Find("Visual_Socket_Outline");
            if (existing != null)
            {
                if (!forceRebuild && existing.Find("SnapVisualizer_Red") != null)
                {
                    outlineHighlight = existing.gameObject;
                    CacheInternalVisualReferences();
                    return;
                }

                DestroyImmediate(existing.gameObject);
                outlineHighlight = null;
            }

            GameObject outlineObj = new GameObject("Visual_Socket_Outline");
            outlineObj.transform.SetParent(transform, false);
            outlineObj.transform.localPosition = Vector3.zero;
            outlineObj.transform.localRotation = Quaternion.identity;

            Material frameMat = CreateOrGetFrameMaterial();
            Material snapMat = CreateOrGetSnapMaterial(expectedPartType);

            // 1. Chapter 1 Visualizer: Kotak Merah Semi-Transparan (SnapVisualizer_Red)
            // Ditempatkan sedikit menonjol (Z = +0.04m lokal) agar keluar dari permukaan dinding balok
            GameObject redBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            redBox.name = "SnapVisualizer_Red";
            redBox.transform.SetParent(outlineObj.transform, false);
            redBox.transform.localRotation = Quaternion.identity;

            if (expectedPartType == HousePartType.Door)
            {
                redBox.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                redBox.transform.localScale = new Vector3(0.72f, 1.22f, 0.08f);
            }
            else
            {
                redBox.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                redBox.transform.localScale = new Vector3(0.62f, 0.62f, 0.08f);
            }

            var col = redBox.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            _slotHologramRenderer = redBox.GetComponent<MeshRenderer>();
            if (_slotHologramRenderer != null && snapMat != null)
            {
                _slotHologramRenderer.sharedMaterial = snapMat;
                _slotHologramRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _slotHologramRenderer.receiveShadows = false;
            }

            // 2. Buat Frame Border 3D di sekeliling soket
            GameObject frameGroup = new GameObject("Frame_Border");
            frameGroup.transform.SetParent(outlineObj.transform, false);
            frameGroup.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            frameGroup.transform.localRotation = Quaternion.identity;

            if (expectedPartType == HousePartType.Door)
            {
                // Pintu (Lebar 0.70m, Tinggi 1.20m)
                CreateBar("Frame_Top", frameGroup.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.78f, 0.05f, 0.06f), frameMat);
                CreateBar("Frame_Bottom", frameGroup.transform, new Vector3(0f, -0.62f, 0f), new Vector3(0.78f, 0.05f, 0.06f), frameMat);
                CreateBar("Frame_Left", frameGroup.transform, new Vector3(-0.37f, 0f, 0f), new Vector3(0.05f, 1.20f, 0.06f), frameMat);
                CreateBar("Frame_Right", frameGroup.transform, new Vector3(0.37f, 0f, 0f), new Vector3(0.05f, 1.20f, 0.06f), frameMat);
            }
            else
            {
                // Jendela (Lebar 0.60m, Tinggi 0.60m)
                CreateBar("Frame_Top", frameGroup.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.68f, 0.05f, 0.06f), frameMat);
                CreateBar("Frame_Bottom", frameGroup.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.68f, 0.05f, 0.06f), frameMat);
                CreateBar("Frame_Left", frameGroup.transform, new Vector3(-0.32f, 0f, 0f), new Vector3(0.05f, 0.60f, 0.06f), frameMat);
                CreateBar("Frame_Right", frameGroup.transform, new Vector3(0.32f, 0f, 0f), new Vector3(0.05f, 0.60f, 0.06f), frameMat);

                // Kisi-kisi silang jendela (Mullion & Transom)
                CreateBar("Mullion_Horiz", frameGroup.transform, Vector3.zero, new Vector3(0.60f, 0.03f, 0.04f), frameMat);
                CreateBar("Mullion_Vert", frameGroup.transform, Vector3.zero, new Vector3(0.03f, 0.60f, 0.04f), frameMat);
            }

            outlineHighlight = outlineObj;
            CreateTitleLabelBadge(forceRebuild);
            EnsureTriggerColliderExists();
        }

        private static GameObject CreateBar(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = localScale;
            bar.transform.localRotation = Quaternion.identity;

            var col = bar.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            var mr = bar.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;

            return bar;
        }

        private void CacheInternalVisualReferences()
        {
            if (outlineHighlight == null) return;

            Transform holo = outlineHighlight.transform.Find("SnapVisualizer_Red") ?? outlineHighlight.transform.Find("Slot_Hologram");
            if (holo != null)
            {
                _slotHologramRenderer = holo.GetComponent<MeshRenderer>();
            }

            Transform title = transform.Find("Label_Socket_Title");
            if (title != null)
            {
                _titleLabelObj = title.gameObject;
            }

            Transform prompt = transform.Find("Prompt_Snap_RB");
            if (prompt != null)
            {
                _worldPromptObj = prompt.gameObject;
            }
        }

        private void CreateTitleLabelBadge(bool forceRebuild = false)
        {
            Transform existing = transform.Find("Label_Socket_Title");
            if (existing != null)
            {
                if (forceRebuild)
                {
                    DestroyImmediate(existing.gameObject);
                }
                else
                {
                    _titleLabelObj = existing.gameObject;
                    return;
                }
            }

            _titleLabelObj = new GameObject("Label_Socket_Title");
            _titleLabelObj.transform.SetParent(transform, false);

            float titleY = (expectedPartType == HousePartType.Door) ? 0.82f : 0.48f;
            _titleLabelObj.transform.localPosition = new Vector3(0f, titleY, 0.08f);
            _titleLabelObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var tmp = _titleLabelObj.AddComponent<TextMeshPro>();
            tmp.text = (expectedPartType == HousePartType.Door) ? "[ TEMPAT PINTU ]" : "[ TEMPAT JENDELA ]";
            tmp.fontSize = 2.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.35f, 0.35f, 0.95f); // Neon Red/Salmon Chapter 1 matching

            var rt = tmp.rectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(5f, 1.5f);
        }

        private void CreateWorldPromptBadge()
        {
            Transform existing = transform.Find("Prompt_Snap_RB");
            if (existing != null)
            {
                _worldPromptObj = existing.gameObject;
                _worldPromptObj.SetActive(false);
                return;
            }

            _worldPromptObj = new GameObject("Prompt_Snap_RB");
            _worldPromptObj.transform.SetParent(transform, false);

            float promptY = (expectedPartType == HousePartType.Door) ? 1.15f : 0.75f;
            _worldPromptObj.transform.localPosition = new Vector3(0f, promptY, 0.10f);
            _worldPromptObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var tmp = _worldPromptObj.AddComponent<TextMeshPro>();
            tmp.text = "🎮 [RB] SNAP";
            tmp.fontSize = 2.8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.2f, 1f, 0.75f); // Neon Cyan Green
            var rt = tmp.rectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(4.5f, 1.8f);

            _worldPromptObj.SetActive(false);
        }

        private bool IsClosestCompatibleSocket(Vector3 partPos)
        {
            float myDistSqr = (SnapPoint.position - partPos).sqrMagnitude;
            var allSockets = PolyAndOlly.Core.RuntimeEntityRegistry.GetHouseSockets();
            for (int i = 0; i < allSockets.Count; i++)
            {
                var other = allSockets[i];
                if (other == null || other == this || other.IsFilled || other.ExpectedPartType != expectedPartType) continue;
                float otherDistSqr = (other.SnapPoint.position - partPos).sqrMagnitude;
                if (otherDistSqr < myDistSqr - 0.0004f)
                {
                    return false;
                }
            }
            return true;
        }

        private void Update()
        {
            if (IsFilled)
            {
                SetReadyState(false, null);
                return;
            }

            // 1. Animasi pulsasi halus pada zona merah (MaterialPropertyBlock zero-alloc)
            if (_slotHologramRenderer != null && _slotHologramRenderer.sharedMaterial != null)
            {
                Material sharedMat = _slotHologramRenderer.sharedMaterial;
                if (_holoMpb == null) _holoMpb = new MaterialPropertyBlock();

                float speed = IsReadyToSnap ? 4.5f : 1.8f;
                float pulse = Mathf.PingPong(Time.time * speed, 0.25f);
                Color redCol = new Color(1.0f, 0.05f, 0.05f, 0.45f + pulse);

                _slotHologramRenderer.GetPropertyBlock(_holoMpb);
                if (sharedMat.HasProperty(BaseColorPropId)) _holoMpb.SetColor(BaseColorPropId, redCol);
                if (sharedMat.HasProperty(ColorPropId)) _holoMpb.SetColor(ColorPropId, redCol);
                if (sharedMat.HasProperty(EmissionColorPropId))
                {
                    _holoMpb.SetColor(EmissionColorPropId, new Color(1.0f, 0.08f, 0.08f) * (IsReadyToSnap ? 1.5f : 0.4f));
                }
                _slotHologramRenderer.SetPropertyBlock(_holoMpb);
            }

            // 2. Deteksi Proximity dengan Objek HousePart yang Sedang Dipegang Olly
            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            HousePart candidatePart = null;

            if (telekinesis != null && telekinesis.IsHoldingObject && telekinesis.HeldRigidbody != null)
            {
                var part = telekinesis.HeldRigidbody.GetComponent<HousePart>();
                if (part == null) part = telekinesis.HeldRigidbody.GetComponentInParent<HousePart>();
                if (part != null && !part.IsSnapped && part.PartType == expectedPartType)
                {
                    Vector3 targetSnapPos = SnapPoint.position;
                    Vector3 partPos = part.transform.position;

                    float horizDist = Vector2.Distance(new Vector2(targetSnapPos.x, targetSnapPos.z), new Vector2(partPos.x, partPos.z));
                    float vertDist = Mathf.Abs(targetSnapPos.y - partPos.y);

                    bool isInsideSnapBox = (horizDist <= horizontalDetectionRadius && vertDist <= verticalDetectionRange);

                    if (!isInsideSnapBox)
                    {
                        // Pemain telah menggerakkan bagian rumah menjauh / keluar dari kotak snap
                        _hasExitedSinceDetach = true;
                    }

                    // Opsi snap hanya muncul jika bagian rumah sudah pernah dikeluarkan setelah dilepas
                    // dan soket ini adalah soket terdekat untuk tipe part tersebut
                    if (_hasExitedSinceDetach && isInsideSnapBox && IsClosestCompatibleSocket(partPos))
                    {
                        candidatePart = part;
                    }
                }
            }
            else
            {
                _hasExitedSinceDetach = true;
            }

            if (candidatePart != null)
            {
                SetReadyState(true, candidatePart);

                // Cek input konfirmasi snapping [RB] atau Keyboard [E] / [Enter]
                if (CheckSnapInputPressed())
                {
                    ConfirmSnap();
                }
            }
            else
            {
                SetReadyState(false, null);
            }

            // 3. Billboard world prompt & title label ke kamera
            Camera cam = GetActiveCameraForPrompt();
            if (cam != null)
            {
                if (_titleLabelObj != null && _titleLabelObj.activeSelf)
                {
                    _titleLabelObj.transform.rotation = cam.transform.rotation;
                }

                if (IsReadyToSnap && _worldPromptObj != null && _worldPromptObj.activeSelf)
                {
                    _worldPromptObj.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private string GetPromptKeyName()
        {
            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, olly);
            return string.IsNullOrEmpty(key) ? "X" : key;
        }

        private void SetReadyState(bool ready, HousePart candidate)
        {
            IsReadyToSnap = ready;
            _candidatePart = candidate;

            if (_worldPromptObj != null)
            {
                if (_worldPromptObj.activeSelf != ready)
                {
                    _worldPromptObj.SetActive(ready);
                }
                if (ready)
                {
                    var tmp = _worldPromptObj.GetComponent<TextMeshPro>();
                    if (tmp != null) tmp.text = $"🎮 [{GetPromptKeyName()}] SNAP";
                }
            }

            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(!IsFilled);
            }

            if (_titleLabelObj != null)
            {
                _titleLabelObj.SetActive(!IsFilled);
            }
        }

        private bool CheckSnapInputPressed()
        {
            if (PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return false;

            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            if (olly != null)
            {
                InputSourceType src = olly.GetEffectiveInputSource();
                Gamepad pad = olly.GetEffectiveGamepad();
                if (PlayerActionMapping.IsTelekinesisTogglePressed(src, pad) || PlayerActionMapping.IsInteractPressed(src, pad))
                {
                    return true;
                }
            }

            var poly = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();
            if (poly != null)
            {
                InputSourceType src = poly.GetEffectiveInputSource();
                Gamepad pad = poly.GetEffectiveGamepad();
                if (PlayerActionMapping.IsInteractPressed(src, pad))
                {
                    return true;
                }
            }

            // 1. Gamepad Telekinesis Drop [Y] / Pick Up [X] (tidak memicu Jump [A] agar lompat tidak salah snap)
            Gamepad rawPad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (rawPad != null && (rawPad.buttonNorth.wasPressedThisFrame || rawPad.buttonWest.wasPressedThisFrame))
            {
                return true;
            }

            // 2. Keyboard [E] (Poly) / [F] (Telekinesis) / [/] / [Num 0] (Olly Interact)
            if (Keyboard.current != null)
            {
                if (Keyboard.current.eKey.wasPressedThisFrame ||
                    Keyboard.current.fKey.wasPressedThisFrame ||
                    Keyboard.current.slashKey.wasPressedThisFrame ||
                    Keyboard.current.numpad0Key.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Mengeksekusi penempelan bagian rumah ke soket dinding balok.
        /// </summary>
        public void ConfirmSnap()
        {
            if (IsFilled || _candidatePart == null) return;
            ForceSnapPart(_candidatePart);
        }

        /// <summary>
        /// Menempelkan bagian rumah tertentu ke soket ini secara langsung dan menyembunyikan outline merah.
        /// </summary>
        public void ForceSnapPart(HousePart partToSnap)
        {
            if (IsFilled || partToSnap == null) return;

            SetReadyState(false, null);
            IsFilled = true;
            _hasExitedSinceDetach = true;
            CurrentPart = partToSnap;

            // Sembunyikan outline soket dan label penanda
            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(false);
            }
            if (_titleLabelObj != null)
            {
                _titleLabelObj.SetActive(false);
            }
            if (_worldPromptObj != null)
            {
                _worldPromptObj.SetActive(false);
            }

            // Lepaskan dari telekinesis Olly dengan notifikasi snap khusus (cooldown agar tidak langsung terambil lagi)
            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (telekinesis != null && telekinesis.IsHoldingObject && telekinesis.HeldRigidbody == partToSnap.GetComponent<Rigidbody>())
            {
                telekinesis.NotifyObjectSnapped(partToSnap.GetComponent<Rigidbody>());
            }

            // Lakukan snap animasi halus ke soket
            partToSnap.SnapToSocket(SnapPoint, () =>
            {
                PlaySnapSound();
                OnSocketFilled?.Invoke(this);
            });
        }

        /// <summary>
        /// Melepaskan bagian rumah dari soket jika diperlukan.
        /// </summary>
        public void Unfill()
        {
            if (!IsFilled) return;

            IsFilled = false;
            CurrentPart = null;
            _hasExitedSinceDetach = false;

            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(true);
            }
            if (_titleLabelObj != null)
            {
                _titleLabelObj.SetActive(true);
            }

            OnSocketUnfilled?.Invoke(this);
        }

        private void PlaySnapSound()
        {
            if (audioSource != null && snapSound != null)
            {
                audioSource.PlayOneShot(snapSound);
            }
        }

        private Camera GetActiveCameraForPrompt()
        {
            Camera cam = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayerCamera(true);
            if (cam != null) return cam;

#if UNITY_EDITOR
            if (UnityEditor.SceneView.lastActiveSceneView != null && UnityEditor.SceneView.lastActiveSceneView.camera != null)
            {
                return UnityEditor.SceneView.lastActiveSceneView.camera;
            }
#endif

            return null;
        }

        private static Material CreateOrGetSnapMaterial(HousePartType type)
        {
            // Bab 1 BridgeSocket Standard: Mat_SnapZone_RedTransparent (Zona Merah Semi-Transparan)
            const string redZonePath = "Assets/Materials/Chapter1/Mat_SnapZone_RedTransparent.mat";

#if UNITY_EDITOR
            var redMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(redZonePath);
            if (redMat != null) return redMat;
#endif

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_EMISSION");

            // Merah transparan identik Chapter 1
            mat.color = new Color(1.0f, 0.0f, 0.0f, 0.50f);
            mat.SetColor("_EmissionColor", new Color(1.0f, 0.05f, 0.05f) * 0.5f);

            return mat;
        }

        private static Material CreateOrGetFrameMaterial()
        {
#if UNITY_EDITOR
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter3/Mat_Socket_Frame.mat");
            if (existing != null) return existing;
#endif

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = new Color(0.18f, 0.18f, 0.22f, 1.0f);
            mat.SetFloat("_Metallic", 0.6f);
            mat.SetFloat("_Smoothness", 0.5f);
            return mat;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = (expectedPartType == HousePartType.Door) ? Color.yellow : Color.cyan;
            Vector3 center = SnapPoint.position;
            Gizmos.DrawWireCube(center, new Vector3(horizontalDetectionRadius * 2f, verticalDetectionRange, horizontalDetectionRadius * 2f));
        }
    }
}
