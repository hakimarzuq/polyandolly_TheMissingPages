using System;
using PolyAndOlly.Player;
using UnityEngine;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Static data bridge persisting player character selection and session configuration across scenes.
    /// Does not inherit from MonoBehaviour and survives scene transitions automatically.
    /// </summary>
    public static class GameData
    {
        public const string CharacterPoly = "Poly";
        public const string CharacterOlly = "Olly";

        private static string _selectedCharacter = CharacterPoly;
        private static bool _hasSelectedFromMenu = false;

        /// <summary>
        /// Event fired whenever the selected character changes.
        /// </summary>
        public static event Action<string> OnCharacterChanged;

        /// <summary>
        /// The currently selected character name ("Poly" or "Olly").
        /// Defaults to "Poly" if never explicitly assigned, ensuring direct scene testing won't fail.
        /// </summary>
        public static string SelectedCharacter
        {
            get => string.IsNullOrEmpty(_selectedCharacter) ? CharacterPoly : _selectedCharacter;
            set
            {
                string sanitized = NormalizeName(value);
                _hasSelectedFromMenu = true;
                if (_selectedCharacter != sanitized)
                {
                    _selectedCharacter = sanitized;
                    OnCharacterChanged?.Invoke(_selectedCharacter);
                }
            }
        }

        /// <summary>
        /// Gets or sets the selected character using the strongly-typed PlayerType enum.
        /// </summary>
        public static PlayerType SelectedPlayerType
        {
            get => IsOlly ? PlayerType.Olly : PlayerType.Poly;
            set => SelectedCharacter = (value == PlayerType.Olly) ? CharacterOlly : CharacterPoly;
        }

        /// <summary>
        /// True if Poly is the currently selected character.
        /// </summary>
        public static bool IsPoly => string.Equals(SelectedCharacter, CharacterPoly, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// True if Olly is the currently selected character.
        /// </summary>
        public static bool IsOlly => string.Equals(SelectedCharacter, CharacterOlly, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Indicates whether the selection was explicitly set by the Character Select menu (false if loaded directly in Editor).
        /// </summary>
        public static bool HasSelectedFromMenu
        {
            get => _hasSelectedFromMenu;
            set => _hasSelectedFromMenu = value;
        }

        /// <summary>
        /// Selects Poly as the active playable character.
        /// </summary>
        public static void SelectPoly()
        {
            _hasSelectedFromMenu = true;
            SelectedCharacter = CharacterPoly;
        }

        /// <summary>
        /// Selects Olly as the active playable character.
        /// </summary>
        public static void SelectOlly()
        {
            _hasSelectedFromMenu = true;
            SelectedCharacter = CharacterOlly;
        }

        /// <summary>
        /// Resets the persistent state back to initial defaults.
        /// </summary>
        public static void Reset()
        {
            _selectedCharacter = CharacterPoly;
            _hasSelectedFromMenu = false;
        }

        private static string NormalizeName(string name)
        {
            if (string.Equals(name, CharacterOlly, StringComparison.OrdinalIgnoreCase))
            {
                return CharacterOlly;
            }
            return CharacterPoly;
        }
    }
}
