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
		public LivingState Living { get; private set; } = new LivingState();
		public float FarmSeconds=>IsReady?(float)data.totalSecondsPlayed:0;
		private const string LivingPrefix="valley-living-v1:";
		public event Action LivingChanged;
		private float autoSaveElapsed;
		private readonly List<string> readyNotices=new List<string>(12);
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
			bool restart=DagestanValley.UI.ValleyMainMenu.ConsumeNewGame();
			if(restart)saveService.ResetSave();
			LoadFarm(restart?new SaveData():saveService.Load()??new SaveData());
			if(PlayerPrefs.HasKey("Valley.Music")||PlayerPrefs.HasKey("Valley.Sound"))
			{
				if(data.settings==null)data.settings=new SettingsData();
				data.settings.music=PlayerPrefs.GetFloat("Valley.Music",data.settings.music);
				data.settings.sound=PlayerPrefs.GetFloat("Valley.Sound",data.settings.sound);
			}
			if(PlayerPrefs.HasKey("Valley.Quality"))QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("Valley.Quality"),0,Mathf.Max(0,QualitySettings.names.Length-1)),true);
			if(restart)Save();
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
			try { Economy.Restore(data.coins, data.inventory, data.deliveredOrders.Where(x=>x!=null&&!x.StartsWith(LivingPrefix,StringComparison.Ordinal)).ToArray()); }
			catch (Exception exception)
			{
				Debug.LogWarning("Сохранение экономики повреждено: " + exception.Message, this);
				data = new SaveData();
				Economy = new EconomyService();
			}
			Living=LivingState.Decode(data.deliveredOrders,LivingPrefix);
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			testCheckpoint = null;
#endif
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
			if(dt<=0)return;
			data.totalSecondsPlayed += dt;
			var ready=readyNotices;ready.Clear();
			foreach(var plot in plots)if(plot!=null){bool growing=plot.State==PlotState.Growing;plot.Tick(dt);if(growing&&plot.State==PlotState.Ready)ready.Add("Урожай · "+ZoneNames[(int)plot.Zone]);}
			foreach(var pen in pens)if(pen!=null){bool producing=pen.State==ProductionState.Producing;pen.Tick(dt);if(producing&&pen.State==ProductionState.Ready)ready.Add(ResourceNames[(int)pen.Definition.product]+" · "+ZoneNames[pen.Id==AnimalId.Sheep?1:0]);}
			if (data.workshopState == ProductionState.Producing)
			{
				data.workshopRemainingSeconds = Mathf.Max(0, data.workshopRemainingSeconds - dt);
				if(data.workshopRemainingSeconds<=0){data.workshopState=ProductionState.Ready;ready.Add("Сыр · Горный двор");}
			}
			if (data.availableWood < BalanceDefaults.WoodCapacity)
			{
				data.woodRemainingSeconds = Mathf.Max(0, data.woodRemainingSeconds - dt);
				if (data.woodRemainingSeconds <= 0) data.availableWood = BalanceDefaults.WoodCapacity;
			}
			if(ready.Count>0){Notice="Готово: "+string.Join("; ",ready.Distinct());Save();}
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
		public bool CropAvailable(CropId crop,ZoneId zone)=>CropAvailable(crop)&&(int)crop==(int)zone;
		public void Plant(CropPlot plot, CropId crop)
		{
			if (plot == null || !IsUnlocked(plot.Zone)) return;
			Notice = plot.Plant(crop, CropAvailable(crop,plot.Zone), HasWell) ? "Семена посажены." : "Посадка недоступна.";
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
			if (Quest < 3) { Notice = "Сначала соберите 6 пшеницы."; return; }
			if (pen.State == ProductionState.Waiting)
			{
				if(pen.Feed(Economy))
				{
					Living.caredAnimals.Remove((int)pen.Id);Notice="Кормление выполнено.";Save();
				}
				else Notice="Нужно: "+ResourceNames[(int)pen.Definition.feed.item]+" ×"+pen.Definition.feed.amount;
			}
			else if (pen.State == ProductionState.Ready) Notice = pen.Collect(Economy) ? "Продукция собрана." : "Сбор недоступен.";
			else Notice = "Продукция ещё не готова.";
		}

		public bool CanWater(CropPlot plot)=>IsReady&&HasWell&&plot!=null&&plot.Zone==CurrentZone&&plot.State==PlotState.Growing&&!Living.wateredPlots.Contains(plot.Id);
		public void Water(CropPlot plot)
		{
			if(!CanWater(plot))return;
			float seconds=Mathf.Min(plot.Remaining,Mathf.Min(12f,plot.Snapshot().durationSeconds*.15f));
			Living.wateredPlots.Add(plot.Id);plot.Tick(seconds);
			CommitLiving("Полив: рост ускорен на "+Mathf.CeilToInt(seconds)+" с"+(plot.State==PlotState.Ready?" · урожай готов!":""));
		}
		public bool CanCare(AnimalPen pen)=>IsReady&&pen!=null&&pen.IsOwned&&pen.State==ProductionState.Producing&&(pen.Id==AnimalId.Sheep?ZoneId.Grove:ZoneId.Yard)==CurrentZone&&!Living.caredAnimals.Contains((int)pen.Id);
		public void Care(AnimalPen pen)
		{
			if(!CanCare(pen))return;
			float seconds=Mathf.Min(pen.Remaining,Mathf.Min(8,pen.Duration*.10f));
			Living.caredAnimals.Add((int)pen.Id);pen.Tick(seconds);
			CommitLiving("Забота: "+pen.Definition.displayName+" · быстрее на "+Mathf.CeilToInt(seconds)+" с"+(pen.State==ProductionState.Ready?" · готово!":""));
		}
		private sealed class StoryOrder
		{
			public readonly int gate, reward;
			public readonly ItemAmount[] cost;
			public StoryOrder(int gate, int reward, params ItemAmount[] cost) { this.gate=gate; this.reward=reward; this.cost=cost; }
		}
		private static ItemAmount I(ItemId id, int n) => new ItemAmount(id,n);
		// Only the first reward is specified in GDD. Remaining values are initial playtest candidates.
		public int FarmExperience=>!IsReady?0:data.collected.Sum()+Orders*12;
		public int FarmLevel=>1+Mathf.FloorToInt(Mathf.Sqrt(FarmExperience/28f));
		public int ContractCount=>!IsReady?0:Economy.DeliveredOrderSnapshot().Count(id=>id!=null&&id.StartsWith("valley-contract-"));
		private static readonly StoryOrder[] Contracts=
		{
			new StoryOrder(4,110,I(ItemId.Wheat,8)),
			new StoryOrder(4,120,I(ItemId.Egg,3)),
			new StoryOrder(5,180,I(ItemId.Wheat,8),I(ItemId.Egg,3)),
			new StoryOrder(6,140,I(ItemId.Carrot,9)),
			new StoryOrder(7,180,I(ItemId.Wood,5),I(ItemId.Wheat,5)),
			new StoryOrder(8,220,I(ItemId.Wool,3),I(ItemId.Carrot,6)),
			new StoryOrder(8,190,I(ItemId.Egg,3),I(ItemId.Carrot,6)),
			new StoryOrder(9,240,I(ItemId.Wood,5),I(ItemId.Wool,3)),
			new StoryOrder(11,190,I(ItemId.Berry,9)),
			new StoryOrder(11,250,I(ItemId.Berry,6),I(ItemId.Carrot,6)),
			new StoryOrder(12,230,I(ItemId.Milk,4),I(ItemId.Wheat,6)),
			new StoryOrder(12,260,I(ItemId.Wool,3),I(ItemId.Milk,3)),
			new StoryOrder(13,320,I(ItemId.Cheese,2),I(ItemId.Berry,5)),
			new StoryOrder(14,330,I(ItemId.Cheese,2),I(ItemId.Egg,4)),
			new StoryOrder(15,370,I(ItemId.Wood,6),I(ItemId.Wool,4),I(ItemId.Berry,6)),
			new StoryOrder(16,450,I(ItemId.Cheese,3),I(ItemId.Milk,4),I(ItemId.Carrot,8))
		};
		private static readonly string[] ContractNames={"Мука для пекаря","Завтрак аула","Угощение соседям","Корзина моркови","Дрова и зерно","Шерсть для ткачихи","Обед пастуха","Зимние запасы","Ягодное лукошко","Садовая корзина","Молоко пекарю","Тёплый дом","Сыр к чаю","Гостинцы","Подарки ярмарки","Большая корзина"};
		public int[] OpenContracts()
		{
			if(!IsReady)return Array.Empty<int>();
			var delivered=new HashSet<string>(Economy.DeliveredOrderSnapshot());
			return Enumerable.Range(0,Contracts.Length).Where(i=>Quest>=Contracts[i].gate&&!delivered.Contains("valley-contract-"+i)).ToArray();
		}
		public string ContractText(int i)=>ContractNames[i]+": "+Describe(Contracts[i].cost)+" → "+Contracts[i].reward+" монет";
		public bool CanContract(int i)=>i>=0&&i<Contracts.Length&&OpenContracts().Contains(i)&&Contracts[i].cost.All(x=>Economy.Count(x.item)>=x.amount);
		public void DeliverContract(int i)
		{
			if(!CanContract(i)){Notice="Не хватает продуктов для поручения.";return;}
			var c=Contracts[i];
			if(Economy.TryDeliver("valley-contract-"+i,c.reward,c.cost))
			{
				Notice="Поручение выполнено. +"+c.reward+" монет.";
				data.totalOrdersDelivered++;AdvanceQuest();Save();
			}
		}
		private StoryOrder RepeatOrder()
		{
			var options=new List<StoryOrder>{new StoryOrder(4,60,I(ItemId.Wheat,4)),new StoryOrder(4,95,I(ItemId.Wheat,4),I(ItemId.Egg,1))};
			if(IsUnlocked(ZoneId.Grove))options.Add(new StoryOrder(6,110,I(ItemId.Carrot,4),I(ItemId.Wheat,2)));
			if(Owned(PurchaseId.Sheep))options.Add(new StoryOrder(8,140,I(ItemId.Wool,2),I(ItemId.Carrot,3)));
			if(IsUnlocked(ZoneId.Terraces))options.Add(new StoryOrder(11,145,I(ItemId.Berry,4),I(ItemId.Carrot,3)));
			if(Owned(PurchaseId.Cow))options.Add(new StoryOrder(12,150,I(ItemId.Milk,2),I(ItemId.Wheat,3)));
			if(Owned(PurchaseId.Workshop))options.Add(new StoryOrder(13,220,I(ItemId.Cheese,1),I(ItemId.Berry,3)));
			return options[Orders%options.Count];
		}
		public int PracticeReward(bool match)
		{
			if(!IsReady||!IsUnlocked(match?ZoneId.Grove:ZoneId.Terraces))return 0;
			string id="practice-"+(match?"match":"reaction")+"-"+FarmLevel;
			if(Economy.DeliveredOrderSnapshot().Contains(id))return 0;
			if(!Economy.TryDeliver(id,40,Array.Empty<ItemAmount>()))return 0;
			Save();return 40;
		}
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
			if(!story)return RepeatOrder().cost;
			return StoryOrders<Story.Length?Story[StoryOrders].cost:Array.Empty<ItemAmount>();
		}
		public int OrderReward(bool story)=>!story?RepeatOrder().reward:StoryOrders<Story.Length?Story[StoryOrders].reward:0;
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
			PlayerPrefs.SetFloat("Valley.Music",s.music);PlayerPrefs.SetFloat("Valley.Sound",s.sound);PlayerPrefs.Save();
			s.quality=Mathf.Clamp(quality,0,Mathf.Max(0,QualitySettings.names.Length-1));
			s.fullscreen=fullscreen;s.resolutionIndex=resolutionIndex;
			PlayerPrefs.SetInt("Valley.Quality",s.quality);PlayerPrefs.Save();QualitySettings.SetQualityLevel(s.quality,true);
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
			return "Повторяемый заказ: "+Describe(RepeatOrder().cost)+" → "+RepeatOrder().reward+" монет";
		}
		public static string Describe(ItemAmount[] items) => string.Join(" · ", items.Select(x=>ResourceNames[(int)x.item]+" ×"+x.amount));
		public void DeliverOrder() => Deliver(true);
		public void Deliver(bool story)
		{
			if (!IsReady || Quest < 4 || (story && !StoryAvailable)) { Notice = "Заказ пока недоступен."; return; }
			var o = story ? Story[StoryOrders] : RepeatOrder();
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
			ApplyPurchase(id, selected);
			Notice="Покупка выполнена: "+item.displayName;
			AdvanceQuest(); Save();
		}

		private void ApplyPurchase(PurchaseId id, CropPlot selected)
		{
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
			if (data.availableWood==BalanceDefaults.WoodCapacity) data.woodRemainingSeconds=Mathf.Max(105f,BalanceDefaults.WoodRespawnSeconds);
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
				data.workshopRemainingSeconds=Mathf.Max(75f,BalanceDefaults.WorkshopSeconds);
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
			data.match3Completed=true; Unlock(ZoneId.Grove); AdvanceQuest(); Save();
		}
		public void ReactionWon()
		{
			if(!CanReaction) return;
			data.reactionCompleted=true; Unlock(ZoneId.Terraces); AdvanceQuest(); Save();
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
			Living.wateredPlots.Remove(plot.Id);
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
					case 2: done=data.collected[0]>=6; break;
					case 3: done=data.collected[3]>=4; break;
					case 4: done=StoryOrders>=1; break;
					case 5: done=HasWell && Orders>=2 && data.match3Completed; break;
					case 6: done=data.groveCarrotsCollected>=12; break;
					case 7: done=data.collected[7]>=8; break;
					case 8: done=Owned(PurchaseId.Sheep) && data.collected[4]>=4; break;
					case 9: done=Orders>=8; break;
					case 10: done=Owned(PurchaseId.Bridge) && data.reactionCompleted; break;
					case 11: done=data.terraceBerriesCollected>=12 && Owned(PurchaseId.Cow); break;
					case 12: done=data.collected[5]>=6 && Owned(PurchaseId.Workshop); break;
					case 13: done=data.collected[6]>=4 && Orders>=12; break;
					case 14: done=Owned(PurchaseId.PlotUpgrade) && Orders>=16 && StoryOrders>=11; break;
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
				case 2:return prefix+"Соберите пшеницу · "+Mathf.Min(6,data.collected[0])+"/6";
				case 3:return prefix+"Соберите яйца · "+Mathf.Min(4,data.collected[3])+"/4";
				case 4:return prefix+"Сдайте первый сюжетный заказ";
				case 5:return prefix+(CanMatch?"Сыграйте в три в ряд за столом во дворе":"Колодец и второй заказ");
				case 6:return prefix+"Соберите морковь в роще · "+Mathf.Min(12,data.groveCarrotsCollected)+"/12";
				case 7:return prefix+"Соберите дерево · "+Mathf.Min(8,data.collected[7])+"/8";
				case 8:return prefix+"Купите овцу и соберите шерсть · "+Mathf.Min(4,data.collected[4])+"/4";
				case 9:return prefix+"Выполните 8 заказов · "+Orders+"/8";
				case 10:return prefix+(CanReaction?"Пройдите точный сбор у переправы в роще":"Оплатите ремонт моста");
				case 11:return prefix+"Ягоды "+Mathf.Min(12,data.terraceBerriesCollected)+"/12 и коровник";
				case 12:return prefix+"Молоко "+Mathf.Min(6,data.collected[5])+"/6 и мастерская";
				case 13:return prefix+"Сыр "+Mathf.Min(4,data.collected[6])+"/4; заказы "+Orders+"/12";
				case 14:return prefix+"Улучшите грядку; сюжет "+StoryOrders+"/11, все "+Orders+"/16";
				case 15:return prefix+"Купите праздничное оформление";
				case 16:return prefix+"Подготовьте финальную поставку";
				default:return "Праздник урожая · свободная игра";
			}
		}
		public void LivingNotice(string message){Notice=message;}
		public void CommitLiving(string message){Notice=message;Save();LivingChanged?.Invoke();}
		public void Save()
		{
			if(!IsReady || Economy==null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (Testing) { autoSaveElapsed = 0; return; }
#endif
			data.coins=Economy.Coins; data.inventory=Economy.InventorySnapshot();
			data.deliveredOrders=Economy.DeliveredOrderSnapshot().Concat(new[]{LivingPrefix+Living.Encode()}).ToArray();
			data.cropPlots=plots.Where(p=>p!=null).Select(p=>p.Snapshot()).ToArray();
			data.animals=pens.Where(p=>p!=null).Select(p=>p.Snapshot()).ToArray();
			saveService.Save(data); autoSaveElapsed=0;
		}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
		// Freeze the real save at the first command, including the current timers.
		private string testCheckpoint;
		public bool Testing => testCheckpoint != null;

		private void BeginTest()
		{
			if (Testing) return;
			Save();
			testCheckpoint = JsonUtility.ToJson(data);
		}

		public void UndoTest()
		{
			if (!Testing) return;
			var restored = JsonUtility.FromJson<SaveData>(testCheckpoint);
			restored.settings = data.settings;
			LoadFarm(restored);
			testCheckpoint = null;
			ZoneChanged?.Invoke();
			CommitLiving("Ферма восстановлена. Тест завершён.");
		}

		public void TestCoins()
		{
			BeginTest();
			Economy.AddCoins(Mathf.Min(1000, int.MaxValue - Economy.Coins));
			Notice = "Баланс: " + Economy.Coins;
		}

		public void TestStock()
		{
			BeginTest();
			for (int i = 0; i < ResourceNames.Length; i++)
			{
				var item = (ItemId)i;
				Economy.AddItem(item, Mathf.Min(10, int.MaxValue - Economy.Count(item)));
			}
			Notice = "На склад добавлено по 10 ед.";
		}

		public void TestTimers()
		{
			BeginTest();
			foreach (var p in plots) if (p != null && p.State == PlotState.Growing) p.Tick(p.Remaining);
			foreach (var p in pens) if (p != null && p.State == ProductionState.Producing) p.Tick(p.Remaining);
			if (data.workshopState == ProductionState.Producing)
			{
				data.workshopRemainingSeconds = 0;
				data.workshopState = ProductionState.Ready;
			}
			data.availableWood = BalanceDefaults.WoodCapacity;
			data.woodRemainingSeconds = 0;
			Array.Clear(Living.forageAt, 0, Living.forageAt.Length);
			Living.fishRewardAt = Living.mergeRewardAt = 0;
			Notice = "Урожай и продукция готовы к сбору.";
		}

		public void TestZones()
		{
			BeginTest();
			Unlock(ZoneId.Grove);
			Unlock(ZoneId.Terraces);
			Notice = "Все локации доступны на карте.";
		}

		private void TestBuilding(PurchaseId id)
		{
			if (Owned(id)) return;
			var plot = id == PurchaseId.PlotUpgrade
				? plots.First(p => p != null && p.State != PlotState.Locked && !p.IsUpgraded)
				: null;
			ApplyPurchase(id, plot);
		}

		public void TestAnimals()
		{
			BeginTest();
			Unlock(ZoneId.Grove);
			TestBuilding(PurchaseId.Cow);
			TestBuilding(PurchaseId.Sheep);
			data.currentQuestId = Mathf.Max(3, Quest); // Feeding unlocks at Q03.
			Economy.AddItem(ItemId.Wheat, 6);
			Economy.AddItem(ItemId.Carrot, 3);
			Notice = "Корова во дворе, овца в роще. Корм на складе.";
		}

		private void TestOrders(int total, int story)
		{
			while (StoryOrders < story)
			{
				Economy.TryDeliver("story-" + (StoryOrders + 1).ToString("00"), Story[StoryOrders].reward);
				data.storyOrdersDelivered++;
				data.totalOrdersDelivered++;
			}
			data.totalOrdersDelivered = Mathf.Max(total, Orders);
		}

		public void TestNextQuest()
		{
			if (Complete || Quest > 16) return;
			BeginTest();
			// Keep prerequisites for later quests, but advance exactly one chapter.
			switch (Quest)
			{
				case 4: TestOrders(1, 1); break;
				case 5:
					TestBuilding(PurchaseId.Well);
					TestOrders(2, 1);
					data.match3Completed = true;
					Unlock(ZoneId.Grove);
					break;
				case 8: TestBuilding(PurchaseId.Sheep); break;
				case 9: TestOrders(8, 1); break;
				case 10:
					TestBuilding(PurchaseId.Bridge);
					data.reactionCompleted = true;
					Unlock(ZoneId.Terraces);
					break;
				case 11: TestBuilding(PurchaseId.Cow); break;
				case 12: TestBuilding(PurchaseId.Workshop); break;
				case 13: TestOrders(12, 1); break;
				case 14:
					TestBuilding(PurchaseId.PlotUpgrade);
					TestOrders(16, Story.Length);
					break;
				case 15: TestBuilding(PurchaseId.Festival); break;
				case 16:
					foreach (var item in BalanceDefaults.FestivalOrder())
						if (Economy.Count(item.item) < item.amount)
							Economy.AddItem(item.item, item.amount - Economy.Count(item.item));
					Finish();
					return;
			}
			data.currentQuestId++;
			Notice = QuestText();
		}
#endif

		private void OnApplicationPause(bool paused) { if(paused) Save(); }
		private void OnApplicationQuit() => Save();
		private void OnDestroy()
		{
			foreach(var p in plots??Array.Empty<CropPlot>()) if(p!=null) { p.Planted-=OnPlanted; p.Harvested-=OnHarvested; }
			foreach(var p in pens??Array.Empty<AnimalPen>()) if(p!=null) { p.Collected-=OnCollected; p.Fed-=Save; }
		}
	}
}
