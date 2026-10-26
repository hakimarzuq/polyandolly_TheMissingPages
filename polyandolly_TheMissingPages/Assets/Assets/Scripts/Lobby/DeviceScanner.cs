using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Real-time hardware device monitor utilizing the Unity New Input System API.
    /// Tracks connected keyboards and gamepads, handles hotplugging events,
    /// and notifies listeners whenever hardware state changes.
    /// </summary>
    [DisallowMultipleComponent]
    public class DeviceScanner : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool logDeviceChanges = true;

        /// <summary>
        /// Triggered whenever an individual device status changes (Connected, Disconnected, Reconnected, Removed).
        /// </summary>
        public event Action<InputDevice, InputDeviceChange> OnDeviceStatusChanged;

        /// <summary>
        /// Triggered whenever the overall device roster is refreshed.
        /// </summary>
        public event Action OnDevicesUpdated;

        public bool HasKeyboard => Keyboard.current != null;
        public IReadOnlyList<Gamepad> ConnectedGamepads => Gamepad.all;
        public int ConnectedGamepadCount => Gamepad.all.Count;

        private void OnEnable()
        {
            InputSystem.onDeviceChange += HandleDeviceChange;
            RefreshDevices();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= HandleDeviceChange;
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (logDeviceChanges)
            {
                Debug.Log($"<color=cyan>[DeviceScanner]</color> Device event: <b>{device.displayName}</b> (ID: {device.deviceId}) -> <i>{change}</i>");
            }

            OnDeviceStatusChanged?.Invoke(device, change);
            OnDevicesUpdated?.Invoke();
        }

        /// <summary>
        /// Manually triggers a device refresh and fires update notifications.
        /// </summary>
        public void RefreshDevices()
        {
            OnDevicesUpdated?.Invoke();
        }

        /// <summary>
        /// Generates a human-readable list of currently connected input devices for UI display.
        /// </summary>
        public string GetDeviceSummaryText()
        {
            var sb = new StringBuilder();

            // Keyboard status
            if (HasKeyboard)
            {
                sb.AppendLine("• Keyboard: <color=#A3E635>Connected</color> (Dual-Profile Ready)");
            }
            else
            {
                sb.AppendLine("• Keyboard: <color=#F87171>None Detected</color>");
            }

            // Gamepad status
            int count = ConnectedGamepadCount;
            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    Gamepad pad = ConnectedGamepads[i];
                    string padName = pad != null ? pad.displayName : "Unknown Gamepad";
                    int id = pad != null ? pad.deviceId : -1;
                    sb.AppendLine($"• Controller {i + 1}: <color=#38BDF8>{padName}</color> (ID: {id})");
                }
            }
            else
            {
                sb.AppendLine("• Controllers: <color=#94A3B8>None Connected</color>");
            }

            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// Checks if a specific gamepad device ID is currently present in Gamepad.all.
        /// </summary>
        public bool IsGamepadConnected(int deviceId)
        {
            foreach (var pad in Gamepad.all)
            {
                if (pad != null && pad.deviceId == deviceId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
