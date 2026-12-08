using CaseDoku.Core;
using UnityEngine;

namespace CaseDoku.Game
{
    // Reads case and story JSON with Unity's JsonUtility. Kept out of Core so Core stays plain C#
    // (its asmdef has no engine references) and runs outside Unity in Tools/CoreTests and Tools/CaseCheck.
    public static class CaseJson
    {
        public static CaseData Parse(string json)
        {
            CaseData c = JsonUtility.FromJson<CaseData>(json);
            c?.StampVersion(json);
            return c;
        }

        public static StoryData[] ParseStories(string json) => JsonUtility.FromJson<StoryList>(json).Stories;
    }
}
