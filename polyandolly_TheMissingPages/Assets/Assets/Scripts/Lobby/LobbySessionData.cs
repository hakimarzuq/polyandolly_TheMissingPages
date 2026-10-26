using System;
using UnityEngine;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Static session repository carrying joined player input mappings across scenes
    /// (from Lobby -> CharacterSelectScene -> Gameplay Scenes).
    /// Survives scene transitions automatically without requiring DontDestroyOnLoad GameObjects.
    /// </summary>
    public static class LobbySessionData
    {
        public static JoinedPlayerInfo Player1 { get; private set; }
        public static JoinedPlayerInfo Player2 { get; private set; }
        public static bool HasSession { get; private set; } = false;

        public static event Action OnSessionUpdated;

        /// <summary>
        /// Stores the two joined players' profile & device configurations.
        /// </summary>
        public static void SetSession(JoinedPlayerInfo p1, JoinedPlayerInfo p2)
        {
            Player1 = p1;
            Player2 = p2;
            HasSession = (p1 != null && p2 != null);

            Debug.Log($"<color=cyan>[LobbySessionData]</color> Session stored! " +
                      $"P1: {p1?.GetProfileDisplayName()} | P2: {p2?.GetProfileDisplayName()}");

            OnSessionUpdated?.Invoke();
        }

        /// <summary>
        /// Clears the active session.
        /// </summary>
        public static void Clear()
        {
            Player1 = null;
            Player2 = null;
            HasSession = false;
            OnSessionUpdated?.Invoke();
        }
    }
}
