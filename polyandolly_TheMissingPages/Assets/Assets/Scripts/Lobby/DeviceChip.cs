using UnityEngine;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Lokasi sebuah chip perangkat di layar Join Manager (3 kolom).
    /// </summary>
    public enum ChipLocation
    {
        Center,
        Poly,
        Olly
    }

    /// <summary>
    /// Satu perangkat input yang tampil sebagai chip di Join Manager.
    /// Keyboard dihitung 2 chip (WASD dan Arrow), tiap gamepad 1 chip.
    /// Data murni tanpa referensi UI sehingga mudah diuji.
    /// </summary>
    public class DeviceChip
    {
        public const int KeyboardDeviceId = -1;

        public string Id { get; }
        public InputSourceType SourceType { get; }
        public int DeviceId { get; }
        public string DisplayName { get; }

        public ChipLocation Location { get; internal set; } = ChipLocation.Center;
        public bool IsReady { get; internal set; }

        public DeviceChip(InputSourceType sourceType, int deviceId, string displayName)
        {
            SourceType = sourceType;
            DeviceId = deviceId;
            DisplayName = displayName;
            Id = BuildId(sourceType, deviceId);
        }

        public bool IsGamepad => SourceType == InputSourceType.GamepadDevice;

        public static string BuildId(InputSourceType sourceType, int deviceId)
        {
            return sourceType == InputSourceType.GamepadDevice
                ? $"gp{deviceId}"
                : (sourceType == InputSourceType.KeyboardProfile1 ? "kb1" : "kb2");
        }

        public static DeviceChip CreateKeyboard(InputSourceType profile)
        {
            string name = profile == InputSourceType.KeyboardProfile1 ? "Keyboard WASD" : "Keyboard Arrow";
            return new DeviceChip(profile, KeyboardDeviceId, name);
        }

        public static DeviceChip CreateGamepad(int deviceId, string displayName)
        {
            return new DeviceChip(InputSourceType.GamepadDevice, deviceId, displayName);
        }

        /// <summary>
        /// Mengubah chip menjadi JoinedPlayerInfo yang dipakai CoopInputManager.
        /// </summary>
        public JoinedPlayerInfo ToJoinedPlayerInfo(int playerIndex)
        {
            Gamepad pad = null;
            if (IsGamepad)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (Gamepad.all[i].deviceId == DeviceId)
                    {
                        pad = Gamepad.all[i];
                        break;
                    }
                }
            }
            return new JoinedPlayerInfo(playerIndex, SourceType, DeviceId, DisplayName, pad);
        }
    }
}
