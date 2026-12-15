using UnityEngine;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Resets persistent static state upon entering Play Mode in the Unity Editor.
    /// Fixes static data leakage when 'Enter Play Mode Options' has Domain Reload disabled.
    /// </summary>
    internal static class PlayModeStateReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 1. Reset Lobby Session so previous Play runs never leak active sessions
            LobbySessionData.Clear(); // HasSession = false

            // 2. Reset persistent menu character selection
            GameData.Reset(); // HasSelectedFromMenu = false

            // 3. Reset singletons so destroyed C++ objects are not kept across Play runs
            Player.OllyController.ResetInstance();
            Player.OllyTelekinesis.ResetInstance();
            Cameras.DynamicSplitScreen.ResetInstance();
            Chapter1.BridgePatching.GeometricShapeInspectorUI.ResetDiscoveredShapes();
            Chapter1.StudyMonument.StudyJournalManager.ResetStaticState();
            Chapter1.StudyMonument.GeometryStudyGuideUI.ResetStaticState();
            PolyAndOlly.UI.TutorialGuideUI.ResetStaticState();
            PlayerActionMapping.ResetStaticState();

            Debug.Log("<color=cyan>[PlayModeStateReset]</color> Successfully reset all static session and singleton states on entering Play Mode.");
        }
    }
}
