using System;
using System.Collections.Generic;
using DagestanValley.Animals;
using DagestanValley.Core;
using DagestanValley.Economy;
using DagestanValley.Farming;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	public enum WorldAction { Plot, Animal, Orders, Well, CowSite, SheepSite, Workshop, Wood, Bridge, Festival, Travel, MatchStation, DecorStation, MergeStation, FishingStation, Forage }

	[Serializable]
	public sealed class WorldMarker
	{
		public WorldAction action;
		public ZoneId zone;
		public Transform anchor;
		public Vector3 offset;
		public CropPlot plot;
		public AnimalPen pen;
		public RectTransform rect;
		public Button button;
		public Image icon, background, progress;
		public TMP_Text label;
		public LineRenderer outline;
		public MeshRenderer[] silhouettes;
		public Collider hitbox;
		[NonSerialized] internal ValleyButtonMotion motion;
		[NonSerialized] internal Rect layout;
		[NonSerialized] public bool visible;
		[NonSerialized] public int priority;
		[NonSerialized] public string caption;
		[NonSerialized] public Color color;
	}

	[Serializable]
	public sealed class RewardView
	{
		public RectTransform rect;
		public Image icon;
		public TMP_Text label;
		public CanvasGroup group;
		[NonSerialized] public float elapsed;
		[NonSerialized] public bool active;
		[NonSerialized] public Vector2 from;
		[NonSerialized] public RectTransform destination;
	}

	/// <summary>Presentation only: updates pre-authored scene widgets from actual farm state.</summary>
	public sealed class ValleyExperience:MonoBehaviour
	{
		public GameManager game;
		public ValleyHUD hud;
		public Camera worldCamera;
		public ValleyCamera cameraController;
		public RectTransform root, markerLayer, rewardLayer, coinTarget, stockTarget, notice;
		public TMP_Text questLabel, coinLabel, questNumber, chapterLabel, guideLabel, focusLabel;
		public Image chapterProgress, zoneFade;
		public CanvasGroup noticeGroup,guideGroup;
		public Button focusButton,centerButton,zoomIn,zoomOut,questButton;
		public Button[] navigation;
		public Image[] activeIndicators,badges,actionIcons;
		public Sprite[] resourceSprites;
		public Sprite coinSprite,checkSprite,plotSprite;
		public AudioSource audioSource;
		public ParticleSystem actionBurst;
		public CanvasGroup levelBanner;
		public TMP_Text levelBannerText;
		private int displayedLevel=-1;
		private float levelAt=-100;
		private MaterialPropertyBlock outlineProperties;
		public AudioClip clickClip,successClip,errorClip;
		public WorldMarker[] markers;
		public RewardView[] rewards;
		private readonly int[] inventory=new int[8];
		private readonly List<WorldMarker> visible=new List<WorldMarker>();
		private readonly List<Rect> occupied=new List<Rect>();
		private int lastCoins,lastQuest,lastNotice=-1,zoneCount;
		private float shownCoins,noticeStart=-100,questChanged=-100,coinChanged=-100,zoneStart=-100,nextState;
		private bool initialized;
		private float stockChanged=-100,noticeShake=-100;
		private int visitedZoneCount=1;
		private static readonly string[] Pages={"stock","orders","tasks","shop","map"};
		private WorldMarker goal,hover;
		private Vector3 lastInteraction;
		private float lastInteractionAt=-100;
		private readonly Color ready=new Color(.40f,.72f,.24f,1);
		private readonly Color gold=new Color(1f,.79f,.25f,1);
		private readonly Color neutral=new Color(.99f,.94f,.81f,1);
		private readonly Color ink=new Color(.27f,.18f,.12f,1);

		private void Start()
		{
			if(game==null||hud==null||worldCamera==null)return;
			if(cameraController==null)cameraController=worldCamera.GetComponent<ValleyCamera>();
			foreach(var marker in markers)
			{
				var m=marker;
				if(m.button==null)continue;
				m.motion=m.button.GetComponent<ValleyButtonMotion>();
				m.button.onClick.AddListener(()=>Activate(m));
			}
			focusButton.onClick.AddListener(FocusGoal);
			questButton.onClick.AddListener(FocusGoal);
			centerButton.onClick.AddListener(()=>cameraController.Center());
			zoomIn.onClick.AddListener(()=>cameraController.ZoomBy(-1.3f));
			zoomOut.onClick.AddListener(()=>cameraController.ZoomBy(1.3f));
			game.ZoneChanged+=OnZoneChanged;
			ResetSnapshot();
			RefreshState();
		}
		private void OnDestroy(){if(game!=null)game.ZoneChanged-=OnZoneChanged;}
		private int CountZones()
		{
			int total=0;for(int i=0;i<3;i++)if(game.IsUnlocked((ZoneId)i))total++;return total;
		}
		private void ResetSnapshot()
		{
			if(!game.IsReady)return;
			lastCoins=game.Economy.Coins;shownCoins=lastCoins;lastQuest=game.Quest;zoneCount=CountZones();visitedZoneCount=zoneCount;
			for(int i=0;i<inventory.Length;i++)inventory[i]=game.Economy.Count((ItemId)i);
			initialized=true;
		}
		private void OnZoneChanged()
		{
			zoneStart=Time.unscaledTime;goal=null;hover=null;lastInteractionAt=-100;
			foreach(var r in rewards){r.active=false;r.rect.gameObject.SetActive(false);}
			// A new game can replace EconomyService; do not animate its starting balance.
			if(game.Quest==1){ResetSnapshot();visitedZoneCount=1;stockChanged=-100;}
			RefreshState();
		}
		public void PanelOpened(GameObject overlay)
		{
			if(overlay==null)return;
			var motion=overlay.GetComponentInChildren<ValleyModalMotion>(true);
			if(motion!=null)motion.Replay();
		}
		public void RememberInteraction(Transform target)
		{
			if(target==null)return;
			lastInteraction=target.position+Vector3.up*.8f;lastInteractionAt=Time.unscaledTime;
		}
		public void FocusSelection(Transform target)
		{
			RememberInteraction(target);
			if(cameraController==null||target==null)return;
			Vector3 right=worldCamera.transform.right;right.y=0;right.Normalize();
			cameraController.Focus(target.position+right*3.5f);
		}
		public void PlayClick()=>Play(clickClip,.55f);
		private void Play(AudioClip clip,float volume)
		{
			if(clip==null||audioSource==null||!game.IsReady)return;
			float gain=ValleySoundscape.SoundPreview>=0?ValleySoundscape.SoundPreview:game.CurrentSettings!=null?game.CurrentSettings.sound:.8f;
			if(gain>0)audioSource.PlayOneShot(clip,Mathf.Clamp01(gain*volume));
		}

		private void Update()
		{
			if(game==null||!game.IsReady)return;
			if(!initialized)ResetSnapshot();
			if(displayedLevel!=game.FarmLevel)
			{
				if(displayedLevel>=0&&game.FarmLevel>displayedLevel){levelAt=Time.unscaledTime;if(levelBannerText!=null)levelBannerText.text="Хозяйство · уровень "+game.FarmLevel+"!";}
				displayedLevel=game.FarmLevel;
			}
			if(levelBanner!=null){float age=Time.unscaledTime-levelAt;levelBanner.alpha=Mathf.Clamp01(age/.25f)*Mathf.Clamp01((3.5f-age)/.6f);levelBanner.transform.localScale=Vector3.one*(1+.06f*Pulse(age,.4f));}
			float now=Time.unscaledTime;
			if(now>=nextState){nextState=now+.10f;RefreshState();}
			if(lastNotice!=game.NoticeRevision)
			{
				lastNotice=game.NoticeRevision;noticeStart=now;
				string n=game.Notice.ToLowerInvariant();
				if(n.Contains("недостат")||n.Contains("не хватает")||n.Contains("недоступ")||n.StartsWith("нужно")||n.StartsWith("сначала"))
				{
					Play(errorClip,.75f);noticeShake=now;
					if(notice!=null)notice.GetComponent<Image>().color=new Color(.47f,.25f,.19f,.96f);
				}
				else
				{
					if(notice!=null)notice.GetComponent<Image>().color=new Color(.20f,.30f,.15f,.94f);
					if(n.Contains("посажены")||n.Contains("собран")||n.Contains("покупка выполнена")||n.Contains("кормление")||n.StartsWith("полив:")||n.StartsWith("забота:"))BurstAtInteraction();
				}
			}
			if(noticeGroup!=null)
			{
				float age=now-noticeStart;
				noticeGroup.alpha=Mathf.Clamp01(age/.15f)*Mathf.Clamp01((3.1f-age)/.40f);
				float shakeAge=now-noticeShake;
				float shake=shakeAge>=0&&shakeAge<.32f?Mathf.Sin(shakeAge*85)*8*(1-shakeAge/.32f):0;
				notice.anchoredPosition=new Vector2(shake,hud.WorldInputAllowed?165:65);
				notice.localScale=Vector3.one*(1+.035f*Mathf.Sin(Mathf.Clamp01(age/.3f)*Mathf.PI));
			}
			bool changed=false;
			if(game.Quest<lastQuest){ResetSnapshot();}
			if(game.Quest!=lastQuest){lastQuest=game.Quest;questChanged=now;changed=true;}
			int coins=game.Economy.Coins;
			if(coins!=lastCoins)
			{
				if(coins>lastCoins){Launch(coinSprite,"+"+(coins-lastCoins),coinTarget);changed=true;}
				coinChanged=now;lastCoins=coins;
			}
			for(int i=0;i<inventory.Length;i++)
			{
				int amount=game.Economy.Count((ItemId)i);
				if(amount>inventory[i]){Launch(resourceSprites[i],"+"+(amount-inventory[i]),stockTarget);changed=true;stockChanged=now;}
				inventory[i]=amount;
			}
			if(changed)Play(successClip,.9f);
			shownCoins=Mathf.Lerp(shownCoins,lastCoins,1-Mathf.Exp(-Time.unscaledDeltaTime*12));
			if(Mathf.Abs(shownCoins-lastCoins)<.6f)shownCoins=lastCoins;
			coinLabel.text=Mathf.RoundToInt(shownCoins).ToString();
			coinLabel.rectTransform.localScale=Vector3.one*(1+.14f*Pulse(now-coinChanged,.48f));
			questLabel.rectTransform.localScale=Vector3.one*(1+.055f*Pulse(now-questChanged,.60f));
			if(zoneFade!=null)
			{
				float alpha=.65f*(1-Mathf.Clamp01((now-zoneStart)/.35f));var c=zoneFade.color;c.a=alpha;zoneFade.color=c;
				zoneFade.enabled=alpha>.005f;
			}
			UpdateRewards();
		}

		private void BurstAtInteraction()
		{
			if(actionBurst==null||Time.unscaledTime-lastInteractionAt>5)return;
			actionBurst.transform.position=lastInteraction;actionBurst.Play();actionBurst.Emit(24);
		}
		private static float Pulse(float age,float length)=>age>=0&&age<length?Mathf.Sin(age/length*Mathf.PI):0;
		private void RefreshState()
		{
			if(!game.IsReady)return;
			int q=game.Quest;
			questNumber.text=q>16?"ФИНАЛ":"Q"+q.ToString("00");
			chapterLabel.text="Ур. "+game.FarmLevel+" · "+Mathf.Clamp(q-1,0,16)+"/16";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (game.Testing) chapterLabel.text = "ТЕСТ · без записи";
#endif
			chapterProgress.fillAmount=Mathf.Clamp01((q-1)/16f);
			string full=game.QuestText();
			questLabel.text=full.StartsWith("Q")&&full.Length>5?full.Substring(5):full;
			goal=null;
			int best=-1;
			foreach(var m in markers)
			{
				m.priority=0;m.caption="";m.color=neutral;m.visible=m.zone==game.CurrentZone;
				if(!m.visible){if(m.hitbox!=null)m.hitbox.enabled=false;continue;}
				switch(m.action)
				{
					case WorldAction.Plot:
						if(m.plot==null){m.visible=false;break;}
						var state=m.plot.State;var crop=m.plot.Snapshot();
						m.icon.sprite=state==PlotState.Empty?plotSprite:crop!=null?resourceSprites[(int)crop.crop]:plotSprite;
						m.caption=state==PlotState.Empty?"Посадить":state==PlotState.Growing?Seconds(m.plot.Remaining):state==PlotState.Ready?"Собрать":"Закрыто";
						m.progress.fillAmount=state==PlotState.Ready?1:state==PlotState.Growing&&crop!=null?1-m.plot.Remaining/Mathf.Max(1,crop.durationSeconds):0;
						if(state==PlotState.Ready){m.color=ready;m.priority=3;}
						if((q==1&&state==PlotState.Empty)||(q==2&&(state==PlotState.Ready||state==PlotState.Growing))||(q==6&&m.zone==ZoneId.Grove)||(q==11&&m.zone==ZoneId.Terraces)||(q==14&&!m.plot.IsUpgraded))
							m.priority=Mathf.Max(m.priority,5);
						if(state==PlotState.Locked)m.color=new Color(.72f,.68f,.60f);
						break;
					case WorldAction.Animal:
						if(m.pen==null||!m.pen.IsOwned){m.visible=false;break;}
						var production=m.pen.State;
						bool feed=game.Economy.Count(m.pen.Definition.feed.item)>=m.pen.Definition.feed.amount&&q>=3;
						m.caption=production==ProductionState.Ready?"Собрать":production==ProductionState.Producing?Seconds(m.pen.Remaining):feed?"Покормить":"Нужен корм";
						m.progress.fillAmount=production==ProductionState.Ready?1:production==ProductionState.Producing?1-m.pen.Remaining/Mathf.Max(1,m.pen.Duration):0;
						if(production==ProductionState.Ready){m.color=ready;m.priority=3;}
						if(q==3&&m.pen.Id==AnimalId.Chicken||q==8&&m.pen.Id==AnimalId.Sheep||q==12&&m.pen.Id==AnimalId.Cow)m.priority=5;
						if(q<3)m.visible=false;
						break;
					case WorldAction.Orders:
						m.visible=q>=4;m.caption=game.CanDeliver(true)||game.CanDeliver(false)?"Заказ готов":"Заказы";
						if(game.CanDeliver(true)||game.CanDeliver(false)){m.color=ready;m.priority=3;}
						if(q==4||q==9||q==13||q==14||q==5&&game.Orders<2)m.priority=5;
						break;
					case WorldAction.Well:
						Purchase(m,PurchaseId.Well,"Колодец",q==5&&!game.HasWell);break;
					case WorldAction.CowSite:
						Purchase(m,PurchaseId.Cow,"Коровник",q==11&&!game.Owned(PurchaseId.Cow));break;
					case WorldAction.SheepSite:
						Purchase(m,PurchaseId.Sheep,"Овчарня",q==8&&!game.Owned(PurchaseId.Sheep));break;
					case WorldAction.Workshop:
						if(!game.Owned(PurchaseId.Workshop))Purchase(m,PurchaseId.Workshop,"Мастерская",q==12);
						else
						{
							m.caption=game.WorkshopState==ProductionState.Ready?"Забрать сыр":game.WorkshopState==ProductionState.Producing?Seconds(game.WorkshopRemaining):"Сделать сыр";
							m.progress.fillAmount=game.WorkshopState==ProductionState.Ready?1:0;
							if(game.WorkshopState==ProductionState.Ready){m.color=ready;m.priority=3;}
							if(q==13)m.priority=5;
						}
						break;
					case WorldAction.Wood:
						m.visible=q>=7;m.caption=game.WoodAvailable>0?"Дерево · "+game.WoodAvailable:"Восстанавливается";
						if(game.WoodAvailable>0){m.priority=q==7?5:3;m.color=ready;}break;
					case WorldAction.Bridge:
						if(game.CanReaction||game.IsUnlocked(ZoneId.Terraces))
						{
							m.caption=game.CanReaction?"Точный сбор":"Тренировка";m.visible=true;
							m.priority=game.CanReaction?7:1;m.color=game.CanReaction?ready:neutral;
							m.progress.fillAmount=0;
						}
						else Purchase(m,PurchaseId.Bridge,"Мост",q==10&&!game.Owned(PurchaseId.Bridge));
						break;
					case WorldAction.MatchStation:
						m.visible=game.CanMatch||game.IsUnlocked(ZoneId.Grove);
						m.caption=game.CanMatch?"Три в ряд":"Игровой стол";
						m.priority=game.CanMatch?7:1;m.color=game.CanMatch?ready:neutral;
						m.progress.fillAmount=0;break;
					case WorldAction.Festival:
						Purchase(m,PurchaseId.Festival,"Ярмарка",q==15&&!game.Owned(PurchaseId.Festival));break;
					case WorldAction.Travel:
						m.caption="Карта долины";m.visible=q>=5;m.priority=0;break;
					case WorldAction.DecorStation:
						m.caption="Обустройство";m.visible=q>=2;m.priority=1;break;
					case WorldAction.MergeStation:
						m.caption="Слияние урожая";m.visible=q>=2;m.priority=1;break;
					case WorldAction.FishingStation:
						m.caption="Рыбалка";m.visible=game.IsUnlocked(ZoneId.Grove);m.priority=1;break;
					case WorldAction.Forage:
						m.visible=q>=2&&game.Living.ForageReady(m.zone,game.FarmSeconds);
						m.caption=m.zone==ZoneId.Yard?"Цветы":m.zone==ZoneId.Grove?"Грибы":"Дикие ягоды";
						m.color=ready;m.priority=2;break;
				}
				if(m.hitbox!=null)m.hitbox.enabled=m.visible;
				if(m.visible&&m.priority>=5)
				{
					int score=m.priority+(m.color==ready?2:0);
					if(score>best){best=score;goal=m;}
				}
				if(m.label!=null)m.label.text=m.caption;
				if(m.background!=null)m.background.color=m.color==ready?new Color(.84f,.97f,.71f):Color.white;
			}
			bool show=hud.WorldInputAllowed;
			guideGroup.alpha=show?1:0;guideGroup.blocksRaycasts=show;guideGroup.interactable=show;
			guideLabel.text=Guide(q);
			focusButton.gameObject.SetActive(show&&q<=16);
			focusLabel.text=game.CanMatch&&game.CurrentZone!=ZoneId.Yard||game.CanReaction&&game.CurrentZone!=ZoneId.Grove?"Карта":goal!=null?"К цели":"Что дальше?";
			centerButton.gameObject.SetActive(show||hud.DecorationInputAllowed);zoomIn.gameObject.SetActive(show||hud.DecorationInputAllowed);zoomOut.gameObject.SetActive(show||hud.DecorationInputAllowed);
			string screen=hud.CurrentScreen;
			for(int i=0;i<activeIndicators.Length;i++)activeIndicators[i].enabled=screen==Pages[i];
			bool canBuy=false;
			for(int i=0;i<7;i++)
			{
				var id=(PurchaseId)i;
				if(id!=PurchaseId.PlotUpgrade&&game.PurchaseAvailable(id)&&game.CanAfford(id)){canBuy=true;break;}
			}
			if(screen=="stock")stockChanged=-100;
			badges[0].enabled=Time.unscaledTime-stockChanged<8;
			badges[1].enabled=game.CanDeliver(true)||game.CanDeliver(false);
			badges[2].enabled=Time.unscaledTime-questChanged<4;
			badges[3].enabled=canBuy;
			int count=CountZones();if(count>zoneCount)zoneCount=count;
			if(screen=="map")visitedZoneCount=count;
			badges[4].enabled=count>visitedZoneCount;
			UpdateActionIcons();
		}

		private void Purchase(WorldMarker m,PurchaseId id,string name,bool goalNow)
		{
			bool owned=game.Owned(id);
			m.visible=!owned&&game.Quest>=Mathf.Max(1,(game.ShopItem(id)?.unlockQuest??99)-1);
			if(!m.visible)return;
			bool can=game.PurchaseAvailable(id)&&game.CanAfford(id);
			m.caption=can?name+" · купить":name+" · "+game.PurchaseHint(id);
			m.color=can?ready:neutral;
			m.priority=goalNow?5:can?2:1;
			m.progress.fillAmount=0;
		}
		private static string Seconds(float value)
		{
			int s=Mathf.Max(0,Mathf.CeilToInt(value));return s>=60?(s/60)+":"+(s%60).ToString("00"):s+" с";
		}
		private string Guide(int q)
		{
			switch(q)
			{
				case 1:return "Нажмите на пустую грядку и выберите пшеницу.";
				case 2:return "Зелёная метка означает, что урожай готов.";
				case 3:return "Курятник: покормите курицу и соберите яйца.";
				case 4:return "Откройте доску заказов и сдайте продукты.";
				case 5:return game.CanMatch?"Сыграйте за деревянным столом во дворе.":"Колодец и второй заказ откроют игровой стол." ;
				case 6:return game.CurrentZone==ZoneId.Grove?"Посадите морковь на грядках рощи.":"Откройте карту и перейдите в рощу.";
				case 7:return "Древесина хранится в лесной части рощи.";
				case 8:return "Овца появится после покупки. Собирайте шерсть.";
				case 10:return game.CanReaction?(game.CurrentZone==ZoneId.Grove?"Подойдите к стойке испытания у переправы.":"Вернитесь в рощу к переправе."):"Купите ремонт моста в лавке.";
				case 11:return "Ягодные грядки на террасах; коровник — во дворе.";
				case 12:return "Молоко и мастерская нужны для производства сыра.";
				case 13:return "Откройте мастерскую, когда будет готово молоко.";
				case 14:return "Выберите грядку для улучшения и завершите заказы.";
				case 15:return "Подготовьте праздничное оформление в лавке.";
				case 16:return "Финальная поставка доступна в журнале.";
				default:return "Перемещайте камеру, собирайте урожай и развивайте хозяйство.";
			}
		}

		public bool TryWorldClick(Collider hit)
		{
			if(hit==null)return false;
			foreach(var m in markers)if(m.visible&&m.zone==game.CurrentZone&&m.hitbox==hit){Activate(m);return true;}
			return false;
		}

		private void Activate(WorldMarker m)
		{
			if(!hud.WorldInputAllowed||m==null)return;
			RememberInteraction(m.anchor);
			switch(m.action)
			{
				case WorldAction.Plot:hud.SelectPlot(m.plot);break;
				case WorldAction.Animal:hud.SelectAnimal(m.pen);break;
				case WorldAction.Orders:hud.OpenOrders();break;
				case WorldAction.Workshop:if(game.Owned(PurchaseId.Workshop))hud.OpenWorkshop();else hud.OpenShop();break;
				case WorldAction.Wood:game.CollectWood();break;
				case WorldAction.Travel:hud.OpenMap();break;
				case WorldAction.MatchStation:hud.OpenMatchStation();break;
				case WorldAction.DecorStation:case WorldAction.MergeStation:case WorldAction.FishingStation:case WorldAction.Forage:hud.OpenLiving(m.action);break;
				case WorldAction.Bridge:
					if(game.CanReaction||game.IsUnlocked(ZoneId.Terraces))hud.OpenReactionStation();else hud.OpenShop();
					break;
				case WorldAction.SheepSite:case WorldAction.CowSite:hud.OpenAnimalShop();break;
				default:hud.OpenShop();break;
			}
		}
		private void FocusGoal()
		{
			if(!hud.WorldInputAllowed)return;
			RefreshState();
			if(game.CanMatch&&game.CurrentZone!=ZoneId.Yard||game.CanReaction&&game.CurrentZone!=ZoneId.Grove){hud.OpenMap();return;}
			if(goal!=null){cameraController.Focus(goal.anchor.position);return;}
			int q=game.Quest;
			if((q==6||q==7||q==8)&&game.IsUnlocked(ZoneId.Grove)&&game.CurrentZone!=ZoneId.Grove){hud.OpenMap();return;}
			if(q==11&&game.CurrentZone!=ZoneId.Terraces&&game.IsUnlocked(ZoneId.Terraces)){hud.OpenMap();return;}
			if(q==4||q==9||q==13||q==14){hud.OpenOrders();return;}
			if(q==10||q==15||q==12||q==5){hud.OpenShop();return;}
			hud.OpenTasks();
		}

		private WorldMarker HoveredMarker()
		{
			// A label appearing over its own collider must keep the same hover priority.
			if(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject())
			{
				foreach(var m in markers)
					if(m.visible&&m.zone==game.CurrentZone&&m.motion!=null&&m.motion.PointerOver)return m;
				return null;
			}
			if(!Physics.Raycast(worldCamera.ScreenPointToRay(Input.mousePosition),out var hit,200))return null;
			var plot=hit.collider.GetComponentInParent<CropPlot>();
			var pen=hit.collider.GetComponentInParent<AnimalPen>();
			foreach(var m in markers)
				if(m.zone==game.CurrentZone&&((plot!=null&&m.plot==plot)||(pen!=null&&m.pen==pen)||m.hitbox==hit.collider))return m;
			return null;
		}

		private const float BobAmplitude=3f;

		private bool ProjectMarker(WorldMarker m,Rect bounds)
		{
			var point=worldCamera.WorldToScreenPoint(m.anchor.TransformPoint(m.offset));
			if(point.z<=0||!RectTransformUtility.ScreenPointToLocalPointInRectangle(markerLayer,point,null,out Vector2 p))
				return false;

			// Reserve the full animation envelope. Only the visuals move inside it.
			Vector2 size=m.rect.rect.size*ValleyButtonMotion.HoverScale;
			if(m.priority>=3)size.y+=2*BobAmplitude;
			m.layout=new Rect(p-size*.5f,size);
			return m.layout.xMin>=bounds.xMin&&m.layout.xMax<=bounds.xMax&&
				m.layout.yMin>=bounds.yMin&&m.layout.yMax<=bounds.yMax;
		}

		private static void SpaceEntranceMarkers(WorldMarker decor,WorldMarker travel,Rect bounds)
		{
			if(decor==null||travel==null)return;
			const float gap=12f;
			float missing=decor.layout.xMax+gap-travel.layout.xMin;
			if(missing<=0||bounds.width<decor.layout.width+gap+travel.layout.width)return;

			// Split the displacement, passing any excess to the other side near a screen edge.
			float left=Mathf.Clamp(missing*.5f,missing-(bounds.xMax-travel.layout.xMax),decor.layout.xMin-bounds.xMin);
			decor.layout.x-=left;
			travel.layout.x+=missing-left;
		}

		private void LateUpdate()
		{
			if(game==null||!game.IsReady||root==null)return;
			bool world=hud.WorldInputAllowed;
			hover=world&&Input.touchCount==0&&!cameraController.GestureActive?HoveredMarker():null;
			Rect bounds=markerLayer.rect;
			bounds.xMin+=12;bounds.xMax-=12;bounds.yMin+=158;bounds.yMax-=125;
			WorldMarker decor=null,travel=null;
			visible.Clear();occupied.Clear();
			foreach(var m in markers)
			{
				bool selected=hud.SelectedObject!=null&&m.anchor==hud.SelectedObject;
				bool highlighted=m==hover||selected;
				if(m.silhouettes!=null)
				{
					bool showOutline=highlighted&&m.zone==game.CurrentZone;
					foreach(var outline in m.silhouettes)
					{
						if(outline==null)continue;
						var original=outline.transform.parent!=null?outline.transform.parent.GetComponent<MeshRenderer>():null;
						outline.enabled=showOutline&&original!=null&&original.enabled;
						if(showOutline){if(outlineProperties==null)outlineProperties=new MaterialPropertyBlock();outlineProperties.SetColor("_OutlineColor",selected?gold:neutral);outline.SetPropertyBlock(outlineProperties);}
					}
				}
				if(m.outline!=null)
				{
					bool show=m.zone==game.CurrentZone&&(highlighted||m.visible&&world&&(m.priority>=5||m.priority==3));
					m.outline.enabled=show;
					if(show)
					{
						Color c=selected?gold:m==hover?neutral:m.color==ready?ready:gold;
						c.a=highlighted?1:.55f+.24f*Mathf.Sin(Time.unscaledTime*3);
						m.outline.startColor=m.outline.endColor=c;
						m.outline.widthMultiplier=highlighted?.085f:.05f;
					}
				}
				if(!world||!m.visible||!ProjectMarker(m,bounds)){m.rect.gameObject.SetActive(false);continue;}
				if(m.action==WorldAction.DecorStation)decor=m;
				if(m.action==WorldAction.Travel)travel=m;
				visible.Add(m);
			}
			SpaceEntranceMarkers(decor,travel,bounds);
			visible.Sort((a,b)=>(b.priority+(b==hover?10:0)).CompareTo(a.priority+(a==hover?10:0)));
			foreach(var m in visible)
			{
				bool allowed=true;
				foreach(var other in occupied)if(other.Overlaps(m.layout)){allowed=false;break;}
				m.rect.gameObject.SetActive(allowed);
				if(!allowed)continue;
				occupied.Add(m.layout);
				Vector2 p=m.layout.center;
				if(m.priority>=3)p.y+=Mathf.Sin(Time.unscaledTime*3.2f+m.anchor.position.x)*BobAmplitude;
				m.rect.anchoredPosition=p;
			}
			// HUD refreshes text periodically; the presentation owns the animated value.
			coinLabel.text=Mathf.RoundToInt(shownCoins).ToString();
		}

		private void UpdateActionIcons()
		{
			if(actionIcons==null)return;
			var selected=hud.SelectedObject;var plot=selected!=null?selected.GetComponent<CropPlot>():null;
			for(int i=0;i<actionIcons.Length;i++)
			{
				var image=actionIcons[i];if(image==null)continue;
				bool show=plot!=null&&hud.CurrentScreen=="plot"&&plot.State==PlotState.Empty&&i==0;
				image.enabled=show;
				if(show)image.sprite=resourceSprites[(int)plot.Zone];
				var label=image.transform.parent.GetComponentInChildren<TMP_Text>(true);
				if(label!=null){var r=label.rectTransform;r.offsetMin=new Vector2(show?52:0,r.offsetMin.y);r.offsetMax=new Vector2(0,r.offsetMax.y);}
			}
		}

		private void Launch(Sprite sprite,string amount,RectTransform destination)
		{
			foreach(var r in rewards)
			{
				if(r.active)continue;
				Vector3 pos=Time.unscaledTime-lastInteractionAt<4?lastInteraction:game.ZoneOrigin()+Vector3.up;
				var screen=worldCamera.WorldToScreenPoint(pos);
				RectTransformUtility.ScreenPointToLocalPointInRectangle(rewardLayer,screen,null,out r.from);
				if(screen.z<=0||!rewardLayer.rect.Contains(r.from))r.from=Vector2.zero;
				r.destination=destination;r.icon.sprite=sprite;r.label.text=amount;r.elapsed=0;r.active=true;
				r.rect.gameObject.SetActive(true);r.group.alpha=1;r.rect.anchoredPosition=r.from;
				return;
			}
		}
		private void UpdateRewards()
		{
			foreach(var r in rewards)
			{
				if(!r.active)continue;
				r.elapsed+=Time.unscaledDeltaTime;
				float t=Mathf.Clamp01(r.elapsed/.82f);
				Vector2 end=rewardLayer.InverseTransformPoint(r.destination.position);
				float ease=t*t*(3-2*t);
				r.rect.anchoredPosition=Vector2.Lerp(r.from,end,ease)+Vector2.up*(Mathf.Sin(t*Mathf.PI)*92);
				r.rect.localScale=Vector3.one*Mathf.Lerp(1.06f,.56f,t);
				r.group.alpha=1-Mathf.Clamp01((t-.8f)/.2f);
				if(t>=1){r.active=false;r.rect.gameObject.SetActive(false);}
			}
		}
	}
}
