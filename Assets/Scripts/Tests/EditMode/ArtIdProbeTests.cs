using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CircusGame.Tests
{
    /// <summary>
    /// Temporary probe: prints the real local file IDs of the assets ArtLibrary.asset points at, so the hand-written
    /// references can be corrected without an Editor. Always passes.
    /// </summary>
    public sealed class ArtIdProbeTests
    {
        [Test]
        public void PrintAssetIds()
        {
            var text = File.ReadAllText("Assets/Resources/ArtLibrary.asset");
            var report = new StringBuilder("ART-ID-PROBE\n");
            foreach (Match match in Regex.Matches(text, @"fileID: (\d+), guid: (\w+), type: (\d)"))
            {
                var guid = match.Groups[2].Value;
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var main = AssetDatabase.LoadMainAssetAtPath(path);
                long id = 0;
                if (main != null)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(main, out _, out id);
                }

                report.Append("ART-ID ").Append(guid).Append(' ').Append(match.Groups[1].Value).Append(" -> ").Append(id)
                    .Append(' ').Append(main != null ? main.GetType().Name : "null").Append(' ').Append(path).Append('\n');
            }

            Debug.Log(report.ToString());
            TestContext.WriteLine(report.ToString());
        }
    }
}
