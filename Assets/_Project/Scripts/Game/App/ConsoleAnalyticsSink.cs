using System.Collections.Generic;
using System.Text;
using CaseDoku.Core;
using UnityEngine;

namespace CaseDoku.Game
{
    // The editor's analytics: every event goes to the Console, so a play-test shows what Firebase would receive.
    public sealed class ConsoleAnalyticsSink : IAnalyticsSink
    {
        public void Log(string name, IReadOnlyList<KeyValuePair<string, object>> parameters)
        {
            var line = new StringBuilder("[Analytics] ").Append(name);
            foreach (KeyValuePair<string, object> p in parameters) line.Append(' ').Append(p.Key).Append('=').Append(p.Value);
            Debug.Log(line.ToString());
        }

        public void SetUserProperty(string name, string value) => Debug.Log($"[Analytics] user {name}={value}");
    }
}
