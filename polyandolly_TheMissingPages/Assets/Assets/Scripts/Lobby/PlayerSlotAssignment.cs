using System;
using System.Collections.Generic;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.Lobby
{
    public enum SlotMoveResult
    {
        Moved,
        Blocked,   // slot tujuan sudah terisi (R2)
        NoChange   // sudah di tepi atau chip tidak dikenal
    }

    public enum SlotBackResult
    {
        UnreadiedOnly, // R10: B menarik Ready dulu
        ExitRequested, // R10: tidak sedang Ready, keluar dari layar
        Unknown
    }

    /// <summary>
    /// Logika murni (tanpa UI) pembagian slot Poly / Olly di Join Manager.
    /// Aturan R1-R10:
    ///  R1 tengah->kiri = Poly, tengah->kanan = Olly.
    ///  R2 satu slot hanya satu chip, slot terisi menolak.
    ///  R3 pemilik slot harus geser ke tengah supaya slot kosong.
    ///  R4 bisa bertukar tempat (lewat tengah).
    ///  R5 satu perangkat = satu chip.
    ///  R6 Ready hanya aktif kalau chip ada di slot.
    ///  R7 mulai game bila kedua slot terisi dan keduanya Ready.
    ///  R8 geser setelah Ready membatalkan Ready.
    ///  R9 chip dicabut: slot kosong dan Ready semua direset.
    ///  R10 Back menarik Ready dulu, jika tidak Ready baru keluar.
    /// </summary>
    public class PlayerSlotAssignment
    {
        private readonly List<DeviceChip> _chips = new List<DeviceChip>();

        public IReadOnlyList<DeviceChip> Chips => _chips;

        public DeviceChip PolyChip { get; private set; }
        public DeviceChip OllyChip { get; private set; }

        /// <summary>Dipanggil setiap ada perubahan state (geser, Ready, chip masuk/keluar).</summary>
        public event Action OnChanged;
        /// <summary>Dipanggil saat sebuah chip ditolak masuk ke slot yang penuh (untuk bunyi/getar).</summary>
        public event Action<DeviceChip> OnMoveBlocked;
        /// <summary>Dipanggil saat kedua slot terisi dan kedua chip Ready.</summary>
        public event Action OnReadyToStart;

        public bool CanStart =>
            PolyChip != null && OllyChip != null && PolyChip.IsReady && OllyChip.IsReady;

        public DeviceChip Find(string chipId)
        {
            for (int i = 0; i < _chips.Count; i++)
            {
                if (_chips[i].Id == chipId) return _chips[i];
            }
            return null;
        }

        /// <summary>R5: chip dengan Id yang sama tidak boleh ditambah dua kali.</summary>
        public bool AddChip(DeviceChip chip)
        {
            if (chip == null || Find(chip.Id) != null) return false;
            chip.Location = ChipLocation.Center;
            chip.IsReady = false;
            _chips.Add(chip);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>R9: chip dicabut, slot kosong, Ready semua direset.</summary>
        public bool RemoveChip(string chipId)
        {
            var chip = Find(chipId);
            if (chip == null) return false;

            if (PolyChip == chip) PolyChip = null;
            if (OllyChip == chip) OllyChip = null;
            _chips.Remove(chip);
            ClearAllReady();
            OnChanged?.Invoke();
            return true;
        }

        public SlotMoveResult MoveLeft(string chipId)
        {
            var chip = Find(chipId);
            if (chip == null) return SlotMoveResult.NoChange;

            switch (chip.Location)
            {
                case ChipLocation.Center:
                    return TryEnterSlot(chip, ChipLocation.Poly);
                case ChipLocation.Olly:
                    return LeaveToCenter(chip);
                default:
                    return SlotMoveResult.NoChange;
            }
        }

        public SlotMoveResult MoveRight(string chipId)
        {
            var chip = Find(chipId);
            if (chip == null) return SlotMoveResult.NoChange;

            switch (chip.Location)
            {
                case ChipLocation.Center:
                    return TryEnterSlot(chip, ChipLocation.Olly);
                case ChipLocation.Poly:
                    return LeaveToCenter(chip);
                default:
                    return SlotMoveResult.NoChange;
            }
        }

        /// <summary>R6: Ready hanya jika chip berada di Poly atau Olly.</summary>
        public bool PressReady(string chipId)
        {
            var chip = Find(chipId);
            if (chip == null || chip.Location == ChipLocation.Center) return false;
            if (chip.IsReady) return false;

            chip.IsReady = true;
            OnChanged?.Invoke();
            if (CanStart) OnReadyToStart?.Invoke();
            return true;
        }

        /// <summary>R10: B menarik Ready dulu, kalau tidak Ready berarti minta keluar.</summary>
        public SlotBackResult PressBack(string chipId)
        {
            var chip = Find(chipId);
            if (chip == null) return SlotBackResult.Unknown;

            if (chip.IsReady)
            {
                chip.IsReady = false;
                OnChanged?.Invoke();
                return SlotBackResult.UnreadiedOnly;
            }
            return SlotBackResult.ExitRequested;
        }

        /// <summary>Mengosongkan semua slot dan Ready, chip kembali ke tengah (chip tetap terdaftar).</summary>
        public void ResetPlacement()
        {
            PolyChip = null;
            OllyChip = null;
            for (int i = 0; i < _chips.Count; i++)
            {
                _chips[i].Location = ChipLocation.Center;
                _chips[i].IsReady = false;
            }
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Menulis hasil ke sesi lama supaya CoopInputManager tidak perlu diubah besar:
        /// Player1 = perangkat kolom Poly, Player2 = perangkat kolom Olly, SelectedPlayerType = Poly.
        /// </summary>
        public bool CommitToSession()
        {
            if (PolyChip == null || OllyChip == null) return false;

            LobbySessionData.SetSession(
                PolyChip.ToJoinedPlayerInfo(0),
                OllyChip.ToJoinedPlayerInfo(1));
            GameData.SelectedPlayerType = PlayerType.Poly;
            return true;
        }

        private SlotMoveResult TryEnterSlot(DeviceChip chip, ChipLocation target)
        {
            DeviceChip occupant = target == ChipLocation.Poly ? PolyChip : OllyChip;
            if (occupant != null && occupant != chip)
            {
                OnMoveBlocked?.Invoke(chip);
                return SlotMoveResult.Blocked;
            }

            chip.Location = target;
            chip.IsReady = false; // R8
            if (target == ChipLocation.Poly) PolyChip = chip; else OllyChip = chip;
            OnChanged?.Invoke();
            return SlotMoveResult.Moved;
        }

        private SlotMoveResult LeaveToCenter(DeviceChip chip)
        {
            if (PolyChip == chip) PolyChip = null;
            if (OllyChip == chip) OllyChip = null;
            chip.Location = ChipLocation.Center;
            chip.IsReady = false; // R8
            OnChanged?.Invoke();
            return SlotMoveResult.Moved;
        }

        private void ClearAllReady()
        {
            for (int i = 0; i < _chips.Count; i++) _chips[i].IsReady = false;
        }
    }
}
