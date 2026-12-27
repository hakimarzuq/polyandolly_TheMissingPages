using System.Collections.Generic;
using Chapter1.AdventureObstacles;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.Editor
{
    /// <summary>
    /// Populates Sky-Castle Star Coins (SimpleCollectibleBreadcrumb) along the entire Chapter 4 route
    /// inside a dedicated container (Ch4_SkyCitadel_Coins) using downward raycasts so every coin hugs
    /// the exact walkable surface height — WITHOUT rebuilding or touching any manual user edits!
    /// </summary>
    public static class Chapter4CoinTrailBuilder
    {
        private const string ContainerName = "Ch4_SkyCitadel_Coins";
        private const string CoinFbxPath = "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_SkyStarCoin.fbx";
        private const float CoinHoverHeight = 1.15f;
        private const float CoinScale = 1.18f;

        [MenuItem("Poly & Olly/Chapter 4/Populate Sky-Citadel Coins (Keep Manual Edits)", false, 405)]
        public static void MenuPopulateCoins()
        {
            PopulateCoins();
        }

        public static string PopulateCoins()
        {
            var coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinFbxPath);
            if (coinPrefab == null)
                throw new System.InvalidOperationException($"Coin FBX not found at {CoinFbxPath}");

            var matGold = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4Sky_BrassGold.mat");
            var matGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4Sky_LanternGlow.mat");
            var matCyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4Sky_CyanGem.mat");
            var coinMats = new[] { matGold, matGlow, matCyan != null ? matCyan : matGold };

            // Reuse or recreate ONLY our dedicated Ch4_SkyCitadel_Coins container!
            var parentRoot = GameObject.Find("Ch4_SkyCitadel_Generated");
            var existing = GameObject.Find(ContainerName);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing);

            var container = new GameObject(ContainerName);
            if (parentRoot != null) container.transform.SetParent(parentRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(container, "Populate Chapter 4 Sky-Citadel Coins");

            int placed = 0;
            int rayHits = 0;

            void SpawnCoin(Vector3 pos, bool useRaycast, float arcBonusY = 0f, float rotY = 0f)
            {
                Vector3 finalPos = pos;
                if (useRaycast && TryFindWalkableY(pos.x, pos.y, pos.z, out float groundY))
                {
                    finalPos.y = groundY + CoinHoverHeight + arcBonusY;
                    rayHits++;
                }
                else
                {
                    finalPos.y = pos.y + CoinHoverHeight + arcBonusY;
                }

                placed++;
                var coinRoot = new GameObject($"SkyCoin_{placed:000}");
                coinRoot.transform.SetParent(container.transform, false);
                coinRoot.transform.position = finalPos;
                coinRoot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                coinRoot.transform.localScale = Vector3.one * CoinScale;

                // Visual mesh child from StarCoin FBX with Ch4 royal gold/glow materials
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
                vis.name = "StarCoin_Visual";
                vis.transform.SetParent(coinRoot.transform, false);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;
                foreach (var mr in vis.GetComponentsInChildren<MeshRenderer>(true))
                {
                    int n = mr.sharedMaterials.Length;
                    var arr = new Material[n];
                    for (int i = 0; i < n; i++)
                        arr[i] = coinMats[Mathf.Min(i, coinMats.Length - 1)];
                    mr.sharedMaterials = arr;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // Remove any stray colliders on visual child
                foreach (var c in vis.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);

                // Generous trigger collider + SimpleCollectibleBreadcrumb component
                var sc = coinRoot.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.85f;
                coinRoot.AddComponent<SimpleCollectibleBreadcrumb>();
            }

            void SpawnLine(Vector3 a, Vector3 b, int count, bool useRaycast = true, float arcHeight = 0f)
            {
                Vector3 dir = b - a;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (int i = 0; i < count; i++)
                {
                    float t = count == 1 ? 0.5f : i / (float)(count - 1);
                    Vector3 p = Vector3.Lerp(a, b, t);
                    float arc = arcHeight > 0f ? Mathf.Sin(t * Mathf.PI) * arcHeight : 0f;
                    SpawnCoin(p, useRaycast, arc, yaw);
                }
            }

            void SpawnOnNamedObject(string objName, int count, float spanLength, bool alongX, float arcHeight = 0.35f)
            {
                var g = GameObject.Find(objName);
                if (g == null) return;
                Vector3 c = g.transform.position;
                Vector3 axis = alongX ? Vector3.right : Vector3.forward;
                Vector3 a = c - axis * (spanLength * 0.5f);
                Vector3 b = c + axis * (spanLength * 0.5f);
                SpawnLine(a, b, count, useRaycast: false, arcHeight: arcHeight);
            }

            // =========================================================================
            // ACT 1: ARRIVAL MEADOW -> ADV 0 -> PHASE 1 (NATURAL SKY-ISLANDS)
            // =========================================================================
            // Arrival Meadow leading onto Bridge A
            SpawnLine(new Vector3(-38f, 0.0f, -121f), new Vector3(-38f, 0.5f, -99f), 5, true);
            // CoopSlideBridge_01 (3 coins arcing gently over the co-op sliding bridge!)
            SpawnOnNamedObject("CoopSlideBridge_01", 3, 7.0f, alongX: false, arcHeight: 0.40f);
            // Bridge B climbing into Corner C0
            SpawnLine(new Vector3(-38f, 0.5f, -75f), new Vector3(-38f, 1.0f, -63f), 3, true);
            // Corner C0 turn guiding East to SkyPulleyLift_01
            SpawnLine(new Vector3(-38f, 1.0f, -56f), new Vector3(-32f, 1.0f, -56f), 2, true);
            // East Bridge 1 after Lift #1 -> MidHub
            SpawnLine(new Vector3(-20f, 4.5f, -56f), new Vector3(-6f, 4.5f, -56f), 4, true);
            // CoopSlideBridge_02 (East co-op sliding bridge!)
            SpawnOnNamedObject("CoopSlideBridge_02", 3, 7.0f, alongX: true, arcHeight: 0.40f);
            // East Bridge 2 -> Corner C1
            SpawnLine(new Vector3(27f, 4.5f, -56f), new Vector3(38f, 4.5f, -56f), 3, true);
            // North Bridge 1 -> SkyPulleyLift_02
            SpawnLine(new Vector3(42f, 4.5f, -47f), new Vector3(42f, 4.5f, -31f), 4, true);
            // Entry Bridge into Phase 1 Meadow
            SpawnLine(new Vector3(42f, 8.0f, -19f), new Vector3(42f, 8.0f, -11f), 3, true);

            // =========================================================================
            // ACT 2: GRAND CASTLE ENTRY GATE -> ADV 1 -> PHASE 2 -> ADV 2
            // =========================================================================
            // Phase 1 Exit Bridge climbing through Grand Castle Entry Gate into C2
            SpawnLine(new Vector3(42f, 8.0f, 38f), new Vector3(42f, 10.0f, 58f), 5, true);
            // West Aqueduct (weaves gently past Piston 1 & 2 into Royal Gazebo H1)
            SpawnLine(new Vector3(32f, 10.2f, 68f), new Vector3(7f, 12.4f, 68f), 6, true);
            // CoopSlideBridge_03 (Castle co-op bridge!)
            SpawnOnNamedObject("CoopSlideBridge_03", 3, 7.0f, alongX: true, arcHeight: 0.40f);
            // Aqueduct 2 -> Corner Bastion C3
            SpawnLine(new Vector3(-29f, 13.0f, 68f), new Vector3(-42f, 15.0f, 68f), 3, true);
            // North Viaduct 1 (past Piston 3 & 4 toward CoopSlideBridge_04)
            SpawnLine(new Vector3(-48f, 15.2f, 79f), new Vector3(-48f, 17.8f, 100f), 5, true);
            // CoopSlideBridge_04
            SpawnOnNamedObject("CoopSlideBridge_04", 3, 7.0f, alongX: false, arcHeight: 0.40f);
            // North Viaduct 2 climbing into Phase 2 Courtyard
            SpawnLine(new Vector3(-48f, 18.4f, 124f), new Vector3(-48f, 22.0f, 151f), 6, true);

            // Adv 2 Approach Bridge out of Phase 2 Covered Bridge -> Corner C4
            SpawnLine(new Vector3(-48f, 22.6f, 217f), new Vector3(-48f, 28.0f, 243f), 5, true);
            // 4x Interlocking Clockwork Gears (Y=28m) + Royal Gazebo H2
            foreach (float gx in new[] { -31.2f, -17.0f, 16.4f, 30.0f })
                SpawnCoin(new Vector3(gx, 28.0f, 252.0f), useRaycast: false, arcBonusY: 0.25f, rotY: 90f);
            SpawnLine(new Vector3(-5f, 28.0f, 252f), new Vector3(5f, 28.0f, 252f), 3, true);
            // North Curtain Wall (past Piston 5 -> C6)
            SpawnLine(new Vector3(46f, 28.5f, 263f), new Vector3(46f, 33.0f, 296f), 5, true);
            // West Curtain Wall (past Piston 6 -> Turn Plaza C7)
            SpawnLine(new Vector3(36f, 33.5f, 306f), new Vector3(9f, 36.5f, 306f), 5, true);
            // Final Approach into Phase 3 Royal Forecourt
            SpawnLine(new Vector3(0f, 36.7f, 315f), new Vector3(0f, 38.0f, 328f), 3, true);

            // =========================================================================
            // ACT 3: ROYAL TREE GARDEN -> GRAND PROCESSIONAL BRIDGE -> CATHEDRAL ALTAR
            // =========================================================================
            // South Blue Carpet Bridge (Phase 4 -> Giant Tree Garden)
            SpawnLine(new Vector3(0f, 48.0f, 478f), new Vector3(0f, 48.0f, 491f), 4, true);
            // Symmetrical flanking pairs around the Sacred Giant Tree!
            SpawnCoin(new Vector3(-5.8f, 48.0f, 500f), true, 0f, 0f);
            SpawnCoin(new Vector3( 5.8f, 48.0f, 500f), true, 0f, 0f);
            SpawnCoin(new Vector3(-5.8f, 48.0f, 509f), true, 0f, 0f);
            SpawnCoin(new Vector3( 5.8f, 48.0f, 509f), true, 0f, 0f);
            // Grand Processional Bridge marching toward the Massive Golden Castle Doors
            SpawnLine(new Vector3(0f, 48.0f, 519f), new Vector3(0f, 48.0f, 536f), 5, true);
            // Inside Grand Cathedral Hall -> Grand Staircase -> Reunion Altar!
            SpawnLine(new Vector3(0f, 48.0f, 548f), new Vector3(0f, 50.2f, 597f), 8, true);

            EditorUtility.SetDirty(container);
            SceneView.RepaintAll();

            string msg = $"POPULATED_CH4_COINS_OK | totalCoins={placed} | raycastGrounded={rayHits} | container={ContainerName} | manualEditsPreserved=True";
            Debug.Log("[Ch4 Coins] " + msg);
            return msg;
        }

        private static bool TryFindWalkableY(float x, float hintY, float z, out float groundY)
        {
            groundY = hintY;
            var origin = new Vector3(x, hintY + 8.0f, z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 20.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                string n = h.collider.gameObject.name.ToLowerInvariant();
                if (n.Contains("killzone") || n.Contains("player") || n.Contains("poly") || n.Contains("olly") ||
                    n.Contains("sealbarrier") || n.Contains("sunshaft") || n.Contains("cloud"))
                    continue;
                // Prefer surfaces near hintY (within +-5m) and highest valid walkable deck
                if (Mathf.Abs(h.point.y - hintY) <= 5.5f && h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            if (found) groundY = bestY;
            return found;
        }
    }
}
