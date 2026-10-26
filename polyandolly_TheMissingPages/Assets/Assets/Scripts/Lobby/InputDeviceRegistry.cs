using System;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Menyinkronkan daftar chip pada PlayerSlotAssignment dengan perangkat nyata.
    /// - 2 chip keyboard (WASD dan Arrow) selalu ada.
    /// - 1 chip per gamepad, identitas memakai deviceId (bukan index Gamepad.all).
    /// Berlangganan InputSystem.onDeviceChange selama Attach() aktif (R9).
    /// </summary>
    public class InputDeviceRegistry : IDisposable
    {
        private PlayerSlotAssignment _assignment;
        private bool _attached;

        public void Attach(PlayerSlotAssignment assignment)
        {
            if (assignment == null) throw new ArgumentNullException(nameof(assignment));
            Detach();

            _assignment = assignment;
            _attached = true;
            InputSystem.onDeviceChange += HandleDeviceChange;
            Sync();
        }

        public void Detach()
        {
            if (_attached)
            {
                InputSystem.onDeviceChange -= HandleDeviceChange;
                _attached = false;
            }
            _assignment = null;
        }

        public void Dispose() => Detach();

        /// <summary>Menyamakan chip dengan perangkat yang terpasang saat ini.</summary>
        public void Sync()
        {
            if (_assignment == null) return;

            EnsureChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));
            EnsureChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile2));

            var present = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var pad = Gamepad.all[i];
                var chip = DeviceChip.CreateGamepad(pad.deviceId, $"Gamepad {i + 1}");
                present.Add(chip.Id);
                EnsureChip(chip);
            }

            // Buang chip gamepad yang sudah tidak ada.
            var toRemove = new System.Collections.Generic.List<string>();
            foreach (var c in _assignment.Chips)
            {
                if (c.IsGamepad && !present.Contains(c.Id)) toRemove.Add(c.Id);
            }
            foreach (var id in toRemove) _assignment.RemoveChip(id);
        }

        private void EnsureChip(DeviceChip chip)
        {
            if (_assignment.Find(chip.Id) == null) _assignment.AddChip(chip);
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad)) return;

            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                case InputDeviceChange.Reconnected:
                    Sync();
                    break;
            }
        }
    }
}
