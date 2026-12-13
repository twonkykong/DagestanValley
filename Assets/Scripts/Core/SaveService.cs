using System;
using System.IO;
using UnityEngine;

namespace DagestanValley.Core
{
	public sealed class SaveService : MonoBehaviour
	{
		private string SavePath => Path.Combine(Application.persistentDataPath, "farm-save.json");
		public bool HasSave => File.Exists(SavePath) || File.Exists(SavePath + ".bak");

		public bool Save(SaveData data)
		{
			if (data == null) return false;
			string path = SavePath;
			string temporary = path + ".tmp";
			try
			{
				Directory.CreateDirectory(Application.persistentDataPath);
				File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
				if (!File.Exists(path))
				{
					File.Move(temporary, path);
				}
				else
				{
					try { File.Replace(temporary, path, path + ".bak"); }
					catch (PlatformNotSupportedException)
					{
						File.Copy(path, path + ".bak", true);
						File.Delete(path);
						File.Move(temporary, path);
					}
				}
				return true;
			}
			catch (Exception exception)
			{
				Debug.LogError("Не удалось сохранить ферму: " + exception.Message, this);
				return false;
			}
		}

		public SaveData Load()
		{
			foreach (string path in new[] { SavePath, SavePath + ".bak" })
			{
				if (!File.Exists(path)) continue;
				try
				{
					string json = File.ReadAllText(path);
					var data = JsonUtility.FromJson<SaveData>(json);
					if (data == null || data.version != 1 || data.coins < 0 ||
						data.currentQuestId < 1 || data.currentQuestId > 17 ||
						data.collected == null || data.collected.Length != 8 ||
						data.inventory == null || data.deliveredOrders == null ||
						data.cropPlots == null || data.animals == null ||
						data.unlockedZones == null || data.placedBuildings == null ||
						data.ownedAnimals == null || data.plantedStartingPlots == null ||
						data.completedMinigames == null || data.settings == null)
						throw new InvalidDataException("Unsupported or damaged save.");
					return data;
				}
				catch (Exception exception)
				{
					Debug.LogWarning("Не удалось прочитать сохранение: " + exception.Message, this);
				}
			}
			return null;
		}

		public void ResetSave()
		{
			foreach (string path in new[] { SavePath, SavePath + ".bak", SavePath + ".tmp" })
				if (File.Exists(path)) File.Delete(path);
		}
	}
}
