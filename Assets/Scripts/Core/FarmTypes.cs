using System;
using DagestanValley.Economy;

namespace DagestanValley.Core
{
	public enum CropId { Wheat, Carrot, Berry }
	public enum AnimalId { Chicken, Sheep, Cow }
	public enum ZoneId { Yard, Grove, Terraces }
	public enum PlotState { Locked, Empty, Growing, Ready }
	public enum ProductionState { Waiting, Producing, Ready }
	public enum PurchaseId { Well, Sheep, Bridge, Cow, Workshop, PlotUpgrade, Festival }

	[Serializable]
	public class PlotProgress
	{
		public string id;
		public CropId crop;
		public PlotState state;
		public float remainingSeconds;
		public float durationSeconds;
		public bool upgraded;
	}

	[Serializable]
	public class AnimalProgress
	{
		public AnimalId id;
		public ProductionState state;
		public float remainingSeconds;
	}

	[Serializable]
	public class SettingsData
	{
		public float music = 0.8f;
		public float sound = 0.8f;
		public int quality = 1;
		public bool fullscreen = true;
		public int resolutionIndex = 0;
	}

	[Serializable]
	public class SaveData
	{
		public int version = 1;
		public float totalSecondsPlayed;
		public int coins = BalanceDefaults.StartingCoins;
		public int currentQuestId = 1;
		public int totalOrdersDelivered;
		public int storyOrdersDelivered;
		public ZoneId activeZone = ZoneId.Yard;
		public ZoneId[] unlockedZones = { ZoneId.Yard };
		public PurchaseId[] placedBuildings = Array.Empty<PurchaseId>();
		public AnimalId[] ownedAnimals = { AnimalId.Chicken };
		public PlotProgress[] cropPlots = Array.Empty<PlotProgress>();
		public AnimalProgress[] animals = Array.Empty<AnimalProgress>();
		public ItemAmount[] inventory = Array.Empty<ItemAmount>();
		public string[] deliveredOrders = Array.Empty<string>();
		public string[] completedMinigames = Array.Empty<string>();
		public int wheatPlanted;
		public string[] plantedStartingPlots = Array.Empty<string>();
		public int[] collected = new int[8];
		public int groveCarrotsCollected;
		public int terraceBerriesCollected;
		public bool match3Completed;
		public bool reactionCompleted;
		public bool gameCompleted;
		public ProductionState workshopState;
		public float workshopRemainingSeconds;
		public int availableWood = 5;
		public float woodRemainingSeconds;
		public SettingsData settings = new SettingsData();
	}
}
