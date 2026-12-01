using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using Chapter3.NetFolding;
using Chapter3.NetBuild;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter1.StudyMonument;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace Chapter3.Editor
{
    public static class Chapter3RevisiBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_Chapter3-Revisi.unity";
        private const string PrefabDir = "Assets/Assets/Prefabs/NetBuild";
        private const string StudyGuideCanvasPrefabPath = "Assets/Assets/Prefabs/StudyMonument/StudyGuideCanvas.prefab";
        private const string MateriCh3Dir = "Assets/Assets/UI/TearawayMateri/Ch3";

        [MenuItem("Tools/Chapter3/Build All Chapter 3 Revisi (Prefabs + Scene)")]
        public static void BuildAll()
        {
            BuildPrefabs();
            BuildScene();
        }

        [MenuItem("Tools/Chapter3/Build Net Prefabs Only")]
        public static void BuildPrefabs()
        {
            EnsureDirectory(PrefabDir);

            Material balokMat = EnsureMaterial("Assets/Assets/Materials/Mat_Tile_Balok.mat", new Color(1.0f, 0.55f, 0.15f, 1f));
            Material tabungMat = EnsureMaterial("Assets/Assets/Materials/Mat_Tile_Tabung.mat", new Color(0.15f, 0.85f, 1.0f, 1f));
            Material kerucutMat = EnsureMaterial("Assets/Assets/Materials/Mat_Tile_Kerucut.mat", new Color(1.0f, 0.85f, 0.15f, 1f));
            Material prismaMat = EnsureMaterial("Assets/Materials/Chapter3/Mat_Prism_Roof.mat", new Color(0.95f, 0.25f, 0.45f, 1f));
            Material kubusMat = EnsureMaterial("Assets/Assets/Materials/Mat_Tile_Kubus.mat", new Color(0.65f, 0.35f, 1.0f, 1f));
            Material limasMat = EnsureMaterial("Assets/Assets/Materials/Mat_Tile_Limas.mat", new Color(0.25f, 0.90f, 0.45f, 1f));

            CreateBalokNetPrefab(balokMat);
            CreateTabungNetPrefab(tabungMat);
            CreateKerucutNetPrefab(kerucutMat);
            CreatePrismaNetPrefab(prismaMat);
            CreateKubusNetPrefab(kubusMat);
            CreateLimasNetPrefab(limasMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[Chapter3RevisiBuilder]</color> 6 Prefab Jaring Bangun Ruang (tanpa CapsuleCollider pengganggu) berhasil dibuat!");
        }

        private static void EnsureDirectory(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string[] parts = path.Split('/');
                string cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                    {
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    }
                    cur = next;
                }
            }
        }

        private static Material EnsureMaterial(string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                EnsureDirectory(System.IO.Path.GetDirectoryName(path).Replace("\\", "/"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void CreateBalokNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Balok.prefab";
            GameObject root = new GameObject("Net_Balok");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.Cuboid);
            geoNet.SetShapeDimensions(new Vector3(1.6f, 1.0f, 1.2f));

            // Base panel
            GameObject baseP = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseP.name = "Base_Panel";
            baseP.transform.SetParent(root.transform, false);
            baseP.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            baseP.transform.localScale = new Vector3(1.6f, 0.04f, 1.2f);
            baseP.GetComponent<Renderer>().sharedMaterial = mat;

            // Hinges
            Transform hL = CreateHinge(root, "Hinge_Left", new Vector3(-0.8f, 0.04f, 0f));
            CreatePanel(hL, "Panel_Left", new Vector3(-0.5f, 0f, 0f), new Vector3(1.0f, 0.04f, 1.2f), mat);

            Transform hR = CreateHinge(root, "Hinge_Right", new Vector3(0.8f, 0.04f, 0f));
            CreatePanel(hR, "Panel_Right", new Vector3(0.5f, 0f, 0f), new Vector3(1.0f, 0.04f, 1.2f), mat);

            Transform hF = CreateHinge(root, "Hinge_Front", new Vector3(0f, 0.04f, 0.6f));
            CreatePanel(hF, "Panel_Front", new Vector3(0f, 0f, 0.5f), new Vector3(1.6f, 0.04f, 1.0f), mat);

            Transform hTop = CreateHinge(hF.gameObject, "Hinge_TopLid", new Vector3(0f, 0f, 1.0f));
            CreatePanel(hTop, "Panel_Top", new Vector3(0f, 0f, 0.6f), new Vector3(1.6f, 0.04f, 1.2f), mat);

            Transform hB = CreateHinge(root, "Hinge_Back", new Vector3(0f, 0.04f, -0.6f));
            CreatePanel(hB, "Panel_Back", new Vector3(0f, 0f, -0.5f), new Vector3(1.6f, 0.04f, 1.0f), mat);

            SetNetHinges(geoNet, hL, hR, hF, hB, hTop);

            // Solid 3D visual (initially inactive)
            GameObject solid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            solid.name = "Solid_Visual";
            solid.transform.SetParent(root.transform, false);
            solid.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            solid.transform.localScale = new Vector3(1.6f, 1.0f, 1.2f);
            solid.GetComponent<Renderer>().sharedMaterial = mat;
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            // NetBuildItem
            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Balok, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreateTabungNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Tabung.prefab";
            GameObject root = new GameObject("Net_Tabung");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.Cylinder);

            float radius = 0.45f;
            float height = 1.35f;
            geoNet.SetShapeDimensions(new Vector3(radius * 2f, height, radius * 2f));

            const int numSlats = 15;
            const int halfWing = 7; // 1 center + 7 left + 7 right = 15 (simetris penuh & menutup tepat di depan)
            float halfSector = Mathf.PI / numSlats;
            float apothem = radius * Mathf.Cos(halfSector);
            float slatW = 2f * radius * Mathf.Sin(halfSector);
            float stepDeg = 360f / numSlats;

            GameObject creasesRoot = new GameObject("Creases_Visual");
            creasesRoot.transform.SetParent(root.transform, false);

            // Alas lingkaran tetap diam di dasar tengah platform
            GameObject botLid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            botLid.name = "Bottom_Lid";
            botLid.transform.SetParent(creasesRoot.transform, false);
            botLid.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            botLid.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            if (mat != null) botLid.GetComponent<Renderer>().sharedMaterial = mat;

            // Engsel pangkal selimut tepat di tepi belakang tutup bawah (-Z)
            Transform wallAnchor = CreateHinge(creasesRoot, "Hinge_WallAnchor", new Vector3(0f, 0.04f, -apothem));
            CreatePanel(wallAnchor, "Slat_Center", new Vector3(0f, 0f, -height * 0.5f), new Vector3(slatW * 0.96f, 0.04f, height), mat);

            // Tutup atas berengsel di ujung jauh selimut tengah (-height)
            Transform topLidHinge = CreateHinge(wallAnchor.gameObject, "Hinge_Top_Lid", new Vector3(0f, 0f, -height));
            GameObject topLid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            topLid.name = "Top_Lid_Visual";
            topLid.transform.SetParent(topLidHinge, false);
            topLid.transform.localPosition = new Vector3(0f, 0f, -apothem);
            topLid.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            if (mat != null) topLid.GetComponent<Renderer>().sharedMaterial = mat;

            // Rantai engsel sayap kanan & kiri agar selimut menggulung melingkar mulus
            List<Transform> rightHinges = new List<Transform>();
            Transform curR = wallAnchor;
            for (int i = 0; i < halfWing; i++)
            {
                float offsetX = (i == 0) ? (slatW * 0.5f) : slatW;
                Transform hR = CreateHinge(curR.gameObject, $"Hinge_Right_{i + 1}", new Vector3(offsetX, 0f, 0f));
                CreatePanel(hR, $"Slat_Right_{i + 1}", new Vector3(slatW * 0.5f, 0f, -height * 0.5f), new Vector3(slatW * 0.96f, 0.04f, height), mat);
                rightHinges.Add(hR);
                curR = hR;
            }

            List<Transform> leftHinges = new List<Transform>();
            Transform curL = wallAnchor;
            for (int i = 0; i < halfWing; i++)
            {
                float offsetX = (i == 0) ? (-slatW * 0.5f) : -slatW;
                Transform hL = CreateHinge(curL.gameObject, $"Hinge_Left_{i + 1}", new Vector3(offsetX, 0f, 0f));
                CreatePanel(hL, $"Slat_Left_{i + 1}", new Vector3(-slatW * 0.5f, 0f, -height * 0.5f), new Vector3(slatW * 0.96f, 0.04f, height), mat);
                leftHinges.Add(hL);
                curL = hL;
            }

            geoNet.SetChainHinges(wallAnchor, 90f, stepDeg, leftHinges, rightHinges);
            geoNet.SetLidHinges(topLidHinge, null);
            geoNet.SetCreasesVisual(creasesRoot);

            // Solid 3D visual tepat di posisi & ukuran akhir jaring
            GameObject solid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            solid.name = "Solid_Visual";
            solid.transform.SetParent(root.transform, false);
            solid.transform.localPosition = new Vector3(0f, 0.04f + height * 0.5f, 0f);
            solid.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            if (mat != null) solid.GetComponent<Renderer>().sharedMaterial = mat;
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Tabung, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreateKerucutNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Kerucut.prefab";
            GameObject root = new GameObject("Net_Kerucut");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.Cone);

            float radius = 0.55f;
            float coneHeight = 1.35f;
            geoNet.SetShapeDimensions(new Vector3(radius * 2f, coneHeight, radius * 2f));

            const int numWedges = 15;
            const int halfWing = 7; // 1 center + 7 left + 7 right
            float halfSector = Mathf.PI / numWedges;
            float apothem = radius * Mathf.Cos(halfSector);
            float chord = 2f * radius * Mathf.Sin(halfSector);
            float slantEdge = Mathf.Sqrt(radius * radius + coneHeight * coneHeight);
            float slantMid = Mathf.Sqrt(slantEdge * slantEdge - (chord * 0.5f) * (chord * 0.5f));

            float halfPhiDeg = Mathf.Atan2(chord * 0.5f, slantMid) * Mathf.Rad2Deg;
            float phiDeg = halfPhiDeg * 2f;
            float anchorFoldAngle = 180f - Mathf.Atan2(coneHeight, apothem) * Mathf.Rad2Deg;

            // Hitung sudut dihedral eksak antar juring segitiga kerucut
            Vector3 apexRef = new Vector3(0f, coneHeight, 0f);
            Vector3 p0 = new Vector3(Mathf.Sin(-halfSector) * radius, 0f, -Mathf.Cos(-halfSector) * radius);
            Vector3 p1 = new Vector3(Mathf.Sin(+halfSector) * radius, 0f, -Mathf.Cos(+halfSector) * radius);
            Vector3 p2 = new Vector3(Mathf.Sin(+3f * halfSector) * radius, 0f, -Mathf.Cos(+3f * halfSector) * radius);
            Vector3 nCenter = Vector3.Cross(p0 - apexRef, p1 - apexRef).normalized;
            Vector3 nRight = Vector3.Cross(p1 - apexRef, p2 - apexRef).normalized;
            float dihedralStepDeg = Vector3.Angle(nCenter, nRight);

            Mesh triPanelMesh = EnsureTrianglePanelMesh();

            GameObject creasesRoot = new GameObject("Creases_Visual");
            creasesRoot.transform.SetParent(root.transform, false);

            // Alas lingkaran tetap diam di tengah platform
            GameObject baseLid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseLid.name = "Base_Lid";
            baseLid.transform.SetParent(creasesRoot.transform, false);
            baseLid.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            baseLid.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            if (mat != null) baseLid.GetComponent<Renderer>().sharedMaterial = mat;

            // Engsel pangkal juring tengah tepat di tepi belakang alas (-apothem)
            Transform coneAnchor = CreateHinge(creasesRoot, "Hinge_ConeAnchor", new Vector3(0f, 0.04f, -apothem));
            Transform apexNode = CreateHinge(coneAnchor.gameObject, "Apex_Pivot", new Vector3(0f, 0f, -slantMid));

            // Juring tengah berujung lancip di Apex_Pivot, alas di z = +slantMid
            CreateMeshPanel(
                apexNode,
                "Wedge_Center",
                triPanelMesh,
                new Vector3(0f, 0f, slantMid),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector3(chord * 0.97f, 1f, slantMid),
                mat);

            // Sayap Kanan berantai pada garis tepi menuju Apex
            List<Transform> rightHinges = new List<Transform>();
            Transform curR = apexNode;
            for (int i = 0; i < halfWing; i++)
            {
                float edgeYaw = (i == 0) ? halfPhiDeg : phiDeg;
                Transform frameR = CreateHinge(curR.gameObject, $"HingeFrame_Right_{i + 1}", Vector3.zero, Quaternion.Euler(0f, edgeYaw, 0f));
                Transform rotR = CreateHinge(frameR.gameObject, $"Rotator_Right_{i + 1}", Vector3.zero);
                Transform holderR = CreateHinge(rotR.gameObject, $"WedgeHolder_Right_{i + 1}", Vector3.zero, Quaternion.Euler(0f, halfPhiDeg, 0f));
                CreateMeshPanel(
                    holderR,
                    $"Wedge_Right_{i + 1}",
                    triPanelMesh,
                    new Vector3(0f, 0f, slantMid),
                    Quaternion.Euler(0f, 180f, 0f),
                    new Vector3(chord * 0.97f, 1f, slantMid),
                    mat);
                rightHinges.Add(rotR);
                curR = rotR;
            }

            // Sayap Kiri berantai pada garis tepi menuju Apex
            List<Transform> leftHinges = new List<Transform>();
            Transform curL = apexNode;
            for (int i = 0; i < halfWing; i++)
            {
                float edgeYaw = (i == 0) ? -halfPhiDeg : -phiDeg;
                Transform frameL = CreateHinge(curL.gameObject, $"HingeFrame_Left_{i + 1}", Vector3.zero, Quaternion.Euler(0f, edgeYaw, 0f));
                Transform rotL = CreateHinge(frameL.gameObject, $"Rotator_Left_{i + 1}", Vector3.zero);
                Transform holderL = CreateHinge(rotL.gameObject, $"WedgeHolder_Left_{i + 1}", Vector3.zero, Quaternion.Euler(0f, -halfPhiDeg, 0f));
                CreateMeshPanel(
                    holderL,
                    $"Wedge_Left_{i + 1}",
                    triPanelMesh,
                    new Vector3(0f, 0f, slantMid),
                    Quaternion.Euler(0f, 180f, 0f),
                    new Vector3(chord * 0.97f, 1f, slantMid),
                    mat);
                leftHinges.Add(rotL);
                curL = rotL;
            }

            geoNet.SetChainHinges(coneAnchor, anchorFoldAngle, dihedralStepDeg, leftHinges, rightHinges);
            geoNet.SetCreasesVisual(creasesRoot);

            // Solid 3D visual menggunakan mesh Kerucut asli (bukan Cylinder)
            Mesh coneSolidMesh = EnsureConeSolidMesh();
            GameObject solid = CreateMeshPanel(
                root.transform,
                "Solid_Visual",
                coneSolidMesh,
                new Vector3(0f, 0.04f + coneHeight * 0.5f, 0f),
                Quaternion.identity,
                new Vector3(radius * 2f, coneHeight, radius * 2f),
                mat);
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Kerucut, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreatePrismaNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Prisma.prefab";
            GameObject root = new GameObject("Net_Prisma");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.TriangularPrism);

            // Rasio eksak untuk sudut engsel 128.66° (halfW = 0.8, triH = 1.0 => atan2(1.0, 0.8) = 51.34°)
            float baseW = 1.6f;
            float halfW = baseW * 0.5f;
            float triH = 1.0f;
            float length = 1.8f;
            float halfL = length * 0.5f;
            float slopeLen = Mathf.Sqrt(halfW * halfW + triH * triH); // ~1.2806m
            geoNet.SetShapeDimensions(new Vector3(baseW, triH, length));

            GameObject creasesRoot = new GameObject("Creases_Visual");
            creasesRoot.transform.SetParent(root.transform, false);

            GameObject baseP = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseP.name = "Base_Panel";
            baseP.transform.SetParent(creasesRoot.transform, false);
            baseP.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            baseP.transform.localScale = new Vector3(baseW, 0.04f, length);
            if (mat != null) baseP.GetComponent<Renderer>().sharedMaterial = mat;

            // Sisi Miring Kiri & Kanan tepat sepanjang slopeLen agar bertemu persis di puncak
            Transform hSL = CreateHinge(creasesRoot, "Hinge_Slope_Left", new Vector3(-halfW, 0.04f, 0f));
            CreatePanel(hSL, "Panel_Slope_Left", new Vector3(-slopeLen * 0.5f, 0f, 0f), new Vector3(slopeLen, 0.04f, length), mat);

            Transform hSR = CreateHinge(creasesRoot, "Hinge_Slope_Right", new Vector3(halfW, 0.04f, 0f));
            CreatePanel(hSR, "Panel_Slope_Right", new Vector3(slopeLen * 0.5f, 0f, 0f), new Vector3(slopeLen, 0.04f, length), mat);

            // Sisi Depan & Belakang menggunakan Mesh Segitiga asli (tidak mencuat keluar atap)
            Mesh triPanelMesh = EnsureTrianglePanelMesh();
            Transform hTF = CreateHinge(creasesRoot, "Hinge_Triangle_Front", new Vector3(0f, 0.04f, halfL));
            CreateMeshPanel(hTF, "Panel_Triangle_Front", triPanelMesh, Vector3.zero, Quaternion.identity, new Vector3(baseW, 1f, triH), mat);

            Transform hTB = CreateHinge(creasesRoot, "Hinge_Triangle_Back", new Vector3(0f, 0.04f, -halfL));
            CreateMeshPanel(hTB, "Panel_Triangle_Back", triPanelMesh, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), new Vector3(baseW, 1f, triH), mat);

            SetPrismHinges(geoNet, hSL, hSR, hTF, hTB);
            geoNet.SetCreasesVisual(creasesRoot);

            // Solid 3D visual menggunakan mesh Prisma Segitiga asli (bukan Kubus)
            Mesh prismSolidMesh = EnsureTriangularPrismSolidMesh();
            GameObject solid = CreateMeshPanel(
                root.transform,
                "Solid_Visual",
                prismSolidMesh,
                new Vector3(0f, 0.04f + triH * 0.5f, 0f),
                Quaternion.identity,
                new Vector3(baseW, triH, length),
                mat);
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Prisma, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreateKubusNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Kubus.prefab";
            GameObject root = new GameObject("Net_Kubus");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.Cube);
            float s = 1.05f;
            geoNet.SetShapeDimensions(new Vector3(s, s, s));

            GameObject baseP = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseP.name = "Base_Panel";
            baseP.transform.SetParent(root.transform, false);
            baseP.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            baseP.transform.localScale = new Vector3(s, 0.04f, s);
            baseP.GetComponent<Renderer>().sharedMaterial = mat;

            float half = s * 0.5f;
            Transform hL = CreateHinge(root, "Hinge_Left", new Vector3(-half, 0.04f, 0f));
            CreatePanel(hL, "Panel_Left", new Vector3(-half, 0f, 0f), new Vector3(s, 0.04f, s), mat);

            Transform hR = CreateHinge(root, "Hinge_Right", new Vector3(half, 0.04f, 0f));
            CreatePanel(hR, "Panel_Right", new Vector3(half, 0f, 0f), new Vector3(s, 0.04f, s), mat);

            Transform hF = CreateHinge(root, "Hinge_Front", new Vector3(0f, 0.04f, half));
            CreatePanel(hF, "Panel_Front", new Vector3(0f, 0f, half), new Vector3(s, 0.04f, s), mat);

            Transform hTop = CreateHinge(hF.gameObject, "Hinge_TopLid", new Vector3(0f, 0f, s));
            CreatePanel(hTop, "Panel_Top", new Vector3(0f, 0f, half), new Vector3(s, 0.04f, s), mat);

            Transform hB = CreateHinge(root, "Hinge_Back", new Vector3(0f, 0.04f, -half));
            CreatePanel(hB, "Panel_Back", new Vector3(0f, 0f, -half), new Vector3(s, 0.04f, s), mat);

            SetNetHinges(geoNet, hL, hR, hF, hB, hTop);

            GameObject solid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            solid.name = "Solid_Visual";
            solid.transform.SetParent(root.transform, false);
            solid.transform.localPosition = new Vector3(0f, half, 0f);
            solid.transform.localScale = new Vector3(s, s, s);
            solid.GetComponent<Renderer>().sharedMaterial = mat;
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Kubus, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreateLimasNetPrefab(Material mat)
        {
            string path = $"{PrefabDir}/Net_Limas.prefab";
            GameObject root = new GameObject("Net_Limas");

            var geoNet = root.AddComponent<GeometricNet>();
            geoNet.SetShapeType(NetShapeType.SquarePyramid);

            float baseW = 1.25f;
            float half = baseW * 0.5f;
            float pyrH = 1.0f;
            float slantLen = Mathf.Sqrt(half * half + pyrH * pyrH);
            float foldAngle = 180f - Mathf.Atan2(pyrH, half) * Mathf.Rad2Deg; // ~122.0° agar menguncup ke puncak
            geoNet.SetShapeDimensions(new Vector3(baseW, pyrH, baseW));

            GameObject creasesRoot = new GameObject("Creases_Visual");
            creasesRoot.transform.SetParent(root.transform, false);

            GameObject baseP = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseP.name = "Base_Square";
            baseP.transform.SetParent(creasesRoot.transform, false);
            baseP.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            baseP.transform.localScale = new Vector3(baseW, 0.04f, baseW);
            if (mat != null) baseP.GetComponent<Renderer>().sharedMaterial = mat;

            // Empat engsel asli di ke-4 tepi alas menggunakan panel segitiga presisi
            Mesh triPanelMesh = EnsureTrianglePanelMesh();
            Vector3 triScale = new Vector3(baseW, 1f, slantLen);

            Transform hN = CreateHinge(creasesRoot, "Hinge_North", new Vector3(0f, 0.04f, half));
            CreateMeshPanel(hN, "Panel_North", triPanelMesh, Vector3.zero, Quaternion.identity, triScale, mat);

            Transform hS = CreateHinge(creasesRoot, "Hinge_South", new Vector3(0f, 0.04f, -half));
            CreateMeshPanel(hS, "Panel_South", triPanelMesh, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), triScale, mat);

            Transform hE = CreateHinge(creasesRoot, "Hinge_East", new Vector3(half, 0.04f, 0f));
            CreateMeshPanel(hE, "Panel_East", triPanelMesh, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), triScale, mat);

            Transform hW = CreateHinge(creasesRoot, "Hinge_West", new Vector3(-half, 0.04f, 0f));
            CreateMeshPanel(hW, "Panel_West", triPanelMesh, Vector3.zero, Quaternion.Euler(0f, -90f, 0f), triScale, mat);

            geoNet.SetPyramidHinges(hN, hS, hE, hW, foldAngle);
            geoNet.SetCreasesVisual(creasesRoot);

            Mesh pyramidMesh = EnsureSquarePyramidMesh();
            GameObject solid = CreateMeshPanel(
                root.transform,
                "Solid_Visual",
                pyramidMesh,
                new Vector3(0f, 0.04f, 0f),
                Quaternion.identity,
                new Vector3(baseW, pyrH, baseW),
                mat);
            solid.SetActive(false);
            geoNet.SetSolidVisual(solid);

            var item = root.AddComponent<NetBuildItem>();
            item.Initialize(NetBuildShape.Limas, solid);

            StripAllColliders(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static Mesh EnsureTrianglePanelMesh()
        {
            return EnsureOrUpdateMeshAsset(
                "Assets/Assets/Models/NetBuild/TrianglePanel.asset",
                "TrianglePanel",
                (verts, tris) =>
                {
                    // Alas X in [-0.5..+0.5] di z = 0, ujung lancip di z = +1, tebal Y = 0.04
                    float yB = -0.02f;
                    float yT = +0.02f;
                    Vector3 lB = new Vector3(-0.5f, yB, 0f);
                    Vector3 rB = new Vector3(+0.5f, yB, 0f);
                    Vector3 tB = new Vector3(0f, yB, 1f);
                    Vector3 lT = new Vector3(-0.5f, yT, 0f);
                    Vector3 rT = new Vector3(+0.5f, yT, 0f);
                    Vector3 tT = new Vector3(0f, yT, 1f);
                    Vector3 inside = new Vector3(0f, 0f, 0.35f);

                    AddOrientedTri(verts, tris, lT, rT, tT, Vector3.up);
                    AddOrientedTri(verts, tris, lB, tB, rB, Vector3.down);
                    AddOrientedQuad(verts, tris, lB, rB, rT, lT, Vector3.back);
                    AddOrientedQuad(verts, tris, rB, tB, tT, rT, ((rB + tB + tT + rT) * 0.25f) - inside);
                    AddOrientedQuad(verts, tris, tB, lB, lT, tT, ((tB + lB + lT + tT) * 0.25f) - inside);
                });
        }

        private static Mesh EnsureTriangularPrismSolidMesh()
        {
            return EnsureOrUpdateMeshAsset(
                "Assets/Assets/Models/NetBuild/TriangularPrismSolid.asset",
                "TriangularPrismSolid",
                (verts, tris) =>
                {
                    Vector3 bl = new Vector3(-0.5f, -0.5f, -0.5f);
                    Vector3 br = new Vector3(+0.5f, -0.5f, -0.5f);
                    Vector3 fr = new Vector3(+0.5f, -0.5f, +0.5f);
                    Vector3 fl = new Vector3(-0.5f, -0.5f, +0.5f);
                    Vector3 ridgeB = new Vector3(0f, +0.5f, -0.5f);
                    Vector3 ridgeF = new Vector3(0f, +0.5f, +0.5f);
                    Vector3 inside = new Vector3(0f, -0.2f, 0f);

                    AddOrientedQuad(verts, tris, bl, br, fr, fl, Vector3.down);
                    AddOrientedTri(verts, tris, fl, fr, ridgeF, Vector3.forward);
                    AddOrientedTri(verts, tris, bl, ridgeB, br, Vector3.back);
                    AddOrientedQuad(verts, tris, fl, ridgeF, ridgeB, bl, ((fl + ridgeF + ridgeB + bl) * 0.25f) - inside);
                    AddOrientedQuad(verts, tris, fr, br, ridgeB, ridgeF, ((fr + br + ridgeB + ridgeF) * 0.25f) - inside);
                });
        }

        private static Mesh EnsureConeSolidMesh(int segments = 24)
        {
            return EnsureOrUpdateMeshAsset(
                "Assets/Assets/Models/NetBuild/ConeSolid.asset",
                "ConeSolid",
                (verts, tris) =>
                {
                    float r = 0.5f;
                    float yBot = -0.5f;
                    Vector3 botCenter = new Vector3(0f, yBot, 0f);
                    Vector3 apex = new Vector3(0f, +0.5f, 0f);
                    Vector3 inside = new Vector3(0f, -0.25f, 0f);

                    for (int i = 0; i < segments; i++)
                    {
                        float a0 = (i / (float)segments) * Mathf.PI * 2f;
                        float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                        Vector3 p0 = new Vector3(Mathf.Sin(a0) * r, yBot, Mathf.Cos(a0) * r);
                        Vector3 p1 = new Vector3(Mathf.Sin(a1) * r, yBot, Mathf.Cos(a1) * r);

                        AddOrientedTri(verts, tris, botCenter, p0, p1, Vector3.down);
                        AddOrientedTri(verts, tris, p0, p1, apex, ((p0 + p1 + apex) / 3f) - inside);
                    }
                });
        }

        private static Mesh EnsureSquarePyramidMesh()
        {
            return EnsureOrUpdateMeshAsset(
                "Assets/Assets/Models/NetBuild/SquarePyramid.asset",
                "SquarePyramid",
                (verts, tris) =>
                {
                    Vector3 bl = new Vector3(-0.5f, 0f, -0.5f);
                    Vector3 br = new Vector3(+0.5f, 0f, -0.5f);
                    Vector3 fr = new Vector3(+0.5f, 0f, +0.5f);
                    Vector3 fl = new Vector3(-0.5f, 0f, +0.5f);
                    Vector3 apex = new Vector3(0f, 1f, 0f);
                    Vector3 inside = new Vector3(0f, 0.25f, 0f);

                    AddOrientedQuad(verts, tris, bl, br, fr, fl, Vector3.down);
                    AddOrientedTri(verts, tris, fl, fr, apex, ((fl + fr + apex) / 3f) - inside);
                    AddOrientedTri(verts, tris, fr, br, apex, ((fr + br + apex) / 3f) - inside);
                    AddOrientedTri(verts, tris, br, bl, apex, ((br + bl + apex) / 3f) - inside);
                    AddOrientedTri(verts, tris, bl, fl, apex, ((bl + fl + apex) / 3f) - inside);
                });
        }

        private static Mesh EnsureOrUpdateMeshAsset(
            string meshPath,
            string meshName,
            System.Action<List<Vector3>, List<int>> buildGeometry)
        {
            EnsureDirectory("Assets/Assets/Models/NetBuild");
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            Mesh mesh = existing != null ? existing : new Mesh { name = meshName };

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            buildGeometry(verts, tris);

            mesh.Clear();
            mesh.name = meshName;
            mesh.SetVertices(verts);
            Vector2[] uvs = new Vector2[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                uvs[i] = new Vector2(verts[i].x + 0.5f, verts[i].z + 0.5f);
            }
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        private static void AddOrientedQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outwardHint)
        {
            AddOrientedTri(verts, tris, a, b, c, outwardHint);
            AddOrientedTri(verts, tris, a, c, d, outwardHint);
        }

        private static void AddOrientedTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outwardHint) < 0f)
            {
                (b, c) = (c, b);
            }
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        private static void StripAllColliders(GameObject root)
        {
            if (root == null) return;
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }
        }

        private static Transform CreateHinge(GameObject parent, string name, Vector3 pos)
        {
            return CreateHinge(parent, name, pos, Quaternion.identity);
        }

        private static Transform CreateHinge(GameObject parent, string name, Vector3 pos, Quaternion rot)
        {
            GameObject hinge = new GameObject(name);
            hinge.transform.SetParent(parent.transform, false);
            hinge.transform.localPosition = pos;
            hinge.transform.localRotation = rot;
            return hinge.transform;
        }

        private static void CreatePanel(Transform hinge, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name;
            p.transform.SetParent(hinge, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = scale;
            if (mat != null) p.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject CreateMeshPanel(
            Transform parent,
            string name,
            Mesh mesh,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos;
            p.transform.localRotation = localRot;
            p.transform.localScale = localScale;
            var mf = p.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = p.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return p;
        }

        private static void SetNetHinges(GeometricNet net, Transform l, Transform r, Transform f, Transform b, Transform top)
        {
            var fL = typeof(GeometricNet).GetField("hingeLeft", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fL != null) fL.SetValue(net, l);
            var fR = typeof(GeometricNet).GetField("hingeRight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fR != null) fR.SetValue(net, r);
            var fF = typeof(GeometricNet).GetField("hingeFront", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fF != null) fF.SetValue(net, f);
            var fB = typeof(GeometricNet).GetField("hingeBack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fB != null) fB.SetValue(net, b);
            var fTop = typeof(GeometricNet).GetField("hingeTopLid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fTop != null) fTop.SetValue(net, top);
        }

        private static void SetPrismHinges(GeometricNet net, Transform sl, Transform sr, Transform tf, Transform tb)
        {
            var fSL = typeof(GeometricNet).GetField("hingeSlopeLeft", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fSL != null) fSL.SetValue(net, sl);
            var fSR = typeof(GeometricNet).GetField("hingeSlopeRight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fSR != null) fSR.SetValue(net, sr);
            var fTF = typeof(GeometricNet).GetField("hingeTriangleFront", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fTF != null) fTF.SetValue(net, tf);
            var fTB = typeof(GeometricNet).GetField("hingeTriangleBack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fTB != null) fTB.SetValue(net, tb);
        }

        [MenuItem("Tools/Chapter3/Build Scene SC_Chapter3-Revisi")]
        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Pastikan Material Dasar Lingkungan
            Material grassMat = EnsureMaterial("Assets/Assets/Materials/Mat_CH1_LushGrass.mat", new Color(0.28f, 0.65f, 0.32f, 1f));
            Material stoneMat = EnsureMaterial("Assets/Assets/Materials/Mat_CH1_RockGrey.mat", new Color(0.55f, 0.58f, 0.62f, 1f));
            Material waterMat = EnsureMaterial("Assets/Assets/Materials/Mat_CH1_WaterCyan.mat", new Color(0.12f, 0.55f, 0.85f, 0.85f));
            Material woodMat = EnsureMaterial("Assets/Assets/Materials/Mat_CH1_WoodTimber.mat", new Color(0.58f, 0.38f, 0.22f, 1f));
            Material platformMat = EnsureMaterial("Assets/Assets/Materials/Mat_Station_Floor_Clean.mat", new Color(0.85f, 0.88f, 0.92f, 1f));
            Material basinMat = EnsureMaterial("Assets/Assets/Materials/Mat_ButtonBase_Dark.mat", new Color(0.22f, 0.25f, 0.28f, 1f));

            // Setup Environment Root
            GameObject envRoot = GameObject.Find("Environment_Root");
            if (envRoot == null) envRoot = new GameObject("Environment_Root");

            // Hapus arena lama jika ada
            Transform oldFloor = envRoot.transform.Find("Arena_Floor");
            if (oldFloor != null) Object.DestroyImmediate(oldFloor.gameObject);

            // 1. Pulau Start / Fase 1 (Z = 0 .. 30, Y = 0)
            GameObject island1 = CreateIsland(envRoot, "Island_1_Fase1", new Vector3(0f, -0.5f, 12f), new Vector3(32f, 1f, 36f), grassMat);

            // 2. Tebing / Cliff Transition (Z = 32.5 .. 45.5, terhubung rapi ke Island_2)
            GameObject cliffWall = CreateIsland(envRoot, "Cliff_Wall_Fase1_to_2", new Vector3(0f, 1.6f, 39f), new Vector3(36f, 5.2f, 13f), stoneMat);

            // 3. Pulau Fase 2 (Z = 45 .. 85, Y = 4.2)
            GameObject island2 = CreateIsland(envRoot, "Island_2_Fase2", new Vector3(0f, 3.7f, 65f), new Vector3(38f, 1f, 40f), grassMat);

            // 4. Sungai / River Hazard di antara Fase 2 dan Fase 3 (Z = 85 .. 110, Y = 0)
            GameObject riverFloor = CreateIsland(envRoot, "River_Bed", new Vector3(0f, -2.5f, 97.5f), new Vector3(45f, 1f, 28f), stoneMat);
            GameObject riverWater = CreateWaterHazard(envRoot, "River_WaterHazard", new Vector3(0f, 0.5f, 97.5f), new Vector3(45f, 1.5f, 26f), waterMat);

            // 5. Pulau Fase 3 - Istana Kerajaan (Z = 109 .. 191, Y = 4.2)
            GameObject island3 = CreateIsland(envRoot, "Island_3_Fase3_Castle", new Vector3(0f, 3.7f, 150f), new Vector3(56f, 1f, 82f), grassMat);

            // Setup Structure Builders
            GameObject structRoot = GameObject.Find("Structure_Builders_Root");
            if (structRoot == null) structRoot = new GameObject("Structure_Builders_Root");

            // Structure 1: Tangga Balok (6 Balok)
            StructureBuilder sbStairs = SetupStairsBuilder(structRoot);

            // Structure 2: Jembatan (6 Tabung Pilar + 6 Balok Alas)
            StructureBuilder sbBridge = SetupBridgeBuilder(structRoot);

            // Structure 3: Istana Disney (4 Tabung + 4 Kerucut + 5 Balok + 1 Prisma)
            StructureBuilder sbCastle = SetupCastleBuilder(structRoot);

            // Setup Platforms (pertahankan posisi platform yang sudah ada agar aman jika digeser untuk level design)
            GameObject platRoot = GameObject.Find("Platforms_Root");
            if (platRoot == null) platRoot = new GameObject("Platforms_Root");

            List<NetBuildPlatform> pPhase1 = SetupPhase1Platforms(platRoot, platformMat, basinMat);
            List<NetBuildPlatform> pPhase2 = SetupPhase2Platforms(platRoot, platformMat, basinMat);
            List<NetBuildPlatform> pPhase3 = SetupPhase3Platforms(platRoot, platformMat, basinMat);

            // Setup Checkpoints
            Transform cp0 = SetupCheckpoint("Checkpoint_0_Start", new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.5f, -2f), new Vector3(2f, 0.5f, -2f), 0, true);
            Transform cp1 = SetupCheckpoint("Checkpoint_1_Fase2Start", new Vector3(0f, 4.7f, 46f), new Vector3(-1.5f, 4.7f, 46f), new Vector3(1.5f, 4.7f, 46f), 1, false);
            Transform cp2 = SetupCheckpoint("Checkpoint_2_Fase3Start", new Vector3(0f, 4.7f, 116f), new Vector3(-1.5f, 4.7f, 116f), new Vector3(1.5f, 4.7f, 116f), 2, false);

            // Setup NPCs & StudyGuideCanvas (Materi bergambar ala Chapter 1)
            SetupNPCs(cp0, cp1, cp2, out TutorialNpc npc1, out TutorialNpc npc2, out TutorialNpc npc3);
            EnsureStudyGuideCanvas();

            // Setup Phase Entry Triggers (memicu Fase 1, 2, & 3 bebas urutan saat pemain berpindah atau teleport ke pulau mana pun)
            SetupPhaseTrigger(envRoot, "PhaseTrigger_Fase1", new Vector3(0f, 2.5f, 6f), new Vector3(32f, 6.0f, 24f), 0);
            SetupPhaseTrigger(envRoot, "PhaseTrigger_Fase2", new Vector3(0f, 6.0f, 48f), new Vector3(38f, 6.0f, 18f), 1);
            SetupPhaseTrigger(envRoot, "PhaseTrigger_Fase3", new Vector3(0f, 6.0f, 117f), new Vector3(56f, 6.0f, 20f), 2);

            // Setup Pintu Portal Lengkung ke Chapter 4 tepat di depan balok tembok terdepan istana (Z = 153.38f, Y = 4.2f)
            GameObject portal = SetupPortalToChapter4(new Vector3(0f, 4.2f, 153.38f));

            // Setup PhaseController & Minigame
            GameObject mgrGo = GameObject.Find("NetBuild_Manager");
            if (mgrGo == null) mgrGo = new GameObject("NetBuild_Manager");

            var minigame = GetOrAddComponent<NetBuildMinigame>(mgrGo);
            var controller = GetOrAddComponent<NetBuildPhaseController>(mgrGo);

            // Assign prefabs & references to controller via SerializedObject
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("netBalokPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Balok.prefab");
            so.FindProperty("netTabungPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Tabung.prefab");
            so.FindProperty("netKerucutPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Kerucut.prefab");
            so.FindProperty("netPrismaPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Prisma.prefab");
            so.FindProperty("netKubusPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Kubus.prefab");
            so.FindProperty("netLimasPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Net_Limas.prefab");

            so.FindProperty("stairsBuilderPhase1").objectReferenceValue = sbStairs;
            so.FindProperty("bridgeBuilderPhase2").objectReferenceValue = sbBridge;
            so.FindProperty("castleBuilderPhase3").objectReferenceValue = sbCastle;

            so.FindProperty("checkpointPhase1Start").objectReferenceValue = cp0;
            so.FindProperty("checkpointPhase2Start").objectReferenceValue = cp1;
            so.FindProperty("checkpointPhase3Start").objectReferenceValue = cp2;
            so.FindProperty("portalToChapter4").objectReferenceValue = portal;
            so.FindProperty("npcPhase1").objectReferenceValue = npc1;
            so.FindProperty("npcPhase2").objectReferenceValue = npc2;
            so.FindProperty("npcPhase3").objectReferenceValue = npc3;
            so.FindProperty("minigameController").objectReferenceValue = minigame;

            SetListProperty(so.FindProperty("platformsPhase1"), pPhase1);
            SetListProperty(so.FindProperty("platformsPhase2"), pPhase2);
            SetListProperty(so.FindProperty("platformsPhase3"), pPhase3);

            // Reset phaseConfigs agar runtime EnsureDefaultConfigs membangun config 4 / 6 / 8 platform terbaru
            SerializedProperty configsProp = so.FindProperty("phaseConfigs");
            if (configsProp != null) configsProp.ClearArray();

            so.ApplyModifiedProperties();

            // Setup Checklist HUD & SplitScreen Folding HUD
            GameObject hudGo = GameObject.Find("NetBuildChecklistHUD");
            if (hudGo == null)
            {
                hudGo = new GameObject("NetBuildChecklistHUD");
                hudGo.AddComponent<NetBuildChecklistHUD>();
            }

            GameObject foldHudGo = GameObject.Find("[NetFoldingSplitScreenHUD]");
            if (foldHudGo == null)
            {
                foldHudGo = new GameObject("[NetFoldingSplitScreenHUD]");
                foldHudGo.AddComponent<NetFoldingSplitScreenHUD>();
            }

            // Atur posisi pemain Poly dan Olly di pulau awal
            GameObject poly = GameObject.Find("Poly");
            if (poly != null) poly.transform.position = new Vector3(-1.5f, 0.5f, -1.0f);
            GameObject olly = GameObject.Find("Olly");
            if (olly != null) olly.transform.position = new Vector3(1.5f, 0.5f, -1.0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[Chapter3RevisiBuilder]</color> Scene SC_Chapter3-Revisi berhasil dibangun dan disimpan!");
        }

        private static GameObject CreateIsland(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            Transform existing = parent.transform.Find(name);
            GameObject go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

            var box = go.GetComponent<BoxCollider>();
            if (box == null) box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;

            return go;
        }

        private static GameObject CreateWaterHazard(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            Transform existing = parent.transform.Find(name);
            GameObject go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

            var box = go.GetComponent<BoxCollider>();
            if (box == null) box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;

            if (go.GetComponent<WaterHazard>() == null)
            {
                go.AddComponent<WaterHazard>();
            }

            return go;
        }

        private static StructureBuilder SetupStairsBuilder(GameObject parent)
        {
            GameObject go = GetOrCreateChild(parent, "Structure_Stairs_Phase1");
            var sb = GetOrAddComponent<StructureBuilder>(go);

            List<StructureSlot> slots = new List<StructureSlot>();
            // 6 Balok bertingkat: tiap undakan setinggi 0.7m, lebar 4.0m, panjang 2.0m
            for (int i = 0; i < 6; i++)
            {
                float y = 0.35f + i * 0.7f;
                float z = 28.5f + i * 1.8f;
                slots.Add(new StructureSlot
                {
                    slotIndex = i,
                    slotName = $"Anak Tangga {i + 1}",
                    requiredShape = NetBuildShape.Balok,
                    localPosition = new Vector3(0f, y, z),
                    localEulerAngles = Vector3.zero,
                    targetScale = new Vector3(4.0f, 0.7f, 2.0f),
                    prerequisiteSlotIndices = i > 0 ? new int[] { i - 1 } : new int[0]
                });
            }

            sb.InitializeSlots(slots);
            return sb;
        }

        private static StructureBuilder SetupBridgeBuilder(GameObject parent)
        {
            GameObject go = GetOrCreateChild(parent, "Structure_Bridge_Phase2");
            var sb = GetOrAddComponent<StructureBuilder>(go);

            List<StructureSlot> slots = new List<StructureSlot>();

            // 6 Tabung Pilar (Slot 0..5)
            for (int i = 0; i < 6; i++)
            {
                float z = 88.0f + i * 3.8f;
                slots.Add(new StructureSlot
                {
                    slotIndex = i,
                    slotName = $"Pilar Jembatan {i + 1}",
                    requiredShape = NetBuildShape.Tabung,
                    localPosition = new Vector3(0f, 2.1f, z),
                    localEulerAngles = Vector3.zero,
                    targetScale = new Vector3(1.8f, 2.1f, 1.8f),
                    prerequisiteSlotIndices = new int[0]
                });
            }

            // 6 Balok Alas Jalan (Slot 6..11, butuh pilar terkait)
            for (int i = 0; i < 6; i++)
            {
                float z = 88.0f + i * 3.8f;
                slots.Add(new StructureSlot
                {
                    slotIndex = 6 + i,
                    slotName = $"Alas Jalan {i + 1}",
                    requiredShape = NetBuildShape.Balok,
                    localPosition = new Vector3(0f, 4.3f, z),
                    localEulerAngles = Vector3.zero,
                    targetScale = new Vector3(4.2f, 0.4f, 4.0f),
                    prerequisiteSlotIndices = new int[] { i }
                });
            }

            sb.InitializeSlots(slots);
            return sb;
        }

        private static StructureBuilder SetupCastleBuilder(GameObject parent)
        {
            GameObject go = GetOrCreateChild(parent, "Structure_Castle_Phase3");
            var sb = GetOrAddComponent<StructureBuilder>(go);

            List<StructureSlot> slots = new List<StructureSlot>();
            int idx = 0;

            // 4 Tabung (Menara Sudut: NW, NE, SW, SE)
            Vector2[] towerOffsets = new Vector2[]
            {
                new Vector2(-7f, 168f), // NW
                new Vector2(7f, 168f),  // NE
                new Vector2(-7f, 154f), // SW
                new Vector2(7f, 154f)   // SE
            };
            string[] towerNames = new string[] { "Barat Laut", "Timur Laut", "Barat Daya", "Tenggara" };

            int towerStartIdx = idx;
            for (int i = 0; i < 4; i++)
            {
                slots.Add(new StructureSlot
                {
                    slotIndex = idx++,
                    slotName = $"Menara Tabung ({towerNames[i]})",
                    requiredShape = NetBuildShape.Tabung,
                    localPosition = new Vector3(towerOffsets[i].x, 6.2f, towerOffsets[i].y),
                    localEulerAngles = Vector3.zero,
                    targetScale = new Vector3(2.2f, 2.5f, 2.2f),
                    prerequisiteSlotIndices = new int[0]
                });
            }

            // 4 Kerucut (Atap Menara Sudut, masing-masing butuh menara di bawahnya)
            for (int i = 0; i < 4; i++)
            {
                slots.Add(new StructureSlot
                {
                    slotIndex = idx++,
                    slotName = $"Atap Kerucut ({towerNames[i]})",
                    requiredShape = NetBuildShape.Kerucut,
                    localPosition = new Vector3(towerOffsets[i].x, 9.5f, towerOffsets[i].y),
                    localEulerAngles = Vector3.zero,
                    targetScale = new Vector3(2.5f, 1.8f, 2.5f),
                    prerequisiteSlotIndices = new int[] { towerStartIdx + i }
                });
            }

            // 5 Balok (3 Tembok + 1 Lintel Depan + 1 Bangunan Utama Keep)
            // Balok 1: Tembok Barat (Kiri)
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Tembok Kiri (Barat)",
                requiredShape = NetBuildShape.Balok,
                localPosition = new Vector3(-7f, 5.7f, 161f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(1.0f, 3.0f, 12.0f),
                prerequisiteSlotIndices = new int[0]
            });

            // Balok 2: Tembok Timur (Kanan)
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Tembok Kanan (Timur)",
                requiredShape = NetBuildShape.Balok,
                localPosition = new Vector3(7f, 5.7f, 161f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(1.0f, 3.0f, 12.0f),
                prerequisiteSlotIndices = new int[0]
            });

            // Balok 3: Tembok Belakang (Utara)
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Tembok Belakang (Utara)",
                requiredShape = NetBuildShape.Balok,
                localPosition = new Vector3(0f, 5.7f, 168f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(12.0f, 3.0f, 1.0f),
                prerequisiteSlotIndices = new int[0]
            });

            // Balok 4: Tembok Depan (Selatan, menutup penuh sampai ke lantai dasar sama seperti tembok lainnya)
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Pintu Gerbang Depan",
                requiredShape = NetBuildShape.Balok,
                localPosition = new Vector3(0f, 5.7f, 154f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(12.0f, 3.0f, 1.0f),
                prerequisiteSlotIndices = new int[0]
            });

            // Balok 5: Bangunan Utama (Central Keep)
            int keepIdx = idx;
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Bangunan Utama (Keep)",
                requiredShape = NetBuildShape.Balok,
                localPosition = new Vector3(0f, 6.2f, 163f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(4.5f, 4.0f, 4.5f),
                prerequisiteSlotIndices = new int[0]
            });

            // 1 Prisma Segitiga (Atap Bangunan Utama)
            slots.Add(new StructureSlot
            {
                slotIndex = idx++,
                slotName = "Atap Prisma Bangunan Utama",
                requiredShape = NetBuildShape.Prisma,
                localPosition = new Vector3(0f, 9.4f, 163f),
                localEulerAngles = Vector3.zero,
                targetScale = new Vector3(4.8f, 2.2f, 4.8f),
                prerequisiteSlotIndices = new int[] { keepIdx }
            });

            sb.InitializeSlots(slots);
            return sb;
        }

        private static NetBuildPlatform SetupSunkenPlatform(GameObject parent, string platformName, Vector3 defaultPos, string id, Material rimMat, Material basinMat, float outerRadius = 4.0f)
        {
            Transform existingTr = parent.transform.Find(platformName);
            bool existed = existingTr != null;
            GameObject pGo = existed ? existingTr.gameObject : new GameObject(platformName);
            if (!existed)
            {
                pGo.transform.SetParent(parent.transform, false);
                pGo.transform.position = defaultPos;
            }

            // Bersihkan visual lama
            Transform oldVisual = pGo.transform.Find("Visual");
            if (oldVisual != null) Object.DestroyImmediate(oldVisual.gameObject);

            Transform oldVisualRoot = pGo.transform.Find("Sunken_Platform_Visual");
            if (oldVisualRoot != null) Object.DestroyImmediate(oldVisualRoot.gameObject);

            GameObject visualRootGo = new GameObject("Sunken_Platform_Visual");
            visualRootGo.transform.SetParent(pGo.transform, false);
            visualRootGo.transform.localPosition = Vector3.zero;

            // 1. Dasar Cekungan Sunken Basin (Lantai tempat jaring tenggelam/berbaring)
            // Penting: Hapus CapsuleCollider bawaan primitif Cylinder (karena membesar jadi bola ~4m) lalu ganti MeshCollider datar
            float basinRadius = outerRadius - 0.75f;
            float basinDiameter = basinRadius * 2f;
            GameObject basinFloor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basinFloor.name = "Basin_Floor";
            basinFloor.transform.SetParent(visualRootGo.transform, false);
            basinFloor.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            basinFloor.transform.localScale = new Vector3(basinDiameter, 0.1f, basinDiameter);
            if (basinMat != null) basinFloor.GetComponent<Renderer>().sharedMaterial = basinMat;
            Collider oldBasinCol = basinFloor.GetComponent<Collider>();
            if (oldBasinCol != null) Object.DestroyImmediate(oldBasinCol);
            var basinMeshCol = basinFloor.AddComponent<MeshCollider>();
            basinMeshCol.convex = true;

            // 2. Bibir / Ring Tanggul Penahan Cekungan (Outer Rim Ring)
            int segments = 16;
            float rimRadius = outerRadius - 0.35f;
            float segmentWidth = (2f * Mathf.PI * rimRadius / segments) * 1.15f;
            float rimHeight = 0.55f;

            GameObject rimRoot = new GameObject("Outer_Rim_Ring");
            rimRoot.transform.SetParent(visualRootGo.transform, false);
            rimRoot.transform.localPosition = Vector3.zero;

            for (int s = 0; s < segments; s++)
            {
                float angle = (s / (float)segments) * 360f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 segPos = new Vector3(Mathf.Sin(rad) * rimRadius, rimHeight * 0.5f, Mathf.Cos(rad) * rimRadius);
                Quaternion segRot = Quaternion.Euler(0f, angle, 0f);

                GameObject rimSeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rimSeg.name = $"RimSeg_{s}";
                rimSeg.transform.SetParent(rimRoot.transform, false);
                rimSeg.transform.localPosition = segPos;
                rimSeg.transform.localRotation = segRot;
                rimSeg.transform.localScale = new Vector3(segmentWidth, rimHeight, 0.85f);
                if (rimMat != null) rimSeg.GetComponent<Renderer>().sharedMaterial = rimMat;
            }

            // 3. Pondasi Bawah (Base Foundation) - ganti CapsuleCollider menjadi MeshCollider pipih
            GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "Base_Foundation";
            basePlate.transform.SetParent(visualRootGo.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            basePlate.transform.localScale = new Vector3(outerRadius * 2f + 0.2f, 0.2f, outerRadius * 2f + 0.2f);
            if (rimMat != null) basePlate.GetComponent<Renderer>().sharedMaterial = rimMat;
            Collider oldBaseCol = basePlate.GetComponent<Collider>();
            if (oldBaseCol != null) Object.DestroyImmediate(oldBaseCol);
            var baseMeshCol = basePlate.AddComponent<MeshCollider>();
            baseMeshCol.convex = true;

            // 4. Sunken Net Anchor (Tempat spawn jaring tepat di dasar cekungan)
            Transform anchorTr = pGo.transform.Find("Sunken_Net_Anchor");
            if (anchorTr == null)
            {
                GameObject anchorGo = new GameObject("Sunken_Net_Anchor");
                anchorGo.transform.SetParent(pGo.transform, false);
                anchorGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                anchorTr = anchorGo.transform;
            }
            else
            {
                anchorTr.localPosition = new Vector3(0f, 0.12f, 0f);
            }

            // 5. Inisialisasi NetBuildPlatform
            var plat = GetOrAddComponent<NetBuildPlatform>(pGo);
            var fId = typeof(NetBuildPlatform).GetField("platformId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fId != null) fId.SetValue(plat, id);

            plat.SetSunkenAnchor(anchorTr);

            return plat;
        }

        private static List<NetBuildPlatform> SetupPhase1Platforms(GameObject parent, Material rimMat, Material basinMat)
        {
            var list = new List<NetBuildPlatform>();
            Vector3[] positions = new Vector3[]
            {
                new Vector3(-9f, 0.25f, 10f),
                new Vector3(9f, 0.25f, 10f),
                new Vector3(-9f, 0.25f, 20f),
                new Vector3(9f, 0.25f, 20f)
            };
            string[] ids = new string[] { "A", "B", "C", "D" };

            for (int i = 0; i < positions.Length; i++)
            {
                list.Add(SetupSunkenPlatform(parent, $"Platform_Phase1_{ids[i]}", positions[i], ids[i], rimMat, basinMat, 3.6f));
            }
            return list;
        }

        private static List<NetBuildPlatform> SetupPhase2Platforms(GameObject parent, Material rimMat, Material basinMat)
        {
            var list = new List<NetBuildPlatform>();
            Vector3[] positions = new Vector3[]
            {
                new Vector3(-11f, 4.4f, 57f),
                new Vector3(-11f, 4.4f, 68f),
                new Vector3(-11f, 4.4f, 79f),
                new Vector3(11f, 4.4f, 57f),
                new Vector3(11f, 4.4f, 68f),
                new Vector3(11f, 4.4f, 79f)
            };
            string[] ids = new string[] { "A", "B", "C", "D", "E", "F" };

            for (int i = 0; i < positions.Length; i++)
            {
                list.Add(SetupSunkenPlatform(parent, $"Platform_Phase2_{ids[i]}", positions[i], ids[i], rimMat, basinMat, 3.8f));
            }
            return list;
        }

        private static List<NetBuildPlatform> SetupPhase3Platforms(GameObject parent, Material rimMat, Material basinMat)
        {
            var list = new List<NetBuildPlatform>();
            Vector3[] positions = new Vector3[]
            {
                new Vector3(-17f, 4.4f, 126f),
                new Vector3(-17f, 4.4f, 137f),
                new Vector3(-17f, 4.4f, 148f),
                new Vector3(-17f, 4.4f, 159f),
                new Vector3(17f, 4.4f, 126f),
                new Vector3(17f, 4.4f, 137f),
                new Vector3(17f, 4.4f, 148f),
                new Vector3(17f, 4.4f, 159f)
            };
            string[] ids = new string[] { "A", "B", "C", "D", "E", "F", "G", "H" };

            for (int i = 0; i < positions.Length; i++)
            {
                list.Add(SetupSunkenPlatform(parent, $"Platform_Phase3_{ids[i]}", positions[i], ids[i], rimMat, basinMat, 3.8f));
            }
            return list;
        }

        private static Transform SetupCheckpoint(string name, Vector3 pos, Vector3 sp1, Vector3 sp2, int checkpointIndex, bool isInitialCheckpoint)
        {
            GameObject cpGo = GameObject.Find(name);
            if (cpGo == null) cpGo = new GameObject(name);
            cpGo.transform.position = pos;

            var col = GetOrAddComponent<BoxCollider>(cpGo);
            col.isTrigger = true;
            col.size = new Vector3(6f, 3f, 6f);

            var cp = GetOrAddComponent<SimpleCheckpoint>(cpGo);

            Transform p1 = cpGo.transform.Find("SpawnPoint_P1");
            if (p1 == null) { p1 = new GameObject("SpawnPoint_P1").transform; p1.SetParent(cpGo.transform, false); }
            p1.position = sp1;

            Transform p2 = cpGo.transform.Find("SpawnPoint_P2");
            if (p2 == null) { p2 = new GameObject("SpawnPoint_P2").transform; p2.SetParent(cpGo.transform, false); }
            p2.position = sp2;

            SerializedObject cpSo = new SerializedObject(cp);
            cpSo.FindProperty("checkpointIndex").intValue = checkpointIndex;
            cpSo.FindProperty("isInitialCheckpoint").boolValue = isInitialCheckpoint;
            cpSo.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
            cpSo.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
            cpSo.ApplyModifiedProperties();

            return cpGo.transform;
        }

        private static void SetupPhaseTrigger(GameObject parent, string name, Vector3 pos, Vector3 size, int targetPhaseIndex)
        {
            GameObject go = GetOrCreateChild(parent, name);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one;

            var col = GetOrAddComponent<BoxCollider>(go);
            col.isTrigger = true;
            col.size = size;

            var trigger = GetOrAddComponent<NetBuildPhaseTrigger>(go);
            trigger.TargetPhaseIndex = targetPhaseIndex;
        }

        private static void SetupNPCs(Transform cp0, Transform cp1, Transform cp2, out TutorialNpc npc1, out TutorialNpc npc2, out TutorialNpc npc3)
        {
            GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/Npc/TutorialNpc.prefab");

            // NPC 1: Start / Fase 1
            npc1 = SetupSingleNPC("NPC_Tutorial_Ch3_Fase1", new Vector3(3.5f, 0.0f, 0f), npcPrefab,
                "Pemandu Bengkel Geometri",
                new string[]
                {
                    "Selamat datang di Bengkel Geometri Chapter 3!\n\nDi bab ini, kalian akan merangkai jaring-jaring 2D menjadi bangun ruang 3D yang megah!",
                    "TUGAS FASE 1: MEMBUAT TANGGA\n\nKalian membutuhkan 6 BUAH BALOK untuk menyusun tangga 6 undakan menuju tebing Fase 2.\n\nSetelah dialog ini ditutup, daftar target (Balok 0/6) akan muncul di pojok kiri atas layar!",
                    "CARA MERANGKAI:\n\n1. Amati bentuk jaring di cekungan platform. Hanya ada 2 jaring yang benar dan sisanya adalah pengecoh!\n2. Dekati jaring lalu tekan tombol [X] (Gamepad) atau [E]/[F] (Keyboard).\n3. Zona hijau dapat berpindah acak di kiri, tengah, atau kanan. Tekan tepat di zona hijau 3x hingga 100%!"
                },
                "Ch3_Materi_Fase1",
                "MATERI FASE 1: BAHAN TANGGA",
                0,
                $"{MateriCh3Dir}/Ch3_01_Fase1_JaringBalok.png");

            // NPC 2: Fase 2
            npc2 = SetupSingleNPC("NPC_Tutorial_Ch3_Fase2", new Vector3(3.5f, 4.2f, 48f), npcPrefab,
                "Pemandu Jembatan Pilar",
                new string[]
                {
                    "Hebat! Kalian berhasil menyelesaikan tangga dan mencapai Fase 2!\n\nDi depan membentang sungai beracun yang harus diseberangi.",
                    "TUGAS FASE 2: MEMBUAT JEMBATAN\n\nKalian harus merangkai:\n• 6 BUAH TABUNG sebagai pilar pondasi di dalam air\n• 6 BUAH BALOK sebagai alas lantai jalan jembatan",
                    "KERJASAMA TIM:\n\nDari 6 platform, hanya 2 jaring yang benar dan 4 lainnya pengecoh! Daftar target (Tabung 0/6 & Balok 0/6) akan tampil di kiri atas.\n\nPoly dan Olly dapat merangkai bersamaan di platform berbeda!"
                },
                "Ch3_Materi_Fase2",
                "MATERI FASE 2: BAHAN JEMBATAN",
                1,
                $"{MateriCh3Dir}/Ch3_02_Fase2_JembatanTabungBalok.png");

            // NPC 3: Fase 3
            npc3 = SetupSingleNPC("NPC_Tutorial_Ch3_Fase3", new Vector3(3.5f, 4.2f, 118f), npcPrefab,
                "Pemandu Istana Kerajaan",
                new string[]
                {
                    "Luar biasa! Jembatan telah rampung dan kalian tiba di dataran istana!\n\nIni adalah tantangan pamungkas: Membangun Istana Kerajaan ala Disney!",
                    "TUGAS FASE 3: ISTANA MEGAH\n\nBahan bangun ruang yang dibutuhkan:\n• 4 TABUNG (Badan 4 Menara Sudut)\n• 4 KERUCUT (Atap Runcing Menara)\n• 5 BALOK (3 Dinding Benteng, 1 Gerbang Lintel, 1 Bangunan Utama)\n• 1 PRISMA SEGITIGA (Atap Bangunan Utama)",
                    "PORTAL FINAL:\n\nHati-hati, di Fase 3 terdapat 6 jaring pengecoh (Kubus & Limas)! Begitu seluruh istana berdiri megah, Portal menuju Chapter 4 Revisi akan terbuka!"
                },
                "Ch3_Materi_Fase3",
                "MATERI FASE 3: BAHAN ISTANA KERAJAAN",
                2,
                $"{MateriCh3Dir}/Ch3_03_Fase3_BlueprintIstanaKerajaan.png");
        }

        public static void EnsureStudyGuideCanvas()
        {
            GameObject old = GameObject.Find("StudyGuideCanvas");
            if (old != null) Object.DestroyImmediate(old);

            GameObject canvasGO = new GameObject("StudyGuideCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
            CanvasGroup cg = canvasGO.AddComponent<CanvasGroup>();

            GameObject panelRoot = new GameObject("StudyGuidePanel", typeof(Image));
            panelRoot.transform.SetParent(canvasGO.transform, false);
            RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.12f, 0.08f);
            panelRect.anchorMax = new Vector2(0.88f, 0.92f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panelRoot.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.96f);

            GameObject titleGO = new GameObject("TitleText", typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(panelRoot.transform, false);
            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.05f, 0.87f);
            titleRect.anchorMax = new Vector2(0.95f, 0.96f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            TextMeshProUGUI titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
            titleTMP.text = "MATERI CHAPTER 3";
            titleTMP.fontSize = 30;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.color = new Color(0.2f, 0.95f, 1.0f);

            GameObject cardGO = new GameObject("CardContainer", typeof(Image));
            cardGO.transform.SetParent(panelRoot.transform, false);
            RectTransform cardRect = cardGO.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.05f, 0.14f);
            cardRect.anchorMax = new Vector2(0.95f, 0.78f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            cardGO.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);

            GameObject nameGO = new GameObject("ShapeName", typeof(TextMeshProUGUI));
            nameGO.transform.SetParent(cardGO.transform, false);
            RectTransform nameRect = nameGO.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.05f, 0.78f);
            nameRect.anchorMax = new Vector2(0.95f, 0.94f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            TextMeshProUGUI nameTMP = nameGO.GetComponent<TextMeshProUGUI>();
            nameTMP.fontSize = 28;
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.alignment = TextAlignmentOptions.Center;
            nameTMP.color = Color.white;

            GameObject descGO = new GameObject("ShapeDescription", typeof(TextMeshProUGUI));
            descGO.transform.SetParent(cardGO.transform, false);
            RectTransform descRect = descGO.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0.05f, 0.05f);
            descRect.anchorMax = new Vector2(0.95f, 0.75f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            TextMeshProUGUI descTMP = descGO.GetComponent<TextMeshProUGUI>();
            descTMP.fontSize = 20;
            descTMP.alignment = TextAlignmentOptions.TopLeft;
            descTMP.color = new Color(0.9f, 0.9f, 0.95f);

            GameObject imgGO = new GameObject("PageImageDisplay", typeof(Image));
            imgGO.transform.SetParent(cardGO.transform, false);
            RectTransform imgRect = imgGO.GetComponent<RectTransform>();
            imgRect.anchorMin = new Vector2(0.05f, 0.05f);
            imgRect.anchorMax = new Vector2(0.95f, 0.95f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;
            Image pageImg = imgGO.GetComponent<Image>();
            pageImg.preserveAspect = true;
            imgGO.SetActive(false);

            GameObject prevBtnGO = new GameObject("Btn_PrevPage", typeof(Image), typeof(Button));
            prevBtnGO.transform.SetParent(panelRoot.transform, false);
            RectTransform pRect = prevBtnGO.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.01f, 0.44f);
            pRect.anchorMax = new Vector2(0.05f, 0.56f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            prevBtnGO.GetComponent<Image>().color = new Color(0.15f, 0.55f, 0.95f, 0.9f);
            Button prevBtn = prevBtnGO.GetComponent<Button>();

            GameObject prevLblGO = new GameObject("Label", typeof(TextMeshProUGUI));
            prevLblGO.transform.SetParent(prevBtnGO.transform, false);
            RectTransform plRect = prevLblGO.GetComponent<RectTransform>();
            plRect.anchorMin = Vector2.zero;
            plRect.anchorMax = Vector2.one;
            plRect.offsetMin = Vector2.zero;
            plRect.offsetMax = Vector2.zero;
            TextMeshProUGUI plTMP = prevLblGO.GetComponent<TextMeshProUGUI>();
            plTMP.text = "◄";
            plTMP.fontSize = 24;
            plTMP.fontStyle = FontStyles.Bold;
            plTMP.alignment = TextAlignmentOptions.Center;
            plTMP.color = Color.white;

            GameObject nextBtnGO = new GameObject("Btn_NextPage", typeof(Image), typeof(Button));
            nextBtnGO.transform.SetParent(panelRoot.transform, false);
            RectTransform nRect = nextBtnGO.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.95f, 0.44f);
            nRect.anchorMax = new Vector2(0.99f, 0.56f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;
            nextBtnGO.GetComponent<Image>().color = new Color(0.15f, 0.55f, 0.95f, 0.9f);
            Button nextBtn = nextBtnGO.GetComponent<Button>();

            GameObject nextLblGO = new GameObject("Label", typeof(TextMeshProUGUI));
            nextLblGO.transform.SetParent(nextBtnGO.transform, false);
            RectTransform nlRect = nextLblGO.GetComponent<RectTransform>();
            nlRect.anchorMin = Vector2.zero;
            nlRect.anchorMax = Vector2.one;
            nlRect.offsetMin = Vector2.zero;
            nlRect.offsetMax = Vector2.zero;
            TextMeshProUGUI nlTMP = nextLblGO.GetComponent<TextMeshProUGUI>();
            nlTMP.text = "►";
            nlTMP.fontSize = 24;
            nlTMP.fontStyle = FontStyles.Bold;
            nlTMP.alignment = TextAlignmentOptions.Center;
            nlTMP.color = Color.white;

            GameObject pageGO = new GameObject("PaginationText", typeof(TextMeshProUGUI));
            pageGO.transform.SetParent(panelRoot.transform, false);
            RectTransform pageRect = pageGO.GetComponent<RectTransform>();
            pageRect.anchorMin = new Vector2(0.35f, 0.10f);
            pageRect.anchorMax = new Vector2(0.65f, 0.14f);
            pageRect.offsetMin = Vector2.zero;
            pageRect.offsetMax = Vector2.zero;
            TextMeshProUGUI pageTMP = pageGO.GetComponent<TextMeshProUGUI>();
            pageTMP.text = "Halaman 1 / 1";
            pageTMP.fontSize = 18;
            pageTMP.alignment = TextAlignmentOptions.Center;
            pageTMP.fontStyle = FontStyles.Bold;
            pageTMP.color = new Color(0.2f, 0.9f, 1.0f);

            GameObject hintGO = new GameObject("FooterHintText", typeof(TextMeshProUGUI));
            hintGO.transform.SetParent(panelRoot.transform, false);
            RectTransform hintRect = hintGO.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0.05f, 0.005f);
            hintRect.anchorMax = new Vector2(0.95f, 0.035f);
            hintRect.offsetMin = Vector2.zero;
            hintRect.offsetMax = Vector2.zero;
            TextMeshProUGUI hintTMP = hintGO.GetComponent<TextMeshProUGUI>();
            hintTMP.text = "[A / D / Panah]: Geser Halaman   |   [Esc]: Tutup Materi";
            hintTMP.fontSize = 14;
            hintTMP.alignment = TextAlignmentOptions.Center;
            hintTMP.color = new Color(0.7f, 0.8f, 0.95f);

            GameObject closeBtnGO = new GameObject("CloseButton", typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(panelRoot.transform, false);
            RectTransform closeRect = closeBtnGO.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.36f, 0.04f);
            closeRect.anchorMax = new Vector2(0.64f, 0.09f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;
            closeBtnGO.GetComponent<Image>().color = new Color(0.9f, 0.15f, 0.3f);
            Button closeBtn = closeBtnGO.GetComponent<Button>();

            GameObject closeLabelGO = new GameObject("Label", typeof(TextMeshProUGUI));
            closeLabelGO.transform.SetParent(closeBtnGO.transform, false);
            RectTransform clRect = closeLabelGO.GetComponent<RectTransform>();
            clRect.anchorMin = Vector2.zero;
            clRect.anchorMax = Vector2.one;
            clRect.offsetMin = Vector2.zero;
            clRect.offsetMax = Vector2.zero;
            TextMeshProUGUI clTMP = closeLabelGO.GetComponent<TextMeshProUGUI>();
            clTMP.text = "<b>[ESC] TUTUP MATERI</b>";
            clTMP.fontSize = 18;
            clTMP.alignment = TextAlignmentOptions.Center;
            clTMP.color = Color.white;

            var studyUI = canvasGO.AddComponent<GeometryStudyGuideUI>();
            SerializedObject so = new SerializedObject(studyUI);
            so.FindProperty("canvas").objectReferenceValue = canvas;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("mainPanel").objectReferenceValue = panelRoot;
            so.FindProperty("headerTitleText").objectReferenceValue = titleTMP;
            so.FindProperty("closeButtonLabel").objectReferenceValue = clTMP;
            so.FindProperty("shapeTitleText").objectReferenceValue = nameTMP;
            so.FindProperty("shapePropertiesText").objectReferenceValue = descTMP;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("pageImageDisplay").objectReferenceValue = pageImg;
            so.FindProperty("prevShapeButton").objectReferenceValue = prevBtn;
            so.FindProperty("nextShapeButton").objectReferenceValue = nextBtn;
            so.FindProperty("paginationText").objectReferenceValue = pageTMP;
            so.FindProperty("footerHintText").objectReferenceValue = hintTMP;
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static TutorialNpc SetupSingleNPC(
            string name,
            Vector3 pos,
            GameObject prefab,
            string header,
            string[] pages,
            string idMateri = "",
            string judulMateri = "",
            int studyPhaseIndex = 0,
            string spritePath = "")
        {
            GameObject npc = GameObject.Find(name);
            if (npc == null && prefab != null)
            {
                npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                npc.name = name;
            }
            else if (npc == null)
            {
                npc = new GameObject(name);
            }

            npc.transform.position = pos;

            var tutorial = GetOrAddComponent<TutorialNpc>(npc);
            SerializedObject soNpc = new SerializedObject(tutorial);
            soNpc.FindProperty("npcTitle").stringValue = header;

            SerializedProperty pagesProp = soNpc.FindProperty("pages");
            int count = pages != null ? pages.Length : 0;
            pagesProp.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                string pTitle = (i == 0) ? "Ikhtisar Panduan" : (i == 1 ? "Target Bangunan" : "Petunjuk & Tips");
                SerializedProperty elem = pagesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("pageTitle").stringValue = pTitle;
                elem.FindPropertyRelative("pageContent").stringValue = pages[i];
            }

            if (!string.IsNullOrEmpty(spritePath))
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                SerializedProperty spMat = soNpc.FindProperty("studyMaterial");
                if (spMat != null)
                {
                    spMat.FindPropertyRelative("idMateri").stringValue = idMateri;
                    spMat.FindPropertyRelative("judulMateri").stringValue = judulMateri;
                    spMat.FindPropertyRelative("jumlahHalaman").intValue = 1;
                    spMat.FindPropertyRelative("tombolGeserKiriKanan").boolValue = false;
                    spMat.FindPropertyRelative("masukKeJurnal").boolValue = true;
                    SerializedProperty pagesArr = spMat.FindPropertyRelative("gambarHalaman");
                    pagesArr.arraySize = 1;
                    pagesArr.GetArrayElementAtIndex(0).objectReferenceValue = sp;
                }
                soNpc.FindProperty("studyPhaseIndex").intValue = studyPhaseIndex;
                soNpc.FindProperty("showStudyMaterialOnly").boolValue = false;
            }

            soNpc.ApplyModifiedProperties();
            EditorUtility.SetDirty(tutorial);

            return tutorial;
        }

        private static Mesh EnsureCastleArchDoorMesh(string meshName, float halfWidth, float springHeight, float zOffset)
        {
            const string meshDir = "Assets/Assets/Meshes/Chapter3Revisi";
            EnsureDirectory(meshDir);
            string meshPath = $"{meshDir}/{meshName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            Mesh mesh = existing != null ? existing : new Mesh();

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float totalHeight = springHeight + halfWidth;
            int archSegments = 20;

            Vector2 ToUv(float x, float y) => new Vector2((x / (halfWidth * 2f)) + 0.5f, Mathf.Clamp01(y / totalHeight));

            void AddTriWithUv(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), Vector3.back) < 0f)
                {
                    (b, c) = (c, b);
                }
                int startIdx = verts.Count;
                verts.Add(a); uvs.Add(ToUv(a.x, a.y));
                verts.Add(b); uvs.Add(ToUv(b.x, b.y));
                verts.Add(c); uvs.Add(ToUv(c.x, c.y));
                tris.Add(startIdx);
                tris.Add(startIdx + 1);
                tris.Add(startIdx + 2);
            }

            // Persegi panjang bagian bawah sampai batas lengkungan
            Vector3 bl = new Vector3(-halfWidth, 0f, zOffset);
            Vector3 br = new Vector3(halfWidth, 0f, zOffset);
            Vector3 ml = new Vector3(-halfWidth, springHeight, zOffset);
            Vector3 mr = new Vector3(halfWidth, springHeight, zOffset);
            AddTriWithUv(bl, mr, br);
            AddTriWithUv(bl, ml, mr);

            // Busur setengah lingkaran bagian atas pintu
            Vector3 archCenter = new Vector3(0f, springHeight, zOffset);
            for (int i = 0; i < archSegments; i++)
            {
                float a0 = (i / (float)archSegments) * Mathf.PI;
                float a1 = ((i + 1) / (float)archSegments) * Mathf.PI;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * halfWidth, springHeight + Mathf.Sin(a0) * halfWidth, zOffset);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * halfWidth, springHeight + Mathf.Sin(a1) * halfWidth, zOffset);
                AddTriWithUv(archCenter, p1, p0);
            }

            mesh.Clear();
            mesh.name = meshName;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static Material EnsureTransparentUnlitMaterial(string matPath, Texture2D tex, Color tint)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Material mat = existing != null ? existing : new Material(shader);

            if (mat.shader != shader && shader != null) mat.shader = shader;

            // Konfigurasi mode Transparent di URP Unlit
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            EnsureDirectory(System.IO.Path.GetDirectoryName(matPath).Replace("\\", "/"));
            if (existing == null) AssetDatabase.CreateAsset(mat, matPath);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject SetupPortalToChapter4(Vector3 pos)
        {
            GameObject oldPortal = GameObject.Find("Portal_To_SC_Chapter4-Revisi");
            if (oldPortal != null)
            {
                Object.DestroyImmediate(oldPortal);
            }

            GameObject portal = new GameObject("Portal_To_SC_Chapter4-Revisi");
            portal.transform.position = pos;
            portal.transform.rotation = Quaternion.identity;
            portal.transform.localScale = Vector3.one;

            // Trigger collider menjorok ke depan ambang pintu agar player langsung terdeteksi saat melangkah masuk
            var col = GetOrAddComponent<BoxCollider>(portal);
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.5f, -0.60f);
            col.size = new Vector3(2.4f, 3.0f, 1.5f);

            // Pastikan tekstur pusaran portal terbaca dengan alpha transparan
            const string vortexTexPath = "Assets/Assets/Textures/Chapter3/Tex_CastlePortalVortex.png";
            TextureImporter ti = AssetImporter.GetAtPath(vortexTexPath) as TextureImporter;
            if (ti != null)
            {
                bool changed = false;
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
            Texture2D vortexTex = AssetDatabase.LoadAssetAtPath<Texture2D>(vortexTexPath);

            // Material batu lengkung & lorong gelap portal
            Material stoneMatA = EnsureMaterial("Assets/Assets/Materials/Mat_Castle_ArchStoneA.mat", new Color(0.64f, 0.56f, 0.46f, 1f));
            Material stoneMatB = EnsureMaterial("Assets/Assets/Materials/Mat_Castle_ArchStoneB.mat", new Color(0.54f, 0.46f, 0.37f, 1f));
            Material mortarMat = EnsureMaterial("Assets/Assets/Materials/Mat_Castle_ArchMortar.mat", new Color(0.32f, 0.27f, 0.22f, 1f));
            Material portalVoidMat = EnsureMaterial("Assets/Assets/Materials/Mat_Castle_PortalVoid.mat", new Color(0.03f, 0.015f, 0.09f, 1f));
            Material portalVortexMat = EnsureTransparentUnlitMaterial("Assets/Assets/Materials/Mat_Castle_PortalVortex.mat", vortexTex, Color.white);

            GameObject visualRoot = new GameObject("Door_Visual");
            visualRoot.transform.SetParent(portal.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            // 1. Latar Belakang Pintu Lengkung Gelap (void antardimensi berbentuk kubah melengkung)
            const float innerHalfW = 1.15f;
            const float springH = 1.50f;
            Mesh archVoidMesh = EnsureCastleArchDoorMesh("Mesh_CastleArchDoorway", innerHalfW, springH, 0f);
            GameObject archVoidGo = new GameObject("Door_Arch_Backdrop");
            archVoidGo.transform.SetParent(visualRoot.transform, false);
            archVoidGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            archVoidGo.AddComponent<MeshFilter>().sharedMesh = archVoidMesh;
            archVoidGo.AddComponent<MeshRenderer>().sharedMaterial = portalVoidMat;

            // Lapisan tekstur pusaran lengkung pas di dalam bukaan pintu agar seluruh bingkai lengkung penuh nuansa portal
            GameObject archVortexBase = new GameObject("Door_Arch_VortexBase");
            archVortexBase.transform.SetParent(visualRoot.transform, false);
            archVortexBase.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            archVortexBase.AddComponent<MeshFilter>().sharedMesh = archVoidMesh;
            archVortexBase.AddComponent<MeshRenderer>().sharedMaterial = portalVortexMat;

            // 2. Pusaran Portal Ungu-Biru Berputar di Tengah Gerbang (sesuai gambar 3)
            GameObject vortexDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vortexDisc.name = "Portal_Vortex_Disc";
            vortexDisc.transform.SetParent(visualRoot.transform, false);
            vortexDisc.transform.localPosition = new Vector3(0f, 1.38f, -0.06f);
            vortexDisc.transform.localScale = new Vector3(2.26f, 2.26f, 1f);
            vortexDisc.GetComponent<Renderer>().sharedMaterial = portalVortexMat;
            vortexDisc.AddComponent<CastlePortalVortexSpinner>();

            // 3. Bingkai Batu Gerbang Lengkung (Stone Archway & Jamb Pillars seperti gambar 2)
            GameObject stoneFrame = new GameObject("Arch_Stone_Frame");
            stoneFrame.transform.SetParent(visualRoot.transform, false);
            stoneFrame.transform.localPosition = Vector3.zero;

            // Pilar batu kiri & kanan (4 blok batu bertingkat tiap sisi)
            int jambRows = 4;
            float rowH = springH / jambRows;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int r = 0; r < jambRows; r++)
                {
                    bool alt = ((r + (side > 0 ? 1 : 0)) % 2) == 0;
                    float w = alt ? 0.50f : 0.44f;
                    float depth = alt ? 0.44f : 0.38f;
                    float xPos = side * (innerHalfW + w * 0.45f);
                    float yPos = (r + 0.5f) * rowH;

                    GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name = $"JambStone_{(side < 0 ? "L" : "R")}_{r}";
                    block.transform.SetParent(stoneFrame.transform, false);
                    block.transform.localPosition = new Vector3(xPos, yPos, -0.08f);
                    block.transform.localScale = new Vector3(w, rowH * 0.94f, depth);
                    block.GetComponent<Renderer>().sharedMaterial = alt ? stoneMatA : stoneMatB;
                }
            }

            // Blok lengkung batu (Voussoirs + Keystone di puncak lengkungan)
            int archStoneCount = 9;
            float archMidRadius = innerHalfW + 0.24f;
            float archThickness = 0.48f;
            float arcLenPerBlock = (Mathf.PI * archMidRadius) / archStoneCount;
            for (int i = 0; i < archStoneCount; i++)
            {
                float t = (i + 0.5f) / archStoneCount;
                float angRad = t * Mathf.PI;
                bool isKeystone = (i == archStoneCount / 2);

                float rCenter = isKeystone ? archMidRadius + 0.04f : archMidRadius;
                float x = Mathf.Cos(angRad) * rCenter;
                float y = springH + Mathf.Sin(angRad) * rCenter;
                float zRotDeg = (angRad * Mathf.Rad2Deg) - 90f;

                GameObject archBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                archBlock.name = isKeystone ? "ArchStone_Keystone" : $"ArchStone_{i}";
                archBlock.transform.SetParent(stoneFrame.transform, false);
                archBlock.transform.localPosition = new Vector3(x, y, isKeystone ? -0.11f : -0.08f);
                archBlock.transform.localRotation = Quaternion.Euler(0f, 0f, zRotDeg);
                archBlock.transform.localScale = new Vector3(
                    arcLenPerBlock * (isKeystone ? 1.06f : 0.96f),
                    archThickness * (isKeystone ? 1.18f : 1.0f),
                    isKeystone ? 0.50f : 0.42f
                );
                archBlock.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? stoneMatA : stoneMatB;
            }

            // Lapisan mortar gelap tipis di belakang blok batu agar tidak ada celah cahaya
            Mesh outerMortarArch = EnsureCastleArchDoorMesh("Mesh_CastleArchMortarBacking", innerHalfW + 0.34f, springH, 0f);
            GameObject mortarGo = new GameObject("Arch_Mortar_Backing");
            mortarGo.transform.SetParent(stoneFrame.transform, false);
            mortarGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            mortarGo.AddComponent<MeshFilter>().sharedMesh = outerMortarArch;
            mortarGo.AddComponent<MeshRenderer>().sharedMaterial = mortarMat;

            // Hapus collider fisik pada seluruh mesh visual agar player tidak terhalang saat melangkah masuk portal
            StripAllColliders(visualRoot);

            var trans = GetOrAddComponent<SceneTransitionTrigger>(portal);
            SerializedObject transSo = new SerializedObject(trans);
            SerializedProperty sceneProp = transSo.FindProperty("targetSceneName");
            if (sceneProp != null) sceneProp.stringValue = "SC_Chapter4-Revisi";
            transSo.ApplyModifiedProperties();

            portal.SetActive(false); // Awalnya nonaktif hingga istana selesai dibangun
            return portal;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static GameObject GetOrCreateChild(GameObject parent, string name)
        {
            Transform tr = parent.transform.Find(name);
            if (tr != null) return tr.gameObject;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static void SetListProperty<T>(SerializedProperty listProp, List<T> items) where T : Object
        {
            if (listProp == null || items == null) return;
            listProp.ClearArray();
            for (int i = 0; i < items.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
