using UnityEngine;
using System.Collections.Generic;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Controller grid 32x16 = 512 balok, tapi naiknya per GRUP, bukan per balok.
    /// Grid dibagi jadi kotak 2x2 yang rapi (tidak tumpang tindih): 16 grup ke timur x 8 grup ke utara = 128 grup.
    /// Satu grup = 4 balok (2 meter x 2 meter) yang berkedip dan membesar bersamaan, jadi pilarnya lebih lebar dan enak dipijak.
    /// Tiap siklus: minPerCycle/maxPerCycle adalah jumlah BALOK (64-86), dibagi 4 jadi 16-21 grup per siklus (total 64-84 balok, karena 86 tidak habis dibagi 4).
    /// Jarak antar grup minimal 2 sel grup (Manhattan di koordinat grup), jadi antar pilar selalu ada koridor aman selebar satu grup (2 meter).
    /// Siklus berikutnya langsung mulai begitu semua balok kembali diam (idleBetweenCycles = 0).
    /// </summary>
    public class RisingGridController : MonoBehaviour
    {
        public RisingGridBlock[] blocks;
        public int gridLength = 32;
        public int gridWidth = 16;
        public int minPerCycle = 64;
        public int maxPerCycle = 86;
        public float idleBetweenCycles = 0f;
        private float _timer = 3f;
        private bool _cycleActive = false;
        private class Group { public int gx; public int gz; public RisingGridBlock[] members = new RisingGridBlock[4]; }
        private List<Group> BuildGroups()
        {
            var map = new RisingGridBlock[32, 16];
            foreach (var b in blocks) { if (b != null && b.gridX >= 0 && b.gridX < 32 && b.gridZ >= 0 && b.gridZ < 16) map[b.gridX, b.gridZ] = b; }
            var groups = new List<Group>();
            for (int gx = 0; gx < 16; gx++) for (int gz = 0; gz < 8; gz++)
            {
                var g = new Group(); g.gx = gx; g.gz = gz;
                g.members[0] = map[gx * 2, gz * 2];
                g.members[1] = map[gx * 2 + 1, gz * 2];
                g.members[2] = map[gx * 2, gz * 2 + 1];
                g.members[3] = map[gx * 2 + 1, gz * 2 + 1];
                if (g.members[0] != null && g.members[1] != null && g.members[2] != null && g.members[3] != null) groups.Add(g);
            }
            return groups;
        }
        private void Update()
        {
            if (blocks == null || blocks.Length == 0) return;
            if (!_cycleActive)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f) { StartCycle(); _cycleActive = true; }
            }
            else
            {
                bool anyBusy = false;
                foreach (var b in blocks) if (b != null && !b.IsIdle) { anyBusy = true; break; }
                if (!anyBusy) { _cycleActive = false; _timer = idleBetweenCycles; }
            }
        }
        private void StartCycle()
        {
            var groups = BuildGroups();
            if (groups.Count == 0) return;
            int minGroups = minPerCycle / 4;
            int maxGroups = maxPerCycle / 4;
            int targetGroups = Random.Range(minGroups, maxGroups + 1);
            var chosen = new List<Group>();
            int attempts = 0;
            while (chosen.Count < targetGroups && attempts < 1000)
            {
                attempts++;
                var cand = groups[Random.Range(0, groups.Count)];
                if (chosen.Contains(cand)) continue;
                bool tooClose = false;
                foreach (var c in chosen) if (Mathf.Abs(c.gx - cand.gx) + Mathf.Abs(c.gz - cand.gz) < 2) { tooClose = true; break; }
                if (tooClose) continue;
                bool allIdle = true;
                foreach (var m in cand.members) if (m == null || !m.IsIdle) { allIdle = false; break; }
                if (!allIdle) continue;
                chosen.Add(cand);
            }
            foreach (var g in chosen) foreach (var m in g.members) m.StartWarning();
            Debug.Log("[RisingGrid] Siklus baru, grup=" + chosen.Count + ", balok naik=" + (chosen.Count * 4));
        }
    }
}
