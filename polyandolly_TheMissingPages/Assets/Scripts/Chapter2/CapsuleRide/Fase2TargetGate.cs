using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter3.CapsuleRide;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Mode penentuan kapan gerbang mulai menghilang (bertransisi ke hologram).
    /// </summary>
    public enum GateVanishMode
    {
        Jarak, // Berdasarkan jarak fisik kapsul ke gerbang (meter)
        Waktu  // Berdasarkan estimasi waktu kedatangan kapsul (detik sebelum tiba = leadTime * podSpeed)
    }

    /// <summary>
    /// Gerbang Target Bangun Ruang untuk Fase 2.
    /// Diletakkan di masing-masing lajur (0 = Kiri, 1 = Tengah, 2 = Kanan).
    /// Polos tanpa tiang penopang/gapura (bangun ruang 3D melayang bebas di udara).
    /// 
    /// Logika Transisi Hologram Khusus:
    /// - Jika objek ini adalah target yang BENAR (isCorrectTarget == true):
    ///   Saat kapsul mendekat, material bangun ruang bertransisi secara halus ke hologram transparan bercahaya,
    ///   sehingga pemain dapat melintas menembusnya dengan mulus (disertai suara sukses & partikel).
    /// - Jika objek ini adalah target yang SALAH (isCorrectTarget == false):
    ///   TIDAK ADA TRANSISI (material tetap warna solid, padat/keras).
    ///   Jika kapsul menabraknya, akan memicu suara salah dan CRASH (kapsul respawn ke Stasiun B).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Fase2TargetGate : MonoBehaviour
    {
        [Header("Target Configuration")]
        [SerializeField] private BangunRuangType shapeType = BangunRuangType.Kubus;
        [SerializeField] private bool isCorrectTarget = false;
        [SerializeField] private int onLane = 1;

        [Header("Visual & Model Structure")]
        [SerializeField] private Transform barrierArm; // Gate_Arm top-hinge pivot matching Gate_Row5_Lane1
        [SerializeField] private Transform modelHolder;
        [SerializeField] private bool useTopHingeDoor = true;
        [SerializeField] private float doorOpenAngle = 90f;
        [SerializeField] private float doorRotateSpeed = 8.5f;
        [SerializeField] private ParticleSystem successParticles;
        [SerializeField] private AudioClip successSound;
        [SerializeField] private AudioClip wrongCrashSound;
        [SerializeField] private AudioClip hologramTransitionSound;

        [Header("Approach Detection & Hologram (Vanish Configuration)")]
        [SerializeField] private GateVanishMode vanishMode = GateVanishMode.Jarak;
        [Tooltip("Jarak deteksi pendekatan (meter) saat mode Jarak aktif.")]
        [SerializeField] private float approachDistance = 18f;
        [Tooltip("Waktu sebelum kapsul tiba saat bangun ruang mulai menghilang (detik) saat mode Waktu aktif.")]
        [SerializeField] private float vanishLeadTime = 2.4f;
        [SerializeField] private CapsulePodVehicle targetPod;
        [SerializeField] private float hologramTransitionDuration = 0.5f;

        [Header("Floating Animation")]
        [SerializeField] private BangunRuangWaveFloat waveFloatAnimator;

        private BoxCollider _boxCollider;
        private Vector3 _initialHolderLocalPos;
        private Vector3 _initialHolderLocalScale = Vector3.one;
        private bool _isDestroyedOrPassed = false;
        private bool _isHologramActive = false;
        private GameObject _currentModelInstance;
        private Quaternion _targetArmLocalRot = Quaternion.identity;
        private Coroutine _openCoroutine;
        private Coroutine _hologramCoroutine;
        private List<Material> _runtimeMaterials = new List<Material>();

        public BangunRuangType ShapeType => shapeType;
        public bool IsCorrectTarget => isCorrectTarget;
        public int OnLane => onLane;
        public bool IsDestroyedOrPassed => _isDestroyedOrPassed;
        public bool IsHologramActive => _isHologramActive;
        public Transform BarrierArm => barrierArm;
        public Transform ModelHolder => modelHolder;
        public GateVanishMode VanishMode => vanishMode;
        public float ApproachDistance => approachDistance;
        public float VanishLeadTime => vanishLeadTime;
        public float HologramTransitionDuration => hologramTransitionDuration;

        public event Action<Fase2TargetGate> OnCorrectHit;
        public event Action<Fase2TargetGate> OnWrongHit;

        /// <summary>
        /// Menghitung jarak efektif pemicu transisi berdasarkan mode (Jarak atau Waktu * Speed).
        /// </summary>
        public float GetEffectiveTriggerDistance()
        {
            if (vanishMode == GateVanishMode.Waktu && targetPod != null)
            {
                return Mathf.Max(0.5f, vanishLeadTime * targetPod.Speed);
            }
            return Mathf.Max(0.5f, approachDistance);
        }

        /// <summary>
        /// Mengatur konfigurasi jarak/waktu menghilang dari manager sentral.
        /// </summary>
        public void ApplyVanishSettings(GateVanishMode mode, float distance, float leadTime, float fadeDuration)
        {
            vanishMode = mode;
            approachDistance = Mathf.Max(0.5f, distance);
            vanishLeadTime = Mathf.Max(0.05f, leadTime);
            hologramTransitionDuration = Mathf.Max(0.05f, fadeDuration);
        }

        private void Awake()
        {
            EnsureComponents();
            if (modelHolder != null)
            {
                _initialHolderLocalPos = modelHolder.localPosition;
                _initialHolderLocalScale = modelHolder.localScale;
            }
        }

        private void Start()
        {
            if (modelHolder == null || modelHolder.childCount == 0)
            {
                CreateVisualModel();
            }
        }

        private void Update()
        {
            if (useTopHingeDoor && barrierArm != null)
            {
                barrierArm.localRotation = Quaternion.Slerp(barrierArm.localRotation, _targetArmLocalRot, Time.deltaTime * doorRotateSpeed);
            }

            if (_isDestroyedOrPassed || modelHolder == null) return;

            // Deteksi pendekatan kapsul untuk objek yang BENAR
            if (!_isHologramActive && targetPod != null && isCorrectTarget)
            {
                Vector3 diff = targetPod.transform.position - transform.position;
                float dist = diff.magnitude;
                float forwardDot = Vector3.Dot(diff, transform.forward);

                float triggerDist = GetEffectiveTriggerDistance();

                // Jika kapsul berada di sisi depan gerbang dalam jarak pemicu
                if (dist <= triggerDist && forwardDot <= 1.5f)
                {
                    TriggerHologramTransition();
                }
            }
        }

        public void EnsureComponents()
        {
            if (_boxCollider == null) _boxCollider = GetComponent<BoxCollider>();
            if (_boxCollider == null) _boxCollider = gameObject.AddComponent<BoxCollider>();
            if (_boxCollider != null)
            {
                _boxCollider.isTrigger = true;
                _boxCollider.size = new Vector3(1.2f, 2.8f, 1.5f);
                _boxCollider.center = Vector3.zero;
            }

            if (barrierArm == null)
            {
                barrierArm = transform.Find("Gate_Arm") ?? transform.Find("Arm_Pivot");
            }

            if (modelHolder == null)
            {
                if (barrierArm != null)
                {
                    modelHolder = barrierArm.Find("ModelHolder") ?? barrierArm.Find("Model_BangunRuang");
                }
                if (modelHolder == null)
                {
                    modelHolder = transform.Find("ModelHolder") ?? transform.Find("Model_BangunRuang");
                }
            }

            if (modelHolder == null)
            {
                var newH = new GameObject("Model_BangunRuang");
                Transform parentT = barrierArm != null ? barrierArm : transform;
                newH.transform.SetParent(parentT, false);
                newH.transform.localPosition = Vector3.zero;
                modelHolder = newH.transform;
            }
        }

        /// <summary>
        /// Mengatur target pod yang dipantau gerbang ini untuk deteksi kedekatan.
        /// </summary>
        public void SetTargetPod(CapsulePodVehicle pod)
        {
            targetPod = pod;
        }

        /// <summary>
        /// Mengatur konfigurasi gerbang secara dinamis dari manajer pengacakan.
        /// </summary>
        public void Configure(BangunRuangType type, bool isCorrect, int lane)
        {
            shapeType = type;
            isCorrectTarget = isCorrect;
            onLane = lane;
            _isDestroyedOrPassed = false;
            _isHologramActive = false;
            _targetArmLocalRot = Quaternion.identity;

            EnsureComponents();

            if (_boxCollider != null) _boxCollider.enabled = true;
            if (modelHolder != null)
            {
                modelHolder.gameObject.SetActive(true);
                modelHolder.localScale = _initialHolderLocalScale;
                _initialHolderLocalPos = modelHolder.localPosition;
            }

            if (barrierArm != null)
            {
                barrierArm.localRotation = Quaternion.identity;
            }

            CreateVisualModel();
        }

        /// <summary>
        /// Memuat dan memasang model FBX bangun ruang dengan warna template resmi.
        /// </summary>
        public void CreateVisualModel()
        {
            EnsureComponents();
            if (modelHolder == null) return;

            // Hapus model lama jika ada
            for (int i = modelHolder.childCount - 1; i >= 0; i--)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(modelHolder.GetChild(i).gameObject);
                }
                else
#endif
                {
                    Destroy(modelHolder.GetChild(i).gameObject);
                }
            }

            _runtimeMaterials.Clear();
            _isHologramActive = false;

            string fbxPath = BangunRuangMetadata.GetFbxAssetPath(shapeType);
            GameObject fbxPrefab = null;

#if UNITY_EDITOR
            fbxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
#endif

            Color templateColor = BangunRuangMetadata.GetTemplateColor(shapeType);

            if (fbxPrefab != null)
            {
                _currentModelInstance = Instantiate(fbxPrefab, modelHolder);
                _currentModelInstance.name = $"Visual_{shapeType}";
                _currentModelInstance.transform.localPosition = Vector3.zero;

                // Terapkan rotasi dan skala standar yang mempertahankan proporsi autentik (Balok = persegi panjang)
                _currentModelInstance.transform.localRotation = BangunRuangMetadata.GetDefaultLocalRotation(shapeType);
                _currentModelInstance.transform.localScale = BangunRuangMetadata.GetDefaultLocalScale(shapeType);

                // Pasang komponen efek melayang-layang gelombang tidak stabil
                if (modelHolder != null)
                {
                    var waveAnim = modelHolder.GetComponent<BangunRuangWaveFloat>();
                    if (waveAnim == null) waveAnim = modelHolder.gameObject.AddComponent<BangunRuangWaveFloat>();
                    waveAnim.LaneIndex = onLane;
                    waveAnim.EnsureAnchor();
                    waveFloatAnimator = waveAnim;
                }

                // Berikan material warna template solid
                var renderers = _currentModelInstance.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    var mat = Application.isPlaying ? r.material : new Material(r.sharedMaterial);
                    mat.color = templateColor;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", templateColor);
                    
                    // Pastikan awal dalam kondisi solid/opaque
                    SetMaterialSurfaceSolid(mat, templateColor);
                    if (!Application.isPlaying) r.sharedMaterial = mat;
                    _runtimeMaterials.Add(mat);
                }

                // Hapus collider internal dari FBX agar tidak bentrok dengan BoxCollider trigger utama
                foreach (var colChild in _currentModelInstance.GetComponentsInChildren<Collider>(true))
                {
#if UNITY_EDITOR
                    if (!Application.isPlaying) DestroyImmediate(colChild);
                    else
#endif
                    Destroy(colChild);
                }
            }
            else
            {
                // Fallback primitive
                var primType = (shapeType == BangunRuangType.Bola) ? PrimitiveType.Sphere : PrimitiveType.Cube;
                var prim = GameObject.CreatePrimitive(primType);
                prim.name = $"Visual_Fallback_{shapeType}";
                prim.transform.SetParent(modelHolder, false);
                prim.transform.localPosition = Vector3.zero;
                prim.transform.localScale = Vector3.one * 0.8f;
                var primCol = prim.GetComponent<Collider>();
#if UNITY_EDITOR
                if (!Application.isPlaying && primCol != null) DestroyImmediate(primCol);
                else if (primCol != null)
#endif
                Destroy(primCol);

                var r = prim.GetComponent<Renderer>();
                if (r != null)
                {
                    var mat = Application.isPlaying ? r.material : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    mat.color = templateColor;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", templateColor);
                    SetMaterialSurfaceSolid(mat, templateColor);
                    if (!Application.isPlaying) r.sharedMaterial = mat;
                    _runtimeMaterials.Add(mat);
                }
                _currentModelInstance = prim;
            }
        }

        private static void SetMaterialSurfaceSolid(Material mat, Color col)
        {
            if (mat == null) return;
            mat.SetFloat("_Surface", 0); // Opaque
            mat.SetFloat("_ZWrite", 1);
            mat.renderQueue = -1;
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.color = new Color(col.r, col.g, col.b, 1.0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(col.r, col.g, col.b, 1.0f));
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
        }

        private static void SetMaterialSurfaceTransparent(Material mat, Color col, float alpha)
        {
            if (mat == null) return;
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", 0);   // Alpha blend
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_EMISSION");
            Color c = new Color(col.r, col.g, col.b, alpha);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        }

        /// <summary>
        /// Memicu transisi material ke hologram transparan saat kapsul mendekat (khusus target BENAR).
        /// </summary>
        public void TriggerHologramTransition()
        {
            if (_isHologramActive || !isCorrectTarget) return;
            _isHologramActive = true;

            if (useTopHingeDoor && barrierArm != null)
            {
                _targetArmLocalRot = Quaternion.Euler(-Mathf.Abs(doorOpenAngle), 0f, 0f);
            }

            if (hologramTransitionSound != null)
            {
                if (PolyAndOlly.Audio.AudioManager.Instance != null)
                    PolyAndOlly.Audio.AudioManager.Instance.PlayClip(hologramTransitionSound, PolyAndOlly.Audio.AudioManager.Library?.sfxWorldGroup, 0.8f, 1f, transform.position, 0.65f);
                else
                    AudioSource.PlayClipAtPoint(hologramTransitionSound, transform.position, 0.8f);
            }

            if (_hologramCoroutine != null) StopCoroutine(_hologramCoroutine);
            _hologramCoroutine = StartCoroutine(AnimateHologramFade());
        }

        private IEnumerator AnimateHologramFade()
        {
            Color baseCol = BangunRuangMetadata.GetTemplateColor(shapeType);
            Color neonEmission = new Color(0.2f, 0.85f, 1.0f) * 1.6f;

            // Aktifkan mode transparansi pada seluruh material model
            foreach (var mat in _runtimeMaterials)
            {
                SetMaterialSurfaceTransparent(mat, baseCol, 1.0f);
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, hologramTransitionDuration);

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);

                float alpha = Mathf.Lerp(1.0f, 0.18f, t);
                Color currentEmission = Color.Lerp(Color.black, neonEmission, Mathf.Sin(t * Mathf.PI));

                foreach (var mat in _runtimeMaterials)
                {
                    if (mat == null) continue;
                    Color c = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);
                    mat.color = c;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", currentEmission);
                }

                yield return null;
            }

            // Keadaan akhir hologram: transparan lembut dengan kilau konstan
            Color finalEmission = baseCol * 0.45f;
            foreach (var mat in _runtimeMaterials)
            {
                if (mat == null) continue;
                Color c = new Color(baseCol.r, baseCol.g, baseCol.b, 0.18f);
                mat.color = c;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", finalEmission);
            }

            _hologramCoroutine = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isDestroyedOrPassed) return;

            var pod = other.GetComponent<CapsulePodVehicle>() ?? other.GetComponentInParent<CapsulePodVehicle>();
            if (pod == null) return;

            // Validasi 1: Hanya tanggapi pod pertanyaan/target yang relevan jika targetPod sudah disetel
            if (targetPod != null && pod != targetPod) return;

            // Validasi 2 Kritis: Gerbang di lajur ini hanya boleh merespons jika kapsul berada di lajur yang sama!
            // Ini mencegah sayap atau collider kapsul di lajur sebelah memicu salah tabrak (false crash).
            if (pod.CurrentLane != onLane) return;

            if (isCorrectTarget)
            {
                HandleCorrectHit(pod);
            }
            else
            {
                HandleWrongHit(pod);
            }
        }

        private void HandleCorrectHit(CapsulePodVehicle pod)
        {
            _isDestroyedOrPassed = true;
            if (_boxCollider != null) _boxCollider.enabled = false;

            // Kunci seluruh gerbang saudara di baris (QuestionGate_Row) yang sama agar tidak ada trigger lain yang menyenggol pod
            if (transform.parent != null)
            {
                var siblingGates = transform.parent.GetComponentsInChildren<Fase2TargetGate>();
                foreach (var sibling in siblingGates)
                {
                    if (sibling != null && sibling != this)
                    {
                        sibling._isDestroyedOrPassed = true;
                        if (sibling._boxCollider != null) sibling._boxCollider.enabled = false;
                    }
                }
            }

            if (successParticles != null)
            {
                successParticles.Play();
            }

            if (successSound != null)
            {
                if (PolyAndOlly.Audio.AudioManager.Instance != null)
                    PolyAndOlly.Audio.AudioManager.Instance.PlayClip(successSound, PolyAndOlly.Audio.AudioManager.Library?.sfxWorldGroup, 0.95f, 1f, transform.position, 0.55f);
                else
                    AudioSource.PlayClipAtPoint(successSound, transform.position, 1.0f);
            }

            // Animasi ayun pintu 90 derajat ke belakang (sama seperti Gate_Row5_Lane1) atau lenyap fallback
            if (useTopHingeDoor && barrierArm != null)
            {
                _targetArmLocalRot = Quaternion.Euler(-Mathf.Abs(doorOpenAngle), 0f, 0f);
            }
            else
            {
                if (_openCoroutine != null) StopCoroutine(_openCoroutine);
                _openCoroutine = StartCoroutine(AnimateVanishShape());
            }

            Debug.Log($"<color=lime>[Fase2TargetGate]</color> BENAR! Kapsul memilih target '{shapeType}' yang tepat di Lajur {onLane}! Lolos aman melalui hologram.");
            OnCorrectHit?.Invoke(this);
        }

        private void HandleWrongHit(CapsulePodVehicle pod)
        {
            Debug.LogWarning($"<color=red>[Fase2TargetGate]</color> SALAH! Kapsul menabrak target '{shapeType}' yang SALAH di Lajur {onLane} (tetap solid)! CRASH!");
            if (wrongCrashSound != null)
            {
                if (PolyAndOlly.Audio.AudioManager.Instance != null)
                    PolyAndOlly.Audio.AudioManager.Instance.PlayClip(wrongCrashSound, PolyAndOlly.Audio.AudioManager.Library?.sfxWorldGroup, 0.95f, 1f, transform.position, 0.55f);
                else
                    AudioSource.PlayClipAtPoint(wrongCrashSound, transform.position, 1.0f);
            }
            OnWrongHit?.Invoke(this);
            pod.Crash();
        }

        private IEnumerator AnimateVanishShape()
        {
            if (modelHolder == null) yield break;

            Vector3 startScale = modelHolder.localScale;
            float elapsed = 0f;
            float dur = 0.35f;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                modelHolder.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            modelHolder.localScale = Vector3.zero;
            modelHolder.gameObject.SetActive(false);
            _openCoroutine = null;
        }

        /// <summary>
        /// Mengembalikan gerbang ke kondisi aktif untuk siklus pengacakan baru.
        /// </summary>
        public void ResetGate()
        {
            _isDestroyedOrPassed = false;
            _isHologramActive = false;
            _targetArmLocalRot = Quaternion.identity;

            if (_openCoroutine != null)
            {
                StopCoroutine(_openCoroutine);
                _openCoroutine = null;
            }

            if (_hologramCoroutine != null)
            {
                StopCoroutine(_hologramCoroutine);
                _hologramCoroutine = null;
            }

            if (_boxCollider != null) _boxCollider.enabled = true;
            if (modelHolder != null)
            {
                modelHolder.gameObject.SetActive(true);
                modelHolder.localScale = _initialHolderLocalScale;
                var waveAnim = modelHolder.GetComponent<BangunRuangWaveFloat>();
                if (waveAnim != null) waveAnim.ResetToAnchor();
            }

            _targetArmLocalRot = Quaternion.identity;
            if (barrierArm != null) barrierArm.localRotation = Quaternion.identity;

            // Kembalikan seluruh material ke kondisi solid
            Color baseCol = BangunRuangMetadata.GetTemplateColor(shapeType);
            foreach (var mat in _runtimeMaterials)
            {
                SetMaterialSurfaceSolid(mat, baseCol);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isCorrectTarget ? Color.green : Color.red;
            Gizmos.DrawWireSphere(transform.position, GetEffectiveTriggerDistance());
        }
    }
}
