using System;
using UnityEngine;

namespace Otval.Events
{
    /// <summary>
    /// Shared language state and live-change notification across runtime assemblies.
    /// 0 = Russian, 1 = English.
    /// </summary>
    public static class GameLanguage
    {
        public const string PrefsKey = "Language";
        public const int Russian = 0;
        public const int English = 1;

        private static int? testOverride;

        public static event Action<int> Changed;

        public static int Current
        {
            get
            {
                if (testOverride.HasValue)
                    return testOverride.Value;

                if (!Application.isPlaying)
                    return Russian;

                return PlayerPrefs.GetInt(PrefsKey, Russian);
            }
        }

        public static bool IsEnglish => Current == English;

        public static void NotifyChanged(int language)
        {
            Changed?.Invoke(language);
        }

        public static void SetForTests(int? language)
        {
            testOverride = language;
            if (language.HasValue)
            {
                Changed?.Invoke(language.Value);
            }
        }
    }
}
