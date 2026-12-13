using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace DagestanValley.EditorTools
{
	/// <summary>Downloads public CC0 source packs into an editor-only cache.
	/// No code or Unity packages from third parties are executed.</summary>
	public static class ArtAssetInstaller
	{
		private sealed class Pack
		{
			public readonly string folder;
			public readonly string url;
			public readonly string author;
			public Pack(string folder, string archive, string author)
			{
				this.folder = folder;
				this.url = "https://opengameart.org/sites/default/files/" + archive;
				this.author = author;
			}
		}

		private static readonly Pack[] Packs =
		{
			new Pack("Quaternius/Village", "medieval_village_megakitstandard.zip", "Quaternius"),
			new Pack("Quaternius/Nature", "stylized_nature_megakitstandard.zip", "Quaternius"),
			new Pack("Quaternius/Crops", "nature_crops_pack_by_quaternius.zip", "Quaternius"),
			new Pack("Quaternius/Animals", "Farm%20Animals%20by%20%40Quaternius.zip", "Quaternius"),
			new Pack("CDmir/Chicken", "chicken_0.zip", "CDmir / TinyWorlds"),
			new Pack("Quaternius/Props", "fantasy_props_megakitstandard.zip", "Quaternius")
		};

		private static bool busy;
		internal const string AssetRoot = "Assets/ThirdParty";
		private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

		[MenuItem("Dagestan Valley/Art/1. Download CC0 models and build Mountain Yard")]
		public static async void DownloadAndBuild()
		{
			if (busy || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
			if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
			busy = true;
			string root = ProjectRoot;
			try
			{
				string report = await Task.Run(() => DownloadAll(root));
				Debug.Log(report);
				AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
				MountainYardArt.Build();
			}
			catch (Exception exception)
			{
				Debug.LogError("Art installation stopped: " + exception);
			}
			finally { busy = false; }
		}

		[MenuItem("Dagestan Valley/Art/1. Download CC0 models and build Mountain Yard", true)]
		private static bool CanDownload()
		{
			return !busy && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
		}

		private static string DownloadAll(string root)
		{
			var report = new List<string> { "CC0 asset import report" };
			string cache = Path.Combine(root, "Library", "DagestanArtCache");
			Directory.CreateDirectory(cache);
			foreach (var pack in Packs)
			{
				string archive = Path.Combine(cache, pack.folder.Replace('/', '_') + ".zip");
				string destination = Path.Combine(root, AssetRoot, pack.folder);
				try
				{
					// Reuse a verified archive. A failed transfer is never treated as a finished ZIP.
					if (!File.Exists(archive))
					{
						string temporary = archive + ".part";
						try
						{
							using (var client = new WebClient())
							{
								client.Headers[HttpRequestHeader.UserAgent] = "DagestanValley-UnityEditor/1.0";
								client.DownloadFile(pack.url, temporary);
							}
							using (var zip = ZipFile.OpenRead(temporary))
								if (zip.Entries.Count == 0) throw new InvalidDataException("Empty archive");
							File.Move(temporary, archive);
						}
						finally { if (File.Exists(temporary)) File.Delete(temporary); }
					}
					int count = ExtractModels(archive, destination);
					report.Add(pack.folder + ": " + count + " model/texture files available; " + pack.author + ", CC0");
				}
				catch (Exception exception)
				{
					report.Add(pack.folder + ": FAILED — " + exception.Message + " — " + pack.url);
				}
			}
			string directory = Path.Combine(root, "Documentation");
			Directory.CreateDirectory(directory);
			string result = string.Join(Environment.NewLine, report);
			File.WriteAllText(Path.Combine(directory, "LocalArtImportReport.txt"), result);
			return result;
		}

		private static int ExtractModels(string archive, string destination)
		{
			Directory.CreateDirectory(destination);
			string safeRoot = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
			using (var zip = ZipFile.OpenRead(archive))
			{
				var entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name) &&
					!e.FullName.Contains("__MACOSX") && !e.Name.StartsWith(".")).ToArray();
				bool hasFbx = entries.Any(e => e.Name.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase));
				bool hasDae = entries.Any(e => e.Name.EndsWith(".dae", StringComparison.OrdinalIgnoreCase));
				bool hasObj = entries.Any(e => e.Name.EndsWith(".obj", StringComparison.OrdinalIgnoreCase));
				int count = 0;
				foreach (var entry in entries)
				{
					string extension = Path.GetExtension(entry.Name).ToLowerInvariant();
					bool model = extension == ".fbx" || (!hasFbx && extension == ".dae") ||
						(!hasFbx && !hasDae && (extension == ".obj" || extension == ".mtl")) ||
						(!hasFbx && !hasDae && !hasObj && extension == ".blend");
					bool texture = extension == ".png" || extension == ".jpg" || extension == ".jpeg" ||
						extension == ".tga" || extension == ".tif" || extension == ".tiff";
					bool license = extension == ".txt" && (entry.Name.ToLowerInvariant().Contains("license") ||
						entry.Name.ToLowerInvariant().Contains("readme"));
					if (!model && !texture && !license) continue;
					string target = Path.GetFullPath(Path.Combine(destination, entry.FullName));
					if (!target.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase))
						throw new InvalidDataException("Archive entry outside destination");
					Directory.CreateDirectory(Path.GetDirectoryName(target));
					if (!File.Exists(target) || new FileInfo(target).Length != entry.Length)
					{
						string temporary = target + ".part";
						try
						{
							entry.ExtractToFile(temporary, true);
							if (File.Exists(target)) File.Delete(target);
							File.Move(temporary, target);
						}
						finally { if (File.Exists(temporary)) File.Delete(temporary); }
					}
					count++;
				}
				return count;
			}
		}
	}
}
