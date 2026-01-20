using System;
using UnityEngine;

namespace Game.NPC
{
    [Serializable]
    public class MemoryEntry
    {
        public string text;
        [Range(0f, 1f)] public float importance = 0.5f;
        public int timestampMinutes;
        [Range(0f, 1f)] public float decayPerHour = 0.05f;

        public string GetRecallText(int nowMinutes, System.Random rng)
        {
            int ageMinutes = Mathf.Max(0, nowMinutes - timestampMinutes);
            float ageHours = ageMinutes / 60f;
            float strength = Mathf.Clamp01(importance - (ageHours * decayPerHour));

            string baseText = text;
            if (rng != null && rng.NextDouble() < (1f - strength) * 0.25f)
            {
                baseText = Distort(baseText, rng);
            }

            if (strength < 0.25f)
            {
                return "I barely remember... " + baseText;
            }

            if (strength < 0.6f)
            {
                return "I think... " + baseText;
            }

            return baseText;
        }

        private static string Distort(string input, System.Random rng)
        {
            if (string.IsNullOrEmpty(input))
            {
                return input;
            }

            string[] words = input.Split(' ');
            if (words.Length == 0)
            {
                return input;
            }

            int index = rng.Next(0, words.Length);
            words[index] = rng.NextDouble() < 0.5 ? "someone" : "something";
            return string.Join(" ", words);
        }
    }
}
