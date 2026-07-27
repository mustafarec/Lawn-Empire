using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LawnEmpire.Editor.QA
{
    public static class LawnEmpireQaMenu
    {
        [MenuItem("Tools/Lawn Empire/QA/Run Milestone 3A Full QA")]
        public static void RunMilestone3AFullQa()
        {
            Debug.Log(LawnEmpireQaRunner.StartMilestone3AFullQa());
        }

        [MenuItem("Tools/Lawn Empire/QA/Run Pressure Washer Asset QA")]
        public static void RunPressureWasherAssetQa()
        {
            Debug.Log(LawnEmpireQaRunner.StartPressureWasherAssetQa());
        }

        [MenuItem("Tools/Lawn Empire/QA/Show Current QA Status")]
        public static void ShowCurrentQaStatus()
        {
            Debug.Log(LawnEmpireQaRunner.GetStatusSummary());
        }

        [MenuItem("Tools/Lawn Empire/QA/Cancel Current QA")]
        public static void CancelCurrentQa()
        {
            LawnEmpireQaRunner.CancelCurrentQa();
            Debug.Log(LawnEmpireQaRunner.GetStatusSummary());
        }

        [MenuItem("Tools/Lawn Empire/QA/Open Latest QA Report")]
        public static void OpenLatestQaReport()
        {
            if (!File.Exists(LawnEmpireQaReport.LatestReportPointerPath))
            {
                Debug.LogWarning("No Lawn Empire QA report has been written yet.");
                return;
            }

            string path = File.ReadAllText(LawnEmpireQaReport.LatestReportPointerPath).Trim();
            if (!File.Exists(path))
            {
                Debug.LogWarning($"Latest Lawn Empire QA report does not exist: {path}");
                return;
            }

            EditorUtility.RevealInFinder(path);
        }

        [MenuItem("Tools/Lawn Empire/QA/Clear QA Artifacts")]
        public static void ClearQaArtifacts()
        {
            string root = Path.GetFullPath(LawnEmpireQaReport.QaRoot);
            string expected = Path.GetFullPath(
                Path.Combine(Path.GetDirectoryName(Application.dataPath), "MemoryCaptures", "QA"));
            if (!string.Equals(root, expected, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing to clear unexpected QA path: {root}");
            }

            if (!Directory.Exists(root) ||
                !EditorUtility.DisplayDialog(
                    "Clear Lawn Empire QA Artifacts",
                    $"Delete all generated QA reports and screenshots under:\n{root}",
                    "Clear",
                    "Cancel"))
            {
                return;
            }

            FileUtil.DeleteFileOrDirectory(root);
            Debug.Log($"Removed generated Lawn Empire QA artifacts: {root}");
        }
    }
}
