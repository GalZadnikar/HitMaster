using System.IO;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// What a player has on day 1, 7, 30 and so on, played through with the game's own rewards and prices (PlayerProfile.Simulate).
    /// For the economy: change a number, press Play, run this, compare. About ten seconds.
    /// </summary>
    public static class ProgressReport
    {
        const string File = "Logs/progression_report.txt";

        [MenuItem("HitMaster/Balance/Progression report (in Play mode)")]
        public static void Run()
        {
            if (!Application.isPlaying || Champions.Count == 0)
            {
                Debug.LogWarning("Press Play first: the report needs the heroes.");
                return;
            }
            string text = Make(new[] { 4, 8, 16 }, new[] { 0.52f, 0.56f, 0.6f }, 120, 20);
            Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText(File, text);
            Debug.Log(text + "\nAlso in " + File);
        }

        public static string Make(int[] duels, float[] wins, int days, int players)
        {
            string text = "";
            bool secret = Champions.ShowSecret;
            Champions.ShowSecret = false; // only the heroes that are out
            try
            {
                for (int i = 0; i < duels.Length; i++)
                    text += PlayerProfile.Cheat.Report(duels[i], wins[i], days, players, new[] { 1, 2, 3, 7, 14, 30, 60, 90, 120 }) + "\n";
            }
            finally { Champions.ShowSecret = secret; }
            return text;
        }
    }
}
