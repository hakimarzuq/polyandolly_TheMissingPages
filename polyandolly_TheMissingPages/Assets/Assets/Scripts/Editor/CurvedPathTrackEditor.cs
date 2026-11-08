using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Custom Inspector & Scene GUI Editor untuk CurvedPathTrack.
    /// Memungkinkan pengembang menggeser waypoint rel langsung di Scene View (naik/turun Y, kiri/kanan X, maju/mundur Z)
    /// dengan pembaruan garis rel (LineRenderer) dan posisi gerbang secara instan.
    /// </summary>
    [CustomEditor(typeof(CurvedPathTrack))]
    public class CurvedPathTrackEditor : UnityEditor.Editor
    {
        private CurvedPathTrack _track;

        private void OnEnable()
        {
            _track = (CurvedPathTrack)target;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Trackline Editor Tools", EditorStyles.boldLabel);

            if (GUILayout.Button("Re-Bake & Refresh Track Lines", GUILayout.Height(30)))
            {
                Undo.RecordObject(_track, "Re-Bake Track Lines");
                _track.BakePath();
                _track.EnsureVisualTrackLines();
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Add Waypoint At End", GUILayout.Height(25)))
            {
                AddWaypointAtEnd();
            }

            if (GUILayout.Button("Snap All Gates to Track", GUILayout.Height(30)))
            {
                SnapGatesToTrack();
            }
        }

        private void OnSceneGUI()
        {
            if (_track == null || _track.Waypoints == null) return;

            var waypoints = _track.Waypoints;
            for (int i = 0; i < waypoints.Count; i++)
            {
                Transform wp = waypoints[i];
                if (wp == null) continue;

                // Gambar label nama waypoint
                Handles.color = Color.cyan;
                Handles.Label(wp.position + Vector3.up * 1.5f, $"WP_{i} ({wp.position.y:F1}m)");

                // Gambar sphere kecil di titik waypoint
                Handles.color = Color.yellow;
                Handles.SphereHandleCap(0, wp.position, Quaternion.identity, 0.8f, EventType.Repaint);

                // Position handle untuk geser naik/turun/kiri/kanan
                EditorGUI.BeginChangeCheck();
                Vector3 newPos = Handles.PositionHandle(wp.position, wp.rotation);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(wp, $"Move Waypoint {i}");
                    wp.position = newPos;
                    _track.BakePath();
                    _track.EnsureVisualTrackLines();
                }
            }
        }

        private void AddWaypointAtEnd()
        {
            var waypoints = _track.Waypoints;
            Vector3 spawnPos = _track.transform.position;
            Quaternion spawnRot = Quaternion.identity;

            if (waypoints.Count > 0 && waypoints[waypoints.Count - 1] != null)
            {
                var last = waypoints[waypoints.Count - 1];
                spawnPos = last.position + last.forward * 20f;
                spawnRot = last.rotation;
            }

            var newWpGO = new GameObject($"Waypoint_{waypoints.Count}");
            newWpGO.transform.SetParent(_track.transform);
            newWpGO.transform.position = spawnPos;
            newWpGO.transform.rotation = spawnRot;

            Undo.RegisterCreatedObjectUndo(newWpGO, "Add Waypoint");
            Undo.RecordObject(_track, "Add Waypoint to Track");
            waypoints.Add(newWpGO.transform);

            _track.BakePath();
            _track.EnsureVisualTrackLines();
            SceneView.RepaintAll();
        }

        private void SnapGatesToTrack()
        {
            var gates = UnityEngine.Object.FindObjectsByType<BangunRuangGateRow>(FindObjectsSortMode.None);
            if (gates == null || gates.Length == 0) return;

            Undo.RecordObjects(gates, "Snap Gates to Track");
            foreach (var gate in gates)
            {
                if (gate.AssociatedTrack == _track && gate.TrackProgressOnTrack >= 0f)
                {
                    Vector3 pt = _track.GetPointOnTrack(gate.TrackProgressOnTrack, 1, out Vector3 forwardDir);
                    gate.transform.position = pt;
                    gate.transform.rotation = Quaternion.LookRotation(forwardDir, Vector3.up);
                }
            }
            SceneView.RepaintAll();
            Debug.Log($"<color=lime>[CurvedPathTrackEditor]</color> Menyelaraskan posisi gerbang mengikuti kurva rel.");
        }
    }
}
