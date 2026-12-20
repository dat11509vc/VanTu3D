using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace VanTu.MP1
{
    [Serializable]
    public sealed class CharacterProfile
    {
        internal const int CurrentVersion = 1;
        public const int MaxNameLength = 24;
        public const string Male = "male";
        public const string Female = "female";

        [SerializeField] private int version;
        [SerializeField] private string displayName;
        [SerializeField] private string bodyId;
        [SerializeField] private string hairId;
        [SerializeField] private string outfitId;
        [SerializeField] private string createdUtc;
        [SerializeField] private string updatedUtc;

        public int Version => version;
        public string DisplayName => displayName;
        public string BodyId => bodyId;
        public string HairId => hairId;
        public string OutfitId => outfitId;

        private CharacterProfile() { }

        public static bool TryCreate(string name, string body, string hair, string outfit,
            out CharacterProfile profile)
        {
            profile = null;
            if (!TryNormalizeName(name, out var normalized) || !IsAppearanceValid(body, hair, outfit))
                return false;

            string timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            profile = new CharacterProfile
            {
                version = CurrentVersion,
                displayName = normalized,
                bodyId = body,
                hairId = hair,
                outfitId = outfit,
                createdUtc = timestamp,
                updatedUtc = timestamp
            };
            return true;
        }

        internal bool IsValid()
        {
            return version == CurrentVersion &&
                TryNormalizeName(displayName, out var normalized) && displayName == normalized &&
                IsAppearanceValid(bodyId, hairId, outfitId) &&
                TryReadTimestamp(createdUtc, out var created) &&
                TryReadTimestamp(updatedUtc, out var updated) && updated >= created;
        }

        internal bool TryEdit(string name, string body, string hair, string outfit, out CharacterProfile profile)
        {
            if (!TryCreate(name, body, hair, outfit, out profile))
                return false;
            profile.createdUtc = createdUtc;
            if (string.CompareOrdinal(profile.updatedUtc, updatedUtc) < 0)
                profile.updatedUtc = updatedUtc;
            return true;
        }

        private static bool TryReadTimestamp(string value, out DateTime timestamp)
        {
            return DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out timestamp) && timestamp.Kind == DateTimeKind.Utc;
        }

        private static bool IsAppearanceValid(string body, string hair, string outfit)
        {
            return (body == Male || body == Female) && IsOptionId(hair) && IsOptionId(outfit);
        }

        private static bool IsOptionId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 48 || id[0] == '-' || id[id.Length - 1] == '-')
                return false;

            foreach (char c in id)
            {
                if (c != '-' && (c < 'a' || c > 'z') && (c < '0' || c > '9'))
                    return false;
            }
            return true;
        }

        private static bool TryNormalizeName(string input, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrEmpty(input) || input.Length > MaxNameLength * 8)
                return false;

            string name;
            try
            {
                name = input.Trim(' ').Normalize(NormalizationForm.FormC);
            }
            catch (ArgumentException)
            {
                return false;
            }

            int length = new StringInfo(name).LengthInTextElements;
            if (length < 1 || length > MaxNameLength)
                return false;

            bool afterSeparator = true;
            bool afterLetter = false;
            bool hasLetter = false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLowSurrogate(c) ||
                    (char.IsHighSurrogate(c) && (i + 1 == name.Length || !char.IsLowSurrogate(name[i + 1]))))
                    return false;

                if (c == ' ' || c == '-' || c == '\'' || c == '’')
                {
                    if (afterSeparator)
                        return false;
                    afterSeparator = true;
                    afterLetter = false;
                    continue;
                }

                switch (CharUnicodeInfo.GetUnicodeCategory(name, i))
                {
                    case UnicodeCategory.UppercaseLetter:
                    case UnicodeCategory.LowercaseLetter:
                    case UnicodeCategory.TitlecaseLetter:
                    case UnicodeCategory.ModifierLetter:
                    case UnicodeCategory.OtherLetter:
                        hasLetter = afterLetter = true;
                        break;
                    case UnicodeCategory.DecimalDigitNumber:
                        afterLetter = false;
                        break;
                    case UnicodeCategory.NonSpacingMark:
                    case UnicodeCategory.SpacingCombiningMark:
                        if (!afterLetter)
                            return false;
                        break;
                    default:
                        return false;
                }
                afterSeparator = false;
                if (char.IsHighSurrogate(c))
                    i++;
            }

            if (afterSeparator || !hasLetter)
                return false;

            normalized = name;
            return true;
        }
    }
}
