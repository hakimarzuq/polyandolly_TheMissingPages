using System;
using UnityEngine;
using Chapter1.Common;

namespace Chapter5.Laser
{
    /// <summary>
    /// Cermin Geometri Bangun Datar 2D (Segitiga 60°, Persegi 90°, atau Lensa Lingkaran).
    /// Dapat diputar sudutnya oleh Player 1 menggunakan Telekinesis (atau tuas interaktif).
    /// Menghitung pantulan laser secara real-time dan mengarahkannya ke cermin berikutnya / meriam.
    /// </summary>
    public class LaserMirror : MonoBehaviour
    {
        [Header("Mirror Configuration")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Triangle;
        [SerializeField] private Transform mirrorRotatableHead;
        [SerializeField] private Transform mirrorHitPoint;
        [SerializeField] private float targetReflectionAngleY = 60f; // Sudut benar pantulan
        [SerializeField] private float angleTolerance = 8f;

        [Header("Connected Next Target")]
        [SerializeField] private LaserMirror nextMirrorTarget;
        [SerializeField] private CannonLaserReceptor cannonReceptorTarget;

        [Header("Reflected Laser Line & VFX")]
        [SerializeField] private LineRenderer reflectedLineRenderer;
        [SerializeField] private float maxBeamLength = 30f;
        [SerializeField] private Light hitGlowLight;
        [SerializeField] private ParticleSystem hitSparkParticles;
        [SerializeField] private Renderer mirrorFrameRenderer;
        [SerializeField] private Color unalignedColor = Color.yellow;
        [SerializeField] private Color alignedColor = Color.green;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip alignSuccessChime;
        [SerializeField] private AudioClip rotateHumSound;

        private bool _hasIncidentLaser = false;
        private Vector3 _incidentDirection = Vector3.forward;
        private float _currentYawAngle = 0f;
        private bool _isAlignedWithTarget = false;
        private bool _isPlayerNear = false;

        public Transform MirrorHitPoint => mirrorHitPoint != null ? mirrorHitPoint : transform;
        public bool IsAlignedWithTarget => _isAlignedWithTarget;
        public GeometryShapeType ShapeType => shapeType;
        public float TargetReflectionAngleY => targetReflectionAngleY;

        public event Action<LaserMirror> OnMirrorAligned;

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (mirrorHitPoint == null) mirrorHitPoint = transform;

            if (reflectedLineRenderer != null)
            {
                reflectedLineRenderer.positionCount = 2;
                reflectedLineRenderer.enabled = false;
            }

            if (hitGlowLight != null) hitGlowLight.enabled = false;
            if (mirrorFrameRenderer != null) mirrorFrameRenderer.material.color = unalignedColor;
        }

        private void Update()
        {
            if (!_hasIncidentLaser) return;

            UpdateLaserReflection();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNear = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNear = false;
            }
        }

        public void RotateMirror(float deltaAngle)
        {
            _currentYawAngle = Mathf.Repeat(_currentYawAngle + deltaAngle, 360f);
            if (mirrorRotatableHead != null)
            {
                mirrorRotatableHead.localRotation = Quaternion.Euler(0f, _currentYawAngle, 0f);
            }

            if (audioSource != null && rotateHumSound != null && !audioSource.isPlaying)
            {
                audioSource.PlayOneShot(rotateHumSound);
            }
        }

        public void SetMirrorAngle(float angleY)
        {
            _currentYawAngle = Mathf.Repeat(angleY, 360f);
            if (mirrorRotatableHead != null)
            {
                mirrorRotatableHead.localRotation = Quaternion.Euler(0f, _currentYawAngle, 0f);
            }
        }

        public void ReceiveIncidentLaser(bool active, Vector3 direction)
        {
            _hasIncidentLaser = active;
            _incidentDirection = direction.normalized;

            if (reflectedLineRenderer != null) reflectedLineRenderer.enabled = active;
            if (hitGlowLight != null) hitGlowLight.enabled = active;
            if (hitSparkParticles != null)
            {
                if (active) hitSparkParticles.Play();
                else hitSparkParticles.Stop();
            }

            if (!active)
            {
                PropagateToNextTarget(false);
            }
        }

        private void UpdateLaserReflection()
        {
            Vector3 startPos = MirrorHitPoint.position;
            Vector3 mirrorNormal = mirrorRotatableHead != null ? mirrorRotatableHead.forward : transform.forward;
            Vector3 reflectDir = Vector3.Reflect(_incidentDirection, mirrorNormal);

            // Tentukan target tujuan
            Vector3 targetPos = startPos + reflectDir * maxBeamLength;
            Transform nextObjTransform = null;

            if (nextMirrorTarget != null) nextObjTransform = nextMirrorTarget.MirrorHitPoint;
            else if (cannonReceptorTarget != null) nextObjTransform = cannonReceptorTarget.transform;

            bool isAligned = false;

            if (nextObjTransform != null)
            {
                Vector3 toTarget = (nextObjTransform.position - startPos).normalized;
                float angleDiff = Vector3.Angle(reflectDir, toTarget);

                // Cek apakah sudut pantul mengarah tepat ke target berikutnya
                if (angleDiff <= angleTolerance)
                {
                    isAligned = true;
                    targetPos = nextObjTransform.position; // Snapping laser tepat ke target
                }
            }

            // Render berkas laser pantulan
            if (reflectedLineRenderer != null)
            {
                reflectedLineRenderer.SetPosition(0, startPos);
                reflectedLineRenderer.SetPosition(1, targetPos);
            }

            // Update status alignment
            if (isAligned != _isAlignedWithTarget)
            {
                _isAlignedWithTarget = isAligned;
                if (mirrorFrameRenderer != null) mirrorFrameRenderer.material.color = isAligned ? alignedColor : unalignedColor;

                if (isAligned)
                {
                    if (audioSource != null && alignSuccessChime != null)
                    {
                        audioSource.PlayOneShot(alignSuccessChime);
                    }
                    Debug.Log($"[LaserMirror] Cermin '{shapeType}' TEPAT TERSELARAS ke target berikutnya!");
                    OnMirrorAligned?.Invoke(this);
                }

                PropagateToNextTarget(isAligned);
            }
        }

        private void PropagateToNextTarget(bool active)
        {
            Vector3 mirrorNormal = mirrorRotatableHead != null ? mirrorRotatableHead.forward : transform.forward;
            Vector3 reflectDir = Vector3.Reflect(_incidentDirection, mirrorNormal);

            if (nextMirrorTarget != null)
            {
                nextMirrorTarget.ReceiveIncidentLaser(active, reflectDir);
            }
            else if (cannonReceptorTarget != null)
            {
                cannonReceptorTarget.ReceiveLaserPower(active);
            }
        }

        private void OnGUI()
        {
            if (!_isPlayerNear || !_hasIncidentLaser) return;

            float w = 260;
            float h = 120;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), $"PUTAR CERMIN: {shapeType}");

            string status = _isAlignedWithTarget ? "STATUS: PANTULAN TEPAT!" : "STATUS: BELUM PAS KE SASARAN";
            GUI.color = _isAlignedWithTarget ? Color.green : Color.yellow;
            GUI.Label(new Rect(x + 20, y + 30, w - 40, 25), status);
            GUI.color = Color.white;

            if (GUI.Button(new Rect(x + 20, y + 65, 100, 35), "<< PUTAR KIRI"))
            {
                RotateMirror(-15f);
            }
            if (GUI.Button(new Rect(x + 140, y + 65, 100, 35), "PUTAR KANAN >>"))
            {
                RotateMirror(15f);
            }
        }
    }
}
