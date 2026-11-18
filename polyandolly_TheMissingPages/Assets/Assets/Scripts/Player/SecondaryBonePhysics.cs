using System;
using System.Collections.Generic;
using UnityEngine;

namespace PolyAndOlly.Player
{
    /// <summary>
    /// Simulasi physics tulang sekunder (Verlet Spring-Damper + Capsule/Sphere Colliders)
    /// untuk rambut kepang kiri/kanan (Braid_*) dan panel rok (Skirt_*) pada karakter Olly.
    /// Berjalan pada LateUpdate setelah Animator mengevaluasi pose tulang utama.
    /// </summary>
    [DisallowMultipleComponent]
    public class SecondaryBonePhysics : MonoBehaviour
    {
        [Serializable]
        public class SpringChain
        {
            public string name;
            public bool isSkirt = false;
            public Transform[] bones = Array.Empty<Transform>();

            [NonSerialized] public Quaternion[] restLocalRotations;
            [NonSerialized] public Vector3[] localBoneDirs;
            [NonSerialized] public float[] baseSegmentLengths;
            [NonSerialized] public Vector3[] currTipWorld;
            [NonSerialized] public Vector3[] prevTipWorld;
            [NonSerialized] public Vector3[] prevBoneWorld;
            [NonSerialized] public bool initialized;
        }

        [Serializable]
        public class BoneCapsuleCollider
        {
            public string name;
            public Transform startBone;
            public Transform endBone;
            public Vector3 localOffset;
            public Vector3 endLocalOffset;
            public float radius = 0.08f;
            public bool affectsBraids = true;
            public bool affectsSkirt = true;
            public bool skipOnChainRoot = false;
        }

        [Header("Rambut Kepang (Braid Physics)")]
        [SerializeField] private float braidStiffness = 75.0f;
        [SerializeField, Range(0.01f, 0.9f)] private float braidDamping = 0.17f;
        [SerializeField] private float braidGravity = 16.5f;
        [SerializeField, Range(5f, 85f)] private float braidMaxAngleDeg = 26f;
        [SerializeField] private float braidBoneRadius = 0.015f;
        [SerializeField] private float braidAirDrag = 0.22f;
        [SerializeField, Range(0f, 1f)] private float braidInertia = 0.38f;

        [Header("Rok / Mantel Bawah (Skirt Physics)")]
        [SerializeField] private float skirtStiffness = 210.0f;
        [SerializeField, Range(0.01f, 0.9f)] private float skirtDamping = 0.24f;
        [SerializeField] private float skirtGravity = 11.0f;
        [SerializeField, Range(5f, 85f)] private float skirtMaxAngleDeg = 46f;
        [SerializeField, Range(2f, 35f)] private float skirtInwardMaxAngleDeg = 6f;
        [SerializeField] private float skirtBoneRadius = 0.015f;
        [SerializeField] private float skirtAirDrag = 0.55f;
        [SerializeField, Range(0f, 1f)] private float skirtInertia = 0.55f;

        [Header("Chain & Collider Setup")]
        [SerializeField] private List<SpringChain> chains = new List<SpringChain>();
        [SerializeField] private List<BoneCapsuleCollider> colliders = new List<BoneCapsuleCollider>();

        private const float MaxSubstepDt = 1f / 60f;
        private Vector3 _prevRootPosition;
        private Vector3 _smoothedRootVelocity;
        private bool _hasRootHistory = false;

        public IReadOnlyList<SpringChain> Chains => chains;
        public IReadOnlyList<BoneCapsuleCollider> Colliders => colliders;

        public void ConfigureSetup(List<SpringChain> configuredChains, List<BoneCapsuleCollider> configuredColliders)
        {
            chains = configuredChains ?? new List<SpringChain>();
            colliders = configuredColliders ?? new List<BoneCapsuleCollider>();
            ResetRuntimeState();
        }

        private void Awake()
        {
            InitializeAllChains();
            _prevRootPosition = transform.position;
            _smoothedRootVelocity = Vector3.zero;
            _hasRootHistory = true;
        }

        private void OnEnable()
        {
            ResetRuntimeState();
        }

        public void ResetRuntimeState()
        {
            for (int c = 0; c < chains.Count; c++)
            {
                if (chains[c] != null) chains[c].initialized = false;
            }
            _prevRootPosition = transform.position;
            _smoothedRootVelocity = Vector3.zero;
            _hasRootHistory = true;
            InitializeAllChains();
        }

        private void LateUpdate()
        {
            StepPhysics(Time.deltaTime);
        }

        /// <summary>
        /// Menjalankan 1 langkah simulasi physics (dipakai runtime oleh LateUpdate dan pengujian Editor).
        /// </summary>
        public void StepPhysicsForTesting(float deltaTime)
        {
            StepPhysics(deltaTime);
        }

        private void StepPhysics(float rawDt)
        {
            if (chains == null || chains.Count == 0) return;

            float frameDt = Mathf.Clamp(rawDt, 0.0005f, 0.05f);
            Vector3 rootDelta = _hasRootHistory ? (transform.position - _prevRootPosition) : Vector3.zero;
            bool isTeleport = rootDelta.sqrMagnitude > 2.25f; // Respawn / teleport jauh (> 1.5m dalam 1 frame)
            _prevRootPosition = transform.position;
            _hasRootHistory = true;

            if (isTeleport)
            {
                _smoothedRootVelocity = Vector3.zero;
            }
            else
            {
                Vector3 instVel = Vector3.ClampMagnitude(rootDelta / frameDt, 28f);
                _smoothedRootVelocity = Vector3.Lerp(_smoothedRootVelocity, instVel, 0.55f);
            }

            float worldScale = Mathf.Max(0.05f, transform.lossyScale.y);
            int substeps = Mathf.Clamp(Mathf.CeilToInt(frameDt / MaxSubstepDt), 1, 3);
            float dt = frameDt / substeps;
            Vector3 stepTeleportShift = isTeleport ? rootDelta : Vector3.zero;

            for (int s = 0; s < substeps; s++)
            {
                StepSubstep(dt, s == 0 && isTeleport, stepTeleportShift, worldScale);
            }
        }

        private void StepSubstep(float dt, bool applyTeleportShift, Vector3 teleportDelta, float worldScale)
        {
            for (int c = 0; c < chains.Count; c++)
            {
                SpringChain chain = chains[c];
                if (chain == null || chain.bones == null || chain.bones.Length < 2) continue;

                if (!chain.initialized)
                {
                    InitializeSingleChain(chain);
                    if (!chain.initialized) continue;
                }

                if (applyTeleportShift)
                {
                    ShiftChainTips(chain, teleportDelta);
                }

                bool isSkirt = chain.isSkirt;
                float baseStiffness = isSkirt ? skirtStiffness : braidStiffness;
                float damping = isSkirt ? skirtDamping : braidDamping;
                float baseGravity = isSkirt ? skirtGravity : braidGravity;
                float maxAngle = isSkirt ? skirtMaxAngleDeg : braidMaxAngleDeg;
                float boneRadius = isSkirt ? skirtBoneRadius : braidBoneRadius;
                float dragFactor = isSkirt ? skirtAirDrag : braidAirDrag;
                float inertia = isSkirt ? skirtInertia : braidInertia;

                float dampFactor = Mathf.Pow(Mathf.Clamp01(1f - damping), dt * 60f);

                int jointCount = chain.bones.Length - 1;
                for (int i = 0; i < jointCount; i++)
                {
                    Transform bone = chain.bones[i];
                    Transform nextBone = chain.bones[i + 1];
                    if (bone == null || nextBone == null) continue;

                    float segLen = chain.baseSegmentLengths[i] * worldScale;
                    if (segLen < 0.002f) continue;

                    // Coupling inersia pangkal: sebagian gerak tulang ikut dibawa agar putaran 720 deg/s tidak memicu efek cambuk
                    Vector3 boneDelta = bone.position - chain.prevBoneWorld[i];
                    Vector3 followOffset = boneDelta * (1f - inertia);
                    chain.currTipWorld[i] += followOffset;
                    chain.prevTipWorld[i] += followOffset;
                    chain.prevBoneWorld[i] = bone.position;

                    // Kurva kelenturan bertingkat: pangkal kokoh menjaga bentuk dari tudung, tengah ke ujung makin lentur & jatuh bebas
                    float chainT = jointCount > 1 ? (float)i / (jointCount - 1) : 1f;
                    float segStiffness = isSkirt ? baseStiffness : baseStiffness * Mathf.Lerp(1.35f, 0.25f, chainT);
                    float segGravity = isSkirt ? baseGravity : baseGravity * Mathf.Lerp(0.60f, 1.45f, chainT);

                    Quaternion parentRot = bone.parent != null ? bone.parent.rotation : Quaternion.identity;
                    Quaternion restWorldRot = parentRot * chain.restLocalRotations[i];
                    Vector3 restDirWorld = (restWorldRot * chain.localBoneDirs[i]).normalized;
                    Vector3 springTargetDir = restDirWorld;
                    if (!isSkirt)
                    {
                        float downAlignWeight = Mathf.Lerp(0.35f, 0.85f, chainT);
                        springTargetDir = Vector3.Slerp(restDirWorld, Vector3.down, downAlignWeight).normalized;
                    }
                    Vector3 restTipWorld = bone.position + springTargetDir * segLen;

                    // 1. Akumulasi percepatan pegas Hooke + gravitasi + hambatan udara non-linear yang terkendali
                    Vector3 displacementFromRest = chain.currTipWorld[i] - restTipWorld;
                    Vector3 springAccel = -displacementFromRest * segStiffness;
                    Vector3 effectiveVel = _smoothedRootVelocity;
                    if (isSkirt)
                    {
                        effectiveVel.y *= 0.35f;
                    }
                    float speed = effectiveVel.magnitude;
                    float speedCompression = speed > 0.01f ? (1f / (1f + speed * 0.08f)) : 1f;
                    Vector3 airDragAccel = -effectiveVel * (dragFactor * speedCompression * (isSkirt ? 1f : Mathf.Lerp(0.45f, 1.15f, chainT)));
                    if (!isSkirt)
                    {
                        // Batasi gaya angkat vertikal agar kepang tidak pernah terbalik ke atas kepala saat jatuh cepat / Slam
                        airDragAccel.y = Mathf.Min(airDragAccel.y, segGravity * 0.12f);
                    }

                    // Saat jatuh cepat / slam, udara dari bawah mendorong panel rok mengembang keluar secara radial
                    if (isSkirt && _smoothedRootVelocity.y < -1.0f && bone.parent != null)
                    {
                        Vector3 radialOut = Vector3.ProjectOnPlane(bone.position - bone.parent.position, bone.parent.up);
                        if (radialOut.sqrMagnitude > 1e-6f)
                        {
                            airDragAccel += radialOut.normalized * (Mathf.Min(-_smoothedRootVelocity.y, 18f) * 1.45f);
                        }
                    }

                    Vector3 totalAccel = springAccel + Vector3.down * segGravity + airDragAccel;

                    // 2. Integrasi posisi Verlet murni (tanpa Lerp yang membunuh osilasi)
                    Vector3 velocity = (chain.currTipWorld[i] - chain.prevTipWorld[i]) * dampFactor;
                    Vector3 candidateTip = chain.currTipWorld[i] + velocity + totalAccel * (dt * dt);

                    // 3. Konstrain panjang segmen & batas sudut terhadap target gravitasi-terpadu
                    Vector3 rawDir = candidateTip - bone.position;
                    Vector3 dir = rawDir.sqrMagnitude > 1e-8f ? rawDir.normalized : springTargetDir;
                    dir = ClampDirection(dir, springTargetDir, bone, isSkirt, maxAngle, skirtInwardMaxAngleDeg);
                    candidateTip = bone.position + dir * segLen;

                    // 4. Penolakan terhadap kolider (kepala, syal, dada, mantel, lengan, paha) dalam 2 iterasi konvergen
                    for (int iter = 0; iter < 2; iter++)
                    {
                        for (int k = 0; k < colliders.Count; k++)
                        {
                            BoneCapsuleCollider col = colliders[k];
                            if (col == null || col.startBone == null) continue;
                            if (isSkirt && !col.affectsSkirt) continue;
                            if (!isSkirt && !col.affectsBraids) continue;
                            if (col.skipOnChainRoot && i == 0) continue;

                            if (PushOutsideCollider(bone.position, ref candidateTip, col, boneRadius, worldScale))
                            {
                                dir = (candidateTip - bone.position).sqrMagnitude > 1e-8f
                                    ? (candidateTip - bone.position).normalized
                                    : springTargetDir;
                                candidateTip = bone.position + dir * segLen;
                            }
                        }
                    }

                    // 5. Terapkan rotasi tulang & simpan riwayat posisi tip terkonvergen
                    bone.rotation = Quaternion.FromToRotation(restDirWorld, dir) * restWorldRot;

                    chain.prevTipWorld[i] = chain.currTipWorld[i];
                    chain.currTipWorld[i] = bone.position + dir * segLen;
                }
            }
        }

        private static Vector3 ClampDirection(
            Vector3 dir,
            Vector3 restDirWorld,
            Transform bone,
            bool isSkirt,
            float maxOutwardDeg,
            float maxInwardDeg)
        {
            float effectiveMax = maxOutwardDeg;
            if (isSkirt && bone.parent != null)
            {
                Vector3 radialOut = Vector3.ProjectOnPlane(bone.position - bone.parent.position, bone.parent.up);
                if (radialOut.sqrMagnitude > 1e-6f)
                {
                    radialOut.Normalize();
                    // Jika dir mengayun lebih ke dalam daripada restDirWorld, gunakan batas inward yang lebih ketat
                    if (Vector3.Dot(dir, radialOut) < Vector3.Dot(restDirWorld, radialOut))
                    {
                        effectiveMax = Mathf.Min(maxOutwardDeg, maxInwardDeg);
                    }
                }
            }

            if (Vector3.Angle(restDirWorld, dir) > effectiveMax)
            {
                dir = Vector3.RotateTowards(restDirWorld, dir, effectiveMax * Mathf.Deg2Rad, 0f);
            }
            return dir;
        }

        private bool PushOutsideCollider(Vector3 origin, ref Vector3 tipPos, BoneCapsuleCollider col, float boneRadius, float worldScale)
        {
            Vector3 pA = col.startBone.TransformPoint(col.localOffset);
            Vector3 pB = col.endBone != null ? col.endBone.TransformPoint(col.endLocalOffset) : pA;
            float minDist = (col.radius * worldScale) + (boneRadius * worldScale);

            bool pushed = ResolvePointAgainstSegment(ref tipPos, pA, pB, minDist);

            // Uji titik tengah-luar segmen (t=0.6) hanya jika ujung aman agar segmen tidak melesak ke dalam kapsul
            Vector3 sampleMid = Vector3.Lerp(origin, tipPos, 0.6f);
            Vector3 midBefore = sampleMid;
            if (ResolvePointAgainstSegment(ref sampleMid, pA, pB, minDist))
            {
                Vector3 pushDelta = sampleMid - midBefore;
                if (!pushed)
                {
                    tipPos += pushDelta;
                }
                pushed = true;
            }
            return pushed;
        }

        private static bool ResolvePointAgainstSegment(ref Vector3 point, Vector3 segA, Vector3 segB, float minRadius)
        {
            Vector3 ab = segB - segA;
            float abSqr = ab.sqrMagnitude;
            float t = abSqr > 1e-7f ? Mathf.Clamp01(Vector3.Dot(point - segA, ab) / abSqr) : 0f;
            Vector3 closest = segA + ab * t;
            Vector3 diff = point - closest;
            float distSqr = diff.sqrMagnitude;
            if (distSqr < minRadius * minRadius)
            {
                Vector3 normal = distSqr > 1e-8f ? (diff / Mathf.Sqrt(distSqr)) : Vector3.forward;
                point = closest + normal * minRadius;
                return true;
            }
            return false;
        }

        private void InitializeAllChains()
        {
            for (int c = 0; c < chains.Count; c++)
            {
                InitializeSingleChain(chains[c]);
            }
        }

        private void InitializeSingleChain(SpringChain chain)
        {
            if (chain == null || chain.bones == null || chain.bones.Length < 2) return;

            int jointCount = chain.bones.Length - 1;
            chain.restLocalRotations = new Quaternion[jointCount];
            chain.localBoneDirs = new Vector3[jointCount];
            chain.baseSegmentLengths = new float[jointCount];
            chain.currTipWorld = new Vector3[jointCount];
            chain.prevTipWorld = new Vector3[jointCount];
            chain.prevBoneWorld = new Vector3[jointCount];

            float invScale = 1f / Mathf.Max(0.05f, transform.lossyScale.y);
            for (int i = 0; i < jointCount; i++)
            {
                Transform b = chain.bones[i];
                Transform next = chain.bones[i + 1];
                if (b == null || next == null)
                {
                    chain.initialized = false;
                    return;
                }

                chain.restLocalRotations[i] = b.localRotation;
                Vector3 localDelta = next.localPosition;
                chain.localBoneDirs[i] = localDelta.sqrMagnitude > 1e-8f ? localDelta.normalized : Vector3.up;
                chain.baseSegmentLengths[i] = Vector3.Distance(b.position, next.position) * invScale;
                chain.currTipWorld[i] = next.position;
                chain.prevTipWorld[i] = next.position;
                chain.prevBoneWorld[i] = b.position;
            }

            chain.initialized = true;
        }

        private static void ShiftChainTips(SpringChain chain, Vector3 delta)
        {
            if (chain.currTipWorld == null) return;
            for (int i = 0; i < chain.currTipWorld.Length; i++)
            {
                chain.currTipWorld[i] += delta;
                chain.prevTipWorld[i] += delta;
                if (chain.prevBoneWorld != null && i < chain.prevBoneWorld.Length)
                {
                    chain.prevBoneWorld[i] += delta;
                }
            }
        }
    }
}
