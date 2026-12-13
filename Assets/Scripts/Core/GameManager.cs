using System;
using System.Collections.Generic;
using System.Linq;
using DagestanValley.Animals;
using DagestanValley.Data;
using DagestanValley.Economy;
using DagestanValley.Farming;
using UnityEngine;

namespace DagestanValley.Core
{
	/// <summary>Scene-owned farm campaign. All objects are authored in the editor.</summary>
	public sealed class GameManager : MonoBehaviour
	{
		[SerializeField] private SaveService saveService;
		[SerializeField] private CropPlot[] plots;
		[SerializeField] private AnimalPen[] pens;
		[SerializeField] private ShopDefinition wellDefinition;
		[SerializeField] private GameObject wellVisual;
		[SerializeField] private ShopDefinition[] shop;
		[SerializeField] private GameObject[] buildingVisuals;
		[SerializeField] private Transform[] zoneAnchors;
		private SaveData data;
		private float autoSaveElapsed;
		private HashSet<string> plantedPlots;
		public EconomyService Economy { get; private set; }
		public bool IsReady => data != null;
		public int Quest => data == null ? 1 : data.currentQuestId;
		public int Orders => data == null ? 0 : data.totalOrdersDelivered;
		public int StoryOrders => data == null ? 0 : data.storyOrdersDelivered;
		public bool HasWell => Owned(PurchaseId.Well);
		public bool Complete => IsReady && data.gameCompleted;
		public ZoneId CurrentZone => IsReady ? data.activeZone : ZoneId.Yard;
		public int WoodAvailable => IsReady ? data.availableWood : 0;
		public ProductionState WorkshopState => IsReady ? data.workshopState : ProductionState.Waiting;
		public float WorkshopRemaining => IsReady ? data.workshopRemainingSeconds : 0;
		public bool CanMatch => Quest == 5 && HasWell && Orders >= 2 && !data.match3Completed;
		public bool CanReaction => Quest == 10 && Owned(PurchaseId.Bridge) && !data.reactionCompleted;
		private string notice="";
		public int NoticeRevision { get; private set; }
		public string Notice
		{
			get=>notice;
			private set{notice=value??"";NoticeRevision++;}
		}
		public bool CanAfford(PurchaseId id)
		{
			var item=ShopItem(id);
			if(!IsReady||item==null||Economy.Coins<item.coinPrice)return false;
			return item.materialCost==null||item.materialCost.All(x=>Economy.Count(x.item)>=x.amount);
		}
		public string PurchaseHint(PurchaseId id)
		{
			var item=ShopItem(id);
			if(item==null)return "Недоступно";
			if(id!=PurchaseId.PlotUpgrade&&Owned(id))return "Уже построено";
			if(!PurchaseAvailable(id))return "Откроется после Q"+item.unlockQuest.ToString("00");
			if(Economy.Coins<item.coinPrice)return "Не хватает "+(item.coinPrice-Economy.Coins)+" монет";
			if(item.materialCost!=null)foreach(var x in item.materialCost)
				if(Economy.Count(x.item)<x.amount)return "Нужно: "+ResourceNames[(int)x.item]+" ×"+(x.amount-Economy.Count(x.item));
			return "Доступно";
		}
		public event Action ZoneChanged;
		public event Action Completed;
		public static readonly string[] ResourceNames = { "Пшеница", "Морковь", "Ягоды", "Яйца", "Шерсть", "Молоко", "Сыр", "Дерево" };
		public static readonly string[] ZoneNames = { "Горный двор", "Предгорная роща", "Садовые террасы" };

		private void Awake()
		{
			if (saveService == null || plots == null || pens == null)
			{
				Debug.LogError("GameManager: scene references missing.", this);
				enabled = false;
				return;
			}
			LoadFarm(saveService.Load() ?? new SaveData());
			foreach (var plot in plots)
			{
				if (plot == null) continue;
				plot.Planted += OnPlanted;
				plot.Harvested += OnHarvested;
			}
			foreach (var pen in pens)
			{
				if (pen == null) continue;
				pen.Collected += OnCollected;
				pen.Fed += Save;
			}
		}

		private void LoadFarm(SaveData saved)
		{
			data = saved;
			Economy = new EconomyService();
			try { Economy.Restore(data.coins, data.inventory, data.deliveredOrders); }
			catch (Exception exception)
			{
				Debug.LogWarning("Сохранение экономики повреждено: " + exception.Message, this);
				data = new SaveData();
				Economy = new EconomyService();
			}
			data.storyOrdersDelivered = Mathf.Max(data.storyOrdersDelivered, data.deliveredOrders.Count(x => x != null && x.StartsWith("story-")));
			plantedPlots = new HashSet<string>(data.plantedStartingPlots);
			if (!IsUnlocked(data.activeZone)) data.activeZone = ZoneId.Yard;
			foreach (var plot in plots)
				if (plot != null) plot.Initialize(Array.Find(data.cropPlots, p => p != null && p.id == plot.Id), IsUnlocked(plot.Zone));
			foreach (var pen in pens)
				if (pen != null) pen.Initialize(Array.Find(data.animals, p => p != null && p.id == pen.Id), Array.IndexOf(data.ownedAnimals, pen.Id) >= 0);
			RefreshBuildings();
			AdvanceQuest();
			autoSaveElapsed = 0;
		}

		public void NewGame()
		{
			saveService.ResetSave();
			LoadFarm(new SaveData());
			Notice = "Добро пожаловать! Посадите пшеницу.";
			Time.timeScale = 1;
			ZoneChanged?.Invoke();
			Save();
		}

		private void Update()
		{
			if (!IsReady) return;
			float dt = Time.deltaTime;
			data.totalSecondsPlayed += dt;
			foreach (var plot in plots) if (plot != null) plot.Tick(dt);
			foreach (var pen in pens) if (pen != null) pen.Tick(dt);
			if (data.workshopState == ProductionState.Producing)
			{
				data.workshopRemainingSeconds = Mathf.Max(0, data.workshopRemainingSeconds - dt);
				if (data.workshopRemainingSeconds <= 0) data.workshopState = ProductionState.Ready;
			}
			if (data.availableWood < BalanceDefaults.WoodCapacity)
			{
				data.woodRemainingSeconds = Mathf.Max(0, data.woodRemainingSeconds - dt);
				if (data.woodRemainingSeconds <= 0) data.availableWood = BalanceDefaults.WoodCapacity;
			}
			autoSaveElapsed += dt;
			if (autoSaveElapsed >= 60f) Save();
		}

		public bool IsUnlocked(ZoneId zone) => IsReady && Array.IndexOf(data.unlockedZones, zone) >= 0;
		public bool Owned(PurchaseId id) => IsReady && Array.IndexOf(data.placedBuildings, id) >= 0;
		public Vector3 ZoneOrigin()
		{
			int index = (int)CurrentZone;
			return zoneAnchors != null && index < zoneAnchors.Length && zoneAnchors[index] != null ? zoneAnchors[index].position : Vector3.zero;
		}
		public void FocusZone(ZoneId zone)
		{
			if (!IsUnlocked(zone)) { Notice = "Зона пока закрыта."; return; }
			data.activeZone = zone;
			Notice = ZoneNames[(int)zone];
			ZoneChanged?.Invoke();
			Save();
		}

		private void Unlock(ZoneId zone)
		{
			if (!IsUnlocked(zone)) data.unlockedZones = data.unlockedZones.Concat(new[] { zone }).ToArray();
			foreach (var plot in plots) if (plot != null && plot.Zone == zone) plot.Unlock();
		}

		public bool CropAvailable(CropId crop) => IsUnlocked((ZoneId)crop);
		public void Plant(CropPlot plot, CropId crop)
		{
			if (plot == null || !IsUnlocked(plot.Zone)) return;
			Notice = plot.Plant(crop, CropAvailable(crop), HasWell) ? "Семена посажены." : "Посадка недоступна.";
		}
		public void ActOnPlot(CropPlot plot)
		{
			if (plot == null || !IsUnlocked(plot.Zone)) return;
			if (plot.State == PlotState.Empty) Plant(plot, (CropId)plot.Zone);
			else if (plot.State == PlotState.Ready) Notice = plot.Harvest(Economy) ? "Урожай собран." : "Сбор недоступен.";
			else Notice = "Урожай ещё не готов.";
		}

		public void ActOnAnimal(AnimalPen pen)
		{
			if (pen == null || !pen.IsOwned) { Notice = "Сначала купите животное."; return; }
			if (Quest < 3) { Notice = "Сначала соберите 4 пшеницы."; return; }
			if (pen.State == ProductionState.Waiting) Notice = pen.Feed(Economy) ? "Кормление выполнено." : "Нужно: "+ResourceNames[(int)pen.Definition.feed.item]+" ×"+pen.Definition.feed.amount;
			else if (pen.State == ProductionState.Ready) Notice = pen.Collect(Economy) ? "Продукция собрана." : "Сбор недоступен.";
			else Notice = "Продукция ещё не готова.";
		}

		private sealed class StoryOrder
		{
			public readonly int gate, reward;
			public readonly ItemAmount[] cost;
			public StoryOrder(int gate, int reward, params ItemAmount[] cost) { this.gate=gate; this.reward=reward; this.cost=cost; }
		}
		private static ItemAmount I(ItemId id, int n) => new ItemAmount(id,n);
		// Only the first reward is specified in GDD. Remaining values are initial playtest candidates.
		private static readonly StoryOrder[] Story =
		{
			new StoryOrder(4,230,I(ItemId.Wheat,4),I(ItemId.Egg,2)),
			new StoryOrder(5,160,I(ItemId.Wheat,6),I(ItemId.Egg,1)),
			new StoryOrder(6,180,I(ItemId.Carrot,6)),
			new StoryOrder(7,180,I(ItemId.Wheat,4),I(ItemId.Carrot,4)),
			new StoryOrder(8,270,I(ItemId.Wool,2),I(ItemId.Carrot,4)),
			new StoryOrder(11,220,I(ItemId.Berry,6)),
			new StoryOrder(12,250,I(ItemId.Milk,3)),
			new StoryOrder(13,450,I(ItemId.Cheese,2)),
			new StoryOrder(14,290,I(ItemId.Wool,2),I(ItemId.Berry,4)),
			new StoryOrder(14,300,I(ItemId.Egg,3),I(ItemId.Milk,2)),
			new StoryOrder(14,360,I(ItemId.Cheese,1),I(ItemId.Carrot,6))
		};
		public ItemAmount[] OrderRequirements(bool story)
		{
			if(!story)return new[]{I(ItemId.Wheat,4)};
			return StoryOrders<Story.Length?Story[StoryOrders].cost:Array.Empty<ItemAmount>();
		}
		public int OrderReward(bool story)=>!story?60:StoryOrders<Story.Length?Story[StoryOrders].reward:0;
		public bool CanDeliver(bool story)
		{
			if(!IsReady||Quest<4||(story&&!StoryAvailable))return false;
			return OrderRequirements(story).All(x=>Economy.Count(x.item)>=x.amount);
		}
		public SettingsData CurrentSettings=>data!=null?data.settings:null;
		public void ApplyPresentationSettings(float music,float sfx,int quality,bool fullscreen,int resolutionIndex)
		{
			if(!IsReady)return;
			if(data.settings==null)data.settings=new SettingsData();
			var s=data.settings;
			s.music=Mathf.Clamp01(music);s.sound=Mathf.Clamp01(sfx);
			s.quality=Mathf.Clamp(quality,0,Mathf.Max(0,QualitySettings.names.Length-1));
			s.fullscreen=fullscreen;s.resolutionIndex=resolutionIndex;
			QualitySettings.SetQualityLevel(s.quality,true);
			#if UNITY_STANDALONE || UNITY_EDITOR
			var resolutions=Screen.resolutions;
			if(resolutions.Length>0&&resolutionIndex>=0&&resolutionIndex<resolutions.Length)
			{
				var r=resolutions[resolutionIndex];Screen.SetResolution(r.width,r.height,fullscreen);
			}
			else Screen.fullScreen=fullscreen;
			#endif
			Save();
		}
		public bool StoryAvailable => IsReady && StoryOrders < Story.Length && Quest >= Story[StoryOrders].gate;
		public string OrderText(bool story)
		{
			if (story)
			{
				if (StoryOrders >= Story.Length) return "Все сюжетные заказы выполнены.";
				var o = Story[StoryOrders];
				return "Заказ " + (StoryOrders+1) + "/11: " + Describe(o.cost) + "  →  " + o.reward + " монет" + (StoryAvailable ? "" : " (закрыт)");
			}
			return "Повторяемый заказ: 4 пшеницы  →  60 монет";
		}
		public static string Describe(ItemAmount[] items) => string.Join(" · ", items.Select(x=>ResourceNames[(int)x.item]+" ×"+x.amount));
		public void DeliverOrder() => Deliver(true);
		public void Deliver(bool story)
		{
			if (!IsReady || Quest < 4 || (story && !StoryAvailable)) { Notice = "Заказ пока недоступен."; return; }
			var o = story ? Story[StoryOrders] : new StoryOrder(4,60,I(ItemId.Wheat,4));
			string id = story ? "story-" + (StoryOrders+1).ToString("00") : "repeat-" + Orders;
			if (!Economy.TryDeliver(id,o.reward,o.cost)) { Notice="Не хватает продуктов."; return; }
			data.totalOrdersDelivered++;
			if (story) data.storyOrdersDelivered++;
			Notice = "Заказ выполнен. +" + o.reward + " монет.";
			AdvanceQuest(); Save();
		}

		public ShopDefinition ShopItem(PurchaseId id)
		{
			if (shop != null) foreach (var item in shop) if (item != null && item.id == id) return item;
			return id == PurchaseId.Well ? wellDefinition : null;
		}
		public bool PurchaseAvailable(PurchaseId id)
		{
			var item=ShopItem(id);
			return IsReady && item!=null && Quest>=item.unlockQuest && (id==PurchaseId.PlotUpgrade || !Owned(id));
		}
		public void BuyWell() => Buy(PurchaseId.Well,null);
		public void Buy(PurchaseId id, CropPlot selected)
		{
			var item=ShopItem(id);
			if (!PurchaseAvailable(id)) { Notice="Покупка пока недоступна или уже выполнена."; return; }
			if (id==PurchaseId.PlotUpgrade && (selected==null || selected.IsUpgraded || selected.State==PlotState.Locked))
			{
				Notice="Выберите неулучшенную открытую грядку."; return;
			}
			if (!Economy.TryTransaction(item.coinPrice,item.materialCost ?? Array.Empty<ItemAmount>()))
			{
				Notice="Не хватает монет или материалов."; return;
			}
			if (id==PurchaseId.PlotUpgrade)
			{
				selected.Upgrade();
				if (!Owned(id)) data.placedBuildings=data.placedBuildings.Concat(new[]{id}).ToArray();
			}
			else
			{
				data.placedBuildings=data.placedBuildings.Concat(new[]{id}).ToArray();
				if (id==PurchaseId.Well) foreach (var p in plots) if (p!=null) p.ApplyWell();
				if (id==PurchaseId.Sheep || id==PurchaseId.Cow)
				{
					AnimalId animal=id==PurchaseId.Sheep?AnimalId.Sheep:AnimalId.Cow;
					data.ownedAnimals=data.ownedAnimals.Concat(new[]{animal}).Distinct().ToArray();
					foreach (var p in pens) if(p!=null && p.Id==animal) p.SetOwned(true);
				}
			}
			RefreshBuildings();
			Notice="Покупка выполнена: "+item.displayName;
			AdvanceQuest(); Save();
		}
		private void RefreshBuildings()
		{
			if (wellVisual!=null) wellVisual.SetActive(HasWell);
			if (buildingVisuals!=null) for(int i=0;i<buildingVisuals.Length;i++)
				if(buildingVisuals[i]!=null) buildingVisuals[i].SetActive(Owned((PurchaseId)i));
		}

		public void CollectWood()
		{
			if (!IsUnlocked(ZoneId.Grove) || CurrentZone!=ZoneId.Grove || WoodAvailable<=0)
			{ Notice="Поленья пока недоступны."; return; }
			if (data.availableWood==BalanceDefaults.WoodCapacity) data.woodRemainingSeconds=BalanceDefaults.WoodRespawnSeconds;
			data.availableWood--;
			Economy.AddItem(ItemId.Wood,1);
			Notice="Полено собрано.";
			OnCollected(ItemId.Wood,1);
		}
		public void Workshop()
		{
			if(!Owned(PurchaseId.Workshop)) { Notice="Сначала постройте мастерскую."; return; }
			if(data.workshopState==ProductionState.Waiting)
			{
				if(!Economy.TryConsumeItems(I(ItemId.Milk,2))) { Notice="Нужно 2 молока."; return; }
				data.workshopState=ProductionState.Producing;
				data.workshopRemainingSeconds=BalanceDefaults.WorkshopSeconds;
				Notice="Сыр готовится."; Save();
			}
			else if(data.workshopState==ProductionState.Ready)
			{
				Economy.AddItem(ItemId.Cheese,1); data.workshopState=ProductionState.Waiting;
				Notice="Сыр собран."; OnCollected(ItemId.Cheese,1);
			}
			else Notice="Сыр ещё готовится.";
		}
		public void MatchWon()
		{
			if(!CanMatch) return;
			data.match3Completed=true; Unlock(ZoneId.Grove); AdvanceQuest(); FocusZone(ZoneId.Grove);
		}
		public void ReactionWon()
		{
			if(!CanReaction) return;
			data.reactionCompleted=true; Unlock(ZoneId.Terraces); AdvanceQuest(); FocusZone(ZoneId.Terraces);
		}
		public void Finish()
		{
			if(Quest!=16 || Complete) return;
			if(!Economy.TryDeliver("festival-final",600,BalanceDefaults.FestivalOrder()))
			{ Notice="Не хватает продуктов для ярмарки."; return; }
			data.gameCompleted=true; data.currentQuestId=17;
			Notice="Праздник урожая! Хозяйство восстановлено.";
			FocusZone(ZoneId.Terraces); Save(); Completed?.Invoke();
		}

		private void OnPlanted(CropPlot plot,CropId crop)
		{
			if(plot.Zone==ZoneId.Yard && crop==CropId.Wheat)
			{
				plantedPlots.Add(plot.Id); data.wheatPlanted=plantedPlots.Count;
				data.plantedStartingPlots=plantedPlots.ToArray();
			}
			AdvanceQuest(); Save();
		}
		private void OnHarvested(CropPlot plot,ItemId item,int amount)
		{
			if(plot.Zone==ZoneId.Grove && item==ItemId.Carrot) data.groveCarrotsCollected+=amount;
			if(plot.Zone==ZoneId.Terraces && item==ItemId.Berry) data.terraceBerriesCollected+=amount;
			OnCollected(item,amount);
		}
		private void OnCollected(ItemId item,int amount)
		{
			data.collected[(int)item]+=amount; AdvanceQuest(); Save();
		}
		private void AdvanceQuest()
		{
			while(true)
			{
				bool done;
				switch(Quest)
				{
					case 1: done=data.wheatPlanted>=2; break;
					case 2: done=data.collected[0]>=4; break;
					case 3: done=data.collected[3]>=2; break;
					case 4: done=StoryOrders>=1; break;
					case 5: done=HasWell && Orders>=2 && data.match3Completed; break;
					case 6: done=data.groveCarrotsCollected>=6; break;
					case 7: done=data.collected[7]>=5; break;
					case 8: done=Owned(PurchaseId.Sheep) && data.collected[4]>=2; break;
					case 9: done=Orders>=5; break;
					case 10: done=Owned(PurchaseId.Bridge) && data.reactionCompleted; break;
					case 11: done=data.terraceBerriesCollected>=6 && Owned(PurchaseId.Cow); break;
					case 12: done=data.collected[5]>=3 && Owned(PurchaseId.Workshop); break;
					case 13: done=data.collected[6]>=2 && Orders>=8; break;
					case 14: done=Owned(PurchaseId.PlotUpgrade) && Orders>=11 && StoryOrders>=11; break;
					case 15: done=Owned(PurchaseId.Festival); break;
					default: return;
				}
				if(!done) return;
				data.currentQuestId++;
			}
		}
		public string QuestText()
		{
			if(!IsReady) return "";
			string prefix="Q"+Quest.ToString("00")+"  ";
			switch(Quest)
			{
				case 1:return prefix+"Посадите пшеницу в двух грядках · "+data.wheatPlanted+"/2";
				case 2:return prefix+"Соберите пшеницу · "+Mathf.Min(4,data.collected[0])+"/4";
				case 3:return prefix+"Соберите яйца · "+Mathf.Min(2,data.collected[3])+"/2";
				case 4:return prefix+"Сдайте первый сюжетный заказ";
				case 5:return prefix+(CanMatch?"Пройдите испытание «Три в ряд»":"Колодец и второй заказ");
				case 6:return prefix+"Соберите морковь в роще · "+Mathf.Min(6,data.groveCarrotsCollected)+"/6";
				case 7:return prefix+"Соберите дерево · "+Mathf.Min(5,data.collected[7])+"/5";
				case 8:return prefix+"Купите овцу и соберите шерсть · "+Mathf.Min(2,data.collected[4])+"/2";
				case 9:return prefix+"Выполните 5 заказов · "+Orders+"/5";
				case 10:return prefix+(CanReaction?"Пройдите «Точный сбор»":"Оплатите ремонт моста");
				case 11:return prefix+"6 ягод на террасах и коровник";
				case 12:return prefix+"3 молока и мастерская";
				case 13:return prefix+"2 сыра и 8 заказов";
				case 14:return prefix+"Улучшите грядку; заказы "+StoryOrders+"/11";
				case 15:return prefix+"Купите праздничное оформление";
				case 16:return prefix+"Подготовьте финальную поставку";
				default:return "Праздник урожая · свободная игра";
			}
		}
		public void Save()
		{
			if(!IsReady || Economy==null) return;
			data.coins=Economy.Coins; data.inventory=Economy.InventorySnapshot();
			data.deliveredOrders=Economy.DeliveredOrderSnapshot();
			data.cropPlots=plots.Where(p=>p!=null).Select(p=>p.Snapshot()).ToArray();
			data.animals=pens.Where(p=>p!=null).Select(p=>p.Snapshot()).ToArray();
			saveService.Save(data); autoSaveElapsed=0;
		}
		private void OnApplicationPause(bool paused) { if(paused) Save(); }
		private void OnApplicationQuit() => Save();
		private void OnDestroy()
		{
			foreach(var p in plots??Array.Empty<CropPlot>()) if(p!=null) { p.Planted-=OnPlanted; p.Harvested-=OnHarvested; }
			foreach(var p in pens??Array.Empty<AnimalPen>()) if(p!=null) { p.Collected-=OnCollected; p.Fed-=Save; }
		}
	}
}
