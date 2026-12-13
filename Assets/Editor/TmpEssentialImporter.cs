using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace DagestanValley.EditorTools
{
	/// <summary>Editor-only, one-time import of the installed TMP package resources.</summary>
	public static class TmpEssentialImporter
	{
		private const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
		private const string SessionKey = "DagestanValley.TmpEssentialsAttempt";

		[InitializeOnLoadMethod]
		private static void ScheduleImport()
		{
			EditorApplication.delayCall += ImportOnce;
		}

		private static void ImportOnce()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
				EditorApplication.isUpdating)
			{
				EditorApplication.delayCall += ImportOnce;
				return;
			}
			if (SessionState.GetBool(SessionKey, false)) return;
			SessionState.SetBool(SessionKey, true);
			ImportEssentials();
		}

		[MenuItem("Dagestan Valley/Import TMP Essential Resources")]
		public static void ImportEssentials()
		{
			if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath) != null) return;
			var package = PackageInfo.FindForAssetPath("Packages/com.unity.textmeshpro");
			if (package == null)
			{
				Debug.LogWarning("TextMeshPro package is not resolved.");
				return;
			}
			string path = Path.Combine(package.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
			if (!File.Exists(path))
			{
				Debug.LogWarning("TMP Essential Resources package not found: " + path);
				return;
			}
			AssetDatabase.ImportPackage(path, false);
		}
	}
}
