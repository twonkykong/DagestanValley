using System;
using System.Collections.Generic;
using DagestanValley.Animals;
using DagestanValley.Data;
using DagestanValley.Economy;
using DagestanValley.Farming;
using UnityEngine;

namespace DagestanValley.Core
{
	/// <summary>Scene-owned controller. No runtime creation of scene objects.</summary>
	public sealed class GameManager : MonoBehaviour
	{
		[SerializeField] private SaveService saveService;
		[SerializeField] private CropPlot[] plots;
		[SerializeField] private AnimalPen[] pens;
		[SerializeField] private ShopDefinition wellDefinition;
		[SerializeField] private GameObject wellVisual;

		private SaveData data;
		private float autoSaveElapsed;
		private HashSet<string> plantedPlots;
		public EconomyService Economy { get; private set; }
		public bool IsReady => data != null;
		public int Quest => data == null ? 1 : data.currentQuestId;
		public int Orders => data == null ? 0 : data.totalOrdersDelivered;
		public bool HasWell => data != null && Array.IndexOf(data.placedBuildings, PurchaseId.Well) >= 0;
		public string Notice { get; private set; } = "";

		private void Awake()
		{
			if (saveService == null || plots == null || pens == null)
			{
				Debug.LogError("GameManager: scene references are missing.", this);
				enabled = false;
				return;
			}
			data = saveService.Load() ?? new SaveData();
			Economy = new EconomyService();
			try { Economy.Restore(data.coins, data.inventory, data.deliveredOrders); }
			catch (Exception exception)
			{
				Debug.LogWarning("Сохранение экономики повреждено: " + exception.Message, this);
				data = new SaveData();
				Economy = new EconomyService();
			}
			plantedPlots = new HashSet<string>(data.plantedStartingPlots);
			foreach (var plot in plots)
			{
				plot.Initialize(Array.Find(data.cropPlots, p => p != null && p.id == plot.Id),
					Array.IndexOf(data.unlockedZones, plot.Zone) >= 0);
				plot.Planted += OnPlanted;
				plot.Harvested += OnHarvested;
			}
			foreach (var pen in pens)
			{
				pen.Initialize(Array.Find(data.animals, p => p != null && p.id == pen.Id),
					Array.IndexOf(data.ownedAnimals, pen.Id) >= 0);
				pen.Collected += OnCollected;
				pen.Fed += Save;
			}
			if (wellVisual != null) wellVisual.SetActive(HasWell);
			AdvanceQuest();
		}

		private void Update()
		{
			if (!IsReady) return;
			float dt = Time.deltaTime;
			data.totalSecondsPlayed += dt;
			foreach (var plot in plots) plot.Tick(dt);
			foreach (var pen in pens) pen.Tick(dt);
			autoSaveElapsed += dt;
			if (autoSaveElapsed >= 60f) Save();
		}

		public void ActOnPlot(CropPlot plot)
		{
			if (!IsReady || plot == null) return;
			if (plot.State == PlotState.Empty)
			{
				Notice = plot.Plant(CropId.Wheat, true, HasWell) ? "Пшеница посажена." : "Посадка недоступна.";
			}
			else if (plot.State == PlotState.Ready)
			{
				Notice = plot.Harvest(Economy) ? "Урожай собран." : "Сбор недоступен.";
			}
			else Notice = "Урожай ещё не готов.";
		}

		public void ActOnAnimal(AnimalPen pen)
		{
			if (!IsReady || pen == null) return;
			if (Quest < 3)
			{
				Notice = "Сначала соберите 4 пшеницы.";
				return;
			}
			if (pen.State == ProductionState.Waiting)
				Notice = pen.Feed(Economy) ? "Кормление выполнено." : "Недостаточно корма.";
			else if (pen.State == ProductionState.Ready)
				Notice = pen.Collect(Economy) ? "Продукция собрана." : "Сбор недоступен.";
			else Notice = "Продукция ещё не готова.";
		}

		public void DeliverOrder()
		{
			if (!IsReady || Quest < 4)
			{
				Notice = "Доска откроется после сбора двух яиц.";
				return;
			}
			bool first = data.totalOrdersDelivered == 0;
			string id = first ? "story-01" : "prototype-repeat-" + data.totalOrdersDelivered;
			ItemAmount[] cost = first ? BalanceDefaults.FirstOrder() :
				new[] { new ItemAmount(ItemId.Wheat, 4) };
			int reward = first ? BalanceDefaults.FirstOrderReward : 60;
			if (!Economy.TryDeliver(id, reward, cost))
			{
				Notice = "Не хватает продуктов для заказа.";
				return;
			}
			data.totalOrdersDelivered++;
			Notice = "Заказ выполнен. +" + reward + " монет.";
			AdvanceQuest();
			Save();
		}

		public void BuyWell()
		{
			if (!IsReady || Quest < 5 || HasWell || wellDefinition == null)
			{
				Notice = HasWell ? "Колодец уже построен." : "Колодец пока недоступен.";
				return;
			}
			if (!Economy.TrySpend(wellDefinition.coinPrice))
			{
				Notice = "Не хватает монет.";
				return;
			}
			var buildings = new List<PurchaseId>(data.placedBuildings) { PurchaseId.Well };
			data.placedBuildings = buildings.ToArray();
			foreach (var plot in plots) plot.ApplyWell();
			if (wellVisual != null) wellVisual.SetActive(true);
			Notice = "Колодец построен. Рост быстрее на 15%.";
			AdvanceQuest();
			Save();
		}

		private void OnPlanted(CropPlot plot, CropId crop)
		{
			if (plot.Zone == ZoneId.Yard && crop == CropId.Wheat)
			{
				plantedPlots.Add(plot.Id);
				data.wheatPlanted = plantedPlots.Count;
				data.plantedStartingPlots = new List<string>(plantedPlots).ToArray();
			}
			AdvanceQuest();
			Save();
		}

		private void OnHarvested(CropPlot plot, ItemId item, int amount)
		{
			OnCollected(item, amount);
		}

		private void OnCollected(ItemId item, int amount)
		{
			data.collected[(int)item] += amount;
			AdvanceQuest();
			Save();
		}

		private void AdvanceQuest()
		{
			// Vertical slice Q01–Q05. Q05 awaits the real Match-3 gate.
			while (true)
			{
				bool done;
				switch (data.currentQuestId)
				{
					case 1: done = data.wheatPlanted >= 2; break;
					case 2: done = data.collected[(int)ItemId.Wheat] >= 4; break;
					case 3: done = data.collected[(int)ItemId.Egg] >= 2; break;
					case 4: done = data.totalOrdersDelivered >= 1; break;
					default: return;
				}
				if (!done) return;
				data.currentQuestId++;
			}
		}

		public string QuestText()
		{
			if (!IsReady) return "";
			switch (Quest)
			{
				case 1: return "Q01   Посадите пшеницу в двух грядках (" + data.wheatPlanted + "/2)";
				case 2: return "Q02   Соберите пшеницу (" + Mathf.Min(4, data.collected[0]) + "/4)";
				case 3: return "Q03   Соберите два яйца (" + Mathf.Min(2, data.collected[3]) + "/2)";
				case 4: return "Q04   Сдайте первый заказ: 4 пшеницы, 2 яйца";
				case 5:
					if (HasWell && Orders >= 2) return "Q05   Выполнено. Следующий этап — мини-игра (в разработке).";
					return "Q05   Колодец: " + (HasWell ? "1/1" : "0/1") + " • второй заказ: " + (Orders >= 2 ? "1/1" : "0/1");
				default: return "Следующий этап в разработке.";
			}
		}

		public void Save()
		{
			if (!IsReady || Economy == null) return;
			data.coins = Economy.Coins;
			data.inventory = Economy.InventorySnapshot();
			data.deliveredOrders = Economy.DeliveredOrderSnapshot();
			data.cropPlots = Array.ConvertAll(plots, p => p.Snapshot());
			data.animals = Array.ConvertAll(pens, p => p.Snapshot());
			saveService.Save(data);
			autoSaveElapsed = 0f;
		}

		private void OnApplicationPause(bool paused)
		{
			if (paused) Save();
		}

		private void OnApplicationQuit() => Save();

		private void OnDestroy()
		{
			foreach (var plot in plots ?? Array.Empty<CropPlot>())
			{
				if (plot == null) continue;
				plot.Planted -= OnPlanted;
				plot.Harvested -= OnHarvested;
			}
			foreach (var pen in pens ?? Array.Empty<AnimalPen>())
			{
				if (pen == null) continue;
				pen.Collected -= OnCollected;
				pen.Fed -= Save;
			}
		}
	}
}
