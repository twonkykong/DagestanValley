using System;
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
	/// <summary>Bindings to a pre-authored Canvas. No UI elements are instantiated at runtime.</summary>
	public sealed class ValleyHUD : MonoBehaviour
	{
		[SerializeField] private GameManager game;
		[SerializeField] private Camera worldCamera;
		[SerializeField] private RectTransform safeArea;
		[SerializeField] private TMP_Text questLabel, coinLabel, zoneLabel, noticeLabel;
		[SerializeField] private Button tasksButton,shopButton,mapButton,ordersButton,stockButton,pauseButton;
		[SerializeField] private GameObject panel;
		[SerializeField] private TMP_Text panelTitle,panelBody;
		[SerializeField] private Button closeButton;
		[SerializeField] private Button[] actions;
		[SerializeField] private TMP_Text[] actionLabels;
		[SerializeField] private GameObject matchPanel,reactionPanel;
		[SerializeField] private TMP_Text miniLabel,reactionLabel;
		[SerializeField] private Button[] matchCells;
		[SerializeField] private TMP_Text[] matchLabels;
		[SerializeField] private Button matchRetry,matchClose,reactionStop,reactionRetry,reactionClose;
		[SerializeField] private RectTransform reactionTrack,reactionTarget,reactionMarker;
		[SerializeField] private ValleyCardViews cards;
		[SerializeField] private Image[] matchIcons;
		[SerializeField] private Sprite[] matchSprites;
		[SerializeField] private Sprite secondaryActionSprite;
		[SerializeField] private Material cartoonPrimaryAction,cartoonSecondaryAction;
		private Sprite primaryActionSprite;
		private bool[] actionUsed;
		private string settingsBack="pause";
		private CropPlot plot;
		private AnimalPen animal;
		private Action[] handlers;
		private string screen="";
		private float nextRefresh;
		private float noticeUntil;
		private int lastNoticeRevision=-1;
		private bool pointerMoved;
		private int pointerId=-2;
		[SerializeField] private ValleyExperience experience;
		public string CurrentScreen=>screen;
		public bool WorldInputAllowed=>screen=="";
		public bool DecorationInputAllowed=>screen=="decorate";
		[SerializeField] private ValleyLivingActivities living;
		public bool EnterLiving(string page)
		{
			if(!WorldInputAllowed||living==null)return false;
			screen=page;ClearSelection();panel.SetActive(false);matchPanel.SetActive(false);reactionPanel.SetActive(false);Time.timeScale=1;return true;
		}
		public void OpenLiving(WorldAction action){if(living!=null&&WorldInputAllowed)living.Open(action);}
		public void ExitLiving(){if(living!=null)living.Hide();Close();}
		public Transform SelectedObject=>plot!=null?plot.transform:animal!=null?animal.transform:null;
		private bool pointerTracking;
		private Vector2 start;
		private MatchBoard board=new MatchBoard();
		private int chosen=-1,attempts,hits;
		private float phase;
		private bool reactionEnded,miniBusy,miniResult,miniWon,practice;private float reactionHold;
		[SerializeField] private ValleyMiniResult resultView;
		[SerializeField] private ValleySoundscape soundscape;
		private static readonly string[] TileNames={"Морковь","Ягода","Зерно","Лист"};
		private static readonly Color32[] TileColors={new Color32(220,146,69,255),new Color32(169,86,103,255),new Color32(222,191,106,255),new Color32(112,151,87,255)};

		private void Start()
		{
			handlers=new Action[actions.Length];
			if(actions.Length>0)primaryActionSprite=actions[0].image.sprite;
			actionUsed=new bool[actions.Length];
			if(cards!=null)cards.Bind(game,()=>Close(),()=>Show(settingsBack));
			if(resultView!=null)resultView.BindExit(Close);
			for(int i=0;i<actions.Length;i++) { int k=i;actions[i].onClick.AddListener(()=>handlers[k]?.Invoke()); }
			for(int i=0;i<matchCells.Length;i++) { int k=i;matchCells[i].onClick.AddListener(()=>SelectTile(k)); }
			tasksButton.onClick.AddListener(()=>Show("tasks"));
			shopButton.onClick.AddListener(OpenShop);
			mapButton.onClick.AddListener(()=>Show("map"));
			ordersButton.onClick.AddListener(()=>Show("orders"));
			stockButton.onClick.AddListener(()=>Show("stock"));
			pauseButton.onClick.AddListener(()=>Show("pause"));
			closeButton.onClick.AddListener(Back);
			matchClose.onClick.AddListener(Close);matchRetry.onClick.AddListener(()=>{if(!miniBusy)StartMatch();});
			reactionClose.onClick.AddListener(Close);reactionRetry.onClick.AddListener(()=>{if(!miniBusy)StartReaction();});
			reactionStop.onClick.AddListener(StopReaction);
			game.Completed+=OnCompleted;
			game.ZoneChanged+=ClearSelection;
			Close();
			if(cards!=null&&!ValleyMainMenu.MenuInBuild)Show("menu");
			Refresh();
		}
		private void OnDestroy()
		{
			Time.timeScale=1;
			if(game!=null) { game.Completed-=OnCompleted;game.ZoneChanged-=ClearSelection; }
		}
		private void ReturnToMenu(){game.Save();Time.timeScale=1;if(ValleyMainMenu.MenuInBuild)UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");else Show("menu");}
		private void ClearSelection() { plot=null;animal=null; }
		private void OnCompleted()=>Show("final");
		private void Update()
		{
			if(!game.IsReady) return;
			var area=Screen.safeArea;
			if(Screen.width>0&&Screen.height>0)
			{
				safeArea.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);
				safeArea.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
			}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
			if (Input.GetKeyDown(KeyCode.F8))
			{
				if (screen == "test") Close();
				else if (screen == "" || screen == "pause") Show("test");
			}
#endif
			if(Input.GetKeyDown(KeyCode.Escape)) Back();
			if(screen=="")
			{
				if(Input.touchCount==1)
				{
					var t=Input.GetTouch(0);
					if(t.phase==TouchPhase.Began) Begin(t.position,t.fingerId);
					if(t.phase==TouchPhase.Moved) Track(t.position);
					if(t.phase==TouchPhase.Ended&&pointerId==t.fingerId) End(t.position);
					if(t.phase==TouchPhase.Canceled) pointerTracking=false;
				}
				else if(Input.touchCount>1){pointerTracking=false;pointerMoved=true;}
				else
				{
					if(Input.GetMouseButtonDown(0)) Begin(Input.mousePosition,-1);
					if(Input.GetMouseButton(0))Track(Input.mousePosition);
					if(Input.GetMouseButtonUp(0)&&pointerId==-1) End(Input.mousePosition);
				}
			}
			if(screen=="reaction"&&!reactionEnded&&!miniBusy&&Time.unscaledTime>=reactionHold)
			{
				phase+=Time.unscaledDeltaTime*(.78f+attempts*.12f+(practice?.14f:0));
				float x=Mathf.PingPong(phase,1);
				reactionMarker.anchorMin=new Vector2(x,0);reactionMarker.anchorMax=new Vector2(x,1);
			}
			if(Time.unscaledTime>=nextRefresh) { nextRefresh=Time.unscaledTime+0.18f;Refresh(); }
		}
		private void Begin(Vector2 p,int id)
		{
			pointerTracking=EventSystem.current==null||!(id<0?EventSystem.current.IsPointerOverGameObject():EventSystem.current.IsPointerOverGameObject(id));
			start=p;pointerMoved=false;pointerId=id;
		}
		private void End(Vector2 p)
		{
			if(!pointerTracking) return;pointerTracking=false;
			if(pointerMoved||Moved(p)) return;
			if(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(pointerId))return;
			if(!Physics.Raycast(worldCamera.ScreenPointToRay(p),out RaycastHit hit,200)) return;
			var hitPlot=hit.collider.GetComponentInParent<CropPlot>();var hitAnimal=hit.collider.GetComponentInParent<AnimalPen>();
			if(hitPlot!=null)SelectPlot(hitPlot);else if(hitAnimal!=null)SelectAnimal(hitAnimal);else if(experience!=null)experience.TryWorldClick(hit.collider);
		}
		private bool Moved(Vector2 p)
		{
			float threshold=Mathf.Max(9,Screen.height*.012f);return (p-start).sqrMagnitude>threshold*threshold;
		}
		private void Track(Vector2 p){if(pointerTracking&&Moved(p))pointerMoved=true;}
		public void SelectPlot(CropPlot value)
		{
			if(value==null||value.Zone!=game.CurrentZone||!game.IsUnlocked(value.Zone))return;
			plot=value;animal=null;if(experience!=null)experience.FocusSelection(value.transform);Show("plot");
		}
		public void SelectAnimal(AnimalPen value)
		{
			if(value==null||game.CurrentZone!=(value.Id==AnimalId.Sheep?ZoneId.Grove:ZoneId.Yard))return;
			plot=null;animal=value;if(experience!=null)experience.FocusSelection(value.transform);Show("animal");
		}
		public void OpenOrders()=>Show("orders");
		public void OpenShop(){if(cards!=null)cards.SelectShopCategory(0);Show("shop");}
		public void OpenAnimalShop(){if(cards!=null)cards.SelectShopCategory(1);Show("shop");}
		public void OpenWorkshop()=>Show("workshop");
		public void OpenTasks()=>Show("tasks");
		public void OpenMatchStation()
		{
			if(!WorldInputAllowed||game.CurrentZone!=ZoneId.Yard)return;
			if(game.CanMatch||game.IsUnlocked(ZoneId.Grove))StartMatch();
		}
		public void OpenReactionStation()
		{
			if(!WorldInputAllowed||game.CurrentZone!=ZoneId.Grove)return;
			if(game.CanReaction||game.IsUnlocked(ZoneId.Terraces))StartReaction();
		}
		public void OpenMap()=>Show("map");
		public void Back()
		{
			if(screen=="contracts")Show("tasks");
			else if(screen=="settings")Show(settingsBack);
			else if(screen=="credits"||screen=="confirm")Show("menu");
			else if(screen=="menu")Close();
			else if(screen!="")Close();
			else Show("pause");
		}
		private void Show(string name)
		{
			if(living!=null)living.Hide();
			bool changed=screen!=name;screen=name;panel.SetActive(true);matchPanel.SetActive(false);reactionPanel.SetActive(false);
			if(name!="plot"&&name!="animal")ClearSelection();
			if(changed&&experience!=null)experience.PanelOpened(panel);
			Time.timeScale=name=="test"||name=="pause"||name=="confirm"||name=="final"||name=="menu"||name=="settings"||name=="credits"?0:1;
			if(name=="menu")game.Save();
			if(cards!=null&&name=="settings")cards.BeginSettings();
			Refresh();
		}
		private void Close()
		{
			if(miniBusy)return;
			if(living!=null)living.Hide();
			if(miniResult&&miniWon&&!practice){ContinueMini();return;}
			miniResult=false;if(resultView!=null)resultView.Hide();
			screen="";panel.SetActive(false);matchPanel.SetActive(false);reactionPanel.SetActive(false);if(cards!=null)cards.HideAll();
			Time.timeScale=1;pointerTracking=false;ClearSelection();
		}
		private void ActionAt(int i,string title,Action call,bool enabled=true)
		{
			if(i>=actions.Length) return;
			actionUsed[i]=true;
			actions[i].gameObject.SetActive(true);actionLabels[i].text=title;
			handlers[i]=()=>{if(experience!=null)experience.RememberInteraction(SelectedObject);call?.Invoke();Refresh();};actions[i].interactable=enabled;
		}
		private void Refresh()
		{
			if(!game.IsReady) return;
			if(experience==null)questLabel.text=game.QuestText();
			coinLabel.text=game.Economy.Coins.ToString();
			zoneLabel.text=GameManager.ZoneNames[(int)game.CurrentZone];
			if(lastNoticeRevision!=game.NoticeRevision){lastNoticeRevision=game.NoticeRevision;noticeUntil=Time.unscaledTime+3.1f;}
			noticeLabel.text=game.Notice;
			if(noticeLabel.transform.parent!=null)noticeLabel.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(game.Notice)&&Time.unscaledTime<noticeUntil);
			if(!panel.activeSelf||handlers==null) return;
			Array.Clear(actionUsed,0,actionUsed.Length);
			panelBody.gameObject.SetActive(true);
			var bodyRect=panelBody.rectTransform;bool detailMode=cards!=null&&(screen=="plot"||screen=="animal");
			bodyRect.anchoredPosition=new Vector2(detailMode?95:0,-178);bodyRect.sizeDelta=new Vector2(detailMode?-245:-55,194);
			panelBody.text="";
			if(cards!=null)cards.Show(screen);
			switch(screen)
			{
				case "plot":
					if(plot==null){Close();return;}
					panelTitle.text="Террасная грядка";
					if(cards!=null)cards.RefreshPlot(plot);
					panelBody.text=plot.State==PlotState.Growing?"До урожая: "+Mathf.CeilToInt(plot.Remaining)+" с":plot.State==PlotState.Ready?"Урожай созрел!":"Выберите культуру. Семена бесплатны.";
					if(plot.State==PlotState.Empty)
					{
						CropId c=(CropId)plot.Zone;
						ActionAt(0,"Посадить: "+GameManager.ResourceNames[(int)c],()=>game.Plant(plot,c),game.CropAvailable(c,plot.Zone));
						panelBody.text="Здесь растёт "+GameManager.ResourceNames[(int)c].ToLowerInvariant()+". Семена бесплатны.";
					}
					else if(plot.State==PlotState.Ready) ActionAt(0,"Собрать урожай",()=>game.ActOnPlot(plot));
					else if(plot.State==PlotState.Growing&&game.HasWell)ActionAt(0,game.CanWater(plot)?"Полить":"Уже полито",()=>game.Water(plot),game.CanWater(plot));
					if(!plot.IsUpgraded)
					{
						var upgrade=game.ShopItem(PurchaseId.PlotUpgrade);
						if(upgrade!=null)ActionAt(3,"Улучшить · "+upgrade.coinPrice,()=>game.Buy(PurchaseId.PlotUpgrade,plot),plot.State!=PlotState.Locked&&game.PurchaseAvailable(PurchaseId.PlotUpgrade)&&game.CanAfford(PurchaseId.PlotUpgrade));
						if(upgrade!=null&&!game.CanAfford(PurchaseId.PlotUpgrade))panelBody.text+="\n"+game.PurchaseHint(PurchaseId.PlotUpgrade);
					}
					else panelBody.text+="\nУлучшено: +1 к урожаю.";
					break;
				case "animal":
					if(animal==null){Close();return;}
					panelTitle.text=animal.Definition.displayName;
					if(cards!=null)cards.RefreshAnimal(animal);
					panelBody.text=!animal.IsOwned?"Сначала купите животное.":animal.State==ProductionState.Producing?"Продукция через "+Mathf.CeilToInt(animal.Remaining)+" с":animal.State==ProductionState.Ready?"Продукция готова":"Корм: "+GameManager.ResourceNames[(int)animal.Definition.feed.item]+" ×"+animal.Definition.feed.amount;
					bool feed=game.Economy.Count(animal.Definition.feed.item)>=animal.Definition.feed.amount;
					if(animal.State==ProductionState.Waiting&&animal.IsOwned)
						panelBody.text+="\nВ наличии: "+game.Economy.Count(animal.Definition.feed.item)+(game.Quest<3?"\nСначала соберите пшеницу.":"");
					if(animal.State==ProductionState.Producing)ActionAt(0,game.CanCare(animal)?"Позаботиться":"Уже позаботились",()=>game.Care(animal),game.CanCare(animal));
					else ActionAt(0,animal.State==ProductionState.Ready?"Собрать продукцию":"Покормить",()=>game.ActOnAnimal(animal),animal.IsOwned&&game.Quest>=3&&(animal.State==ProductionState.Ready||animal.State==ProductionState.Waiting&&feed));
					break;
				case "workshop":
					panelTitle.text="Сырная мастерская";
					panelBody.text=game.WorkshopState==ProductionState.Ready?"Сыр готов! Заберите продукцию.":game.WorkshopState==ProductionState.Producing?"До готовности: "+Mathf.CeilToInt(game.WorkshopRemaining)+" с":"Из 2 молока получится 1 сыр.\nМолоко в наличии: "+game.Economy.Count(ItemId.Milk);
					ActionAt(0,game.WorkshopState==ProductionState.Ready?"Забрать сыр":game.WorkshopState==ProductionState.Producing?"Готовится":"Приготовить сыр",game.Workshop,game.Owned(PurchaseId.Workshop)&&(game.WorkshopState==ProductionState.Ready||game.WorkshopState==ProductionState.Waiting&&game.Economy.Count(ItemId.Milk)>=2));
					break;
				case "tasks":
					panelTitle.text="Журнал заданий";panelBody.text=game.QuestText()+"\n\nЗаказы: "+game.Orders+" · сюжетные "+game.StoryOrders+"/11";
					if(cards!=null&&cards.HasJournal){panelBody.gameObject.SetActive(false);cards.RefreshJournal();}
					if(game.CurrentZone==ZoneId.Grove) ActionAt(1,"Собрать полено · "+game.WoodAvailable,game.CollectWood,game.WoodAvailable>0);
					if(game.Owned(PurchaseId.Workshop)) ActionAt(2,game.WorkshopState==ProductionState.Ready?"Забрать сыр":game.WorkshopState==ProductionState.Producing?"Сыр: "+Mathf.CeilToInt(game.WorkshopRemaining)+" с":"Приготовить сыр",game.Workshop,game.WorkshopState!=ProductionState.Producing);
					if(game.Quest>=4)ActionAt(5,"Поручения · "+game.ContractCount+"/16",()=>Show("contracts"));
					if(game.Quest==16) {panelBody.text+="\n"+GameManager.Describe(BalanceDefaults.FestivalOrder());ActionAt(3,"Отправить на ярмарку",game.Finish);}
					break;
				case "contracts":
					panelTitle.text="Поручения жителей";
					var available=game.OpenContracts();
					panelBody.text="Выполнено "+game.ContractCount+"/16. Дополнительные заказы дают монеты и учитываются в общем прогрессе.";
					if(available.Length==0)panelBody.text+="\nНовые поручения открываются по сюжету.";
					for(int i=0;i<Mathf.Min(4,available.Length);i++){int id=available[i];ActionAt(i,game.ContractText(id),()=>game.DeliverContract(id),game.CanContract(id));}
					ActionAt(6,"В журнал",()=>Show("tasks"));break;
				case "orders":
					panelTitle.text="Доска заказов";
					if(cards!=null){panelBody.gameObject.SetActive(false);cards.RefreshOrders();break;}
					panelBody.text=game.OrderText(true)+"\n\n"+game.OrderText(false);
					ActionAt(0,"Сдать сюжетный заказ",()=>game.Deliver(true),game.StoryAvailable);
					ActionAt(1,"Сдать повторяемый заказ",()=>game.Deliver(false),game.Quest>=4);
					break;
				case "stock":
					panelTitle.text="Склад ресурсов";
					if(cards!=null){panelBody.gameObject.SetActive(false);cards.RefreshStock();}
					else for(int i=0;i<8;i++)panelBody.text+=GameManager.ResourceNames[i]+"  "+game.Economy.Count((ItemId)i)+"\n";
					break;
				case "shop":
					panelTitle.text="Лавка аула";
					if(cards!=null){panelBody.gameObject.SetActive(false);cards.RefreshShop();break;}
					panelBody.text="Монеты: "+game.Economy.Coins+"\nУлучшение грядки — через её карточку.";
					for(int i=0;i<7;i++)
					{
						PurchaseId id=(PurchaseId)i;var item=game.ShopItem(id);
						if(item==null||id==PurchaseId.PlotUpgrade) continue;
						string title=item.displayName+" · "+item.coinPrice+(id==PurchaseId.Bridge?" + 5 дерева":"");
						if(game.Owned(id)) title=item.displayName+" · куплено";
						ActionAt(i,title,()=>game.Buy(id,null),game.PurchaseAvailable(id));
					}
					break;
				case "map":
					panelTitle.text="Карта долины";
					if(cards!=null){panelBody.gameObject.SetActive(false);cards.RefreshMap();}
					else
					{
						panelBody.text="Три места одного горного хозяйства.";
						for(int i=0;i<3;i++){ZoneId z=(ZoneId)i;ActionAt(i,GameManager.ZoneNames[i]+(game.IsUnlocked(z)?"":" · закрыто"),()=>{game.FocusZone(z);Close();},game.IsUnlocked(z));}
					}
					break;
				case "pause":
					panelTitle.text="Пауза";panelBody.text="";
					ActionAt(0,"Продолжить",Close);
					ActionAt(1,"Настройки",()=>{settingsBack="pause";Show("settings");});
					ActionAt(2,"В меню",ReturnToMenu);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
					ActionAt(3,game.Testing ? "Тест · без сохранения" : "Чит-панель",()=>Show("test"));
					break;
				case "test":
					panelTitle.text = "Чит-панель";
					panelBody.text = game.QuestText() + "\nМонеты: " + game.Economy.Coins
						+ "    Заказы: " + game.Orders + "\n"
						+ (game.Testing ? "Тест активен. Прогресс не сохраняется." : "Первая команда запустит временный тест.");
					ActionAt(0, "+1 квест", game.TestNextQuest, !game.Complete);
					ActionAt(1, "+1 000 монет", game.TestCoins);
					ActionAt(2, "+10 всех ресурсов", game.TestStock);
					ActionAt(3, "Завершить таймеры", game.TestTimers);
					ActionAt(4, "Открыть все зоны", game.TestZones);
					ActionAt(5, "Овца и корова", game.TestAnimals);
					ActionAt(6, "Отменить тест", () => { game.UndoTest(); Close(); }, game.Testing);
#endif
					break;
				case "menu":
					panelTitle.text="Дагестанская долина";panelBody.text="История горного хозяйства";
					ActionAt(0,"Продолжить",Close);
					ActionAt(1,"Новая игра",()=>Show("confirm"));
					ActionAt(2,"Настройки",()=>{settingsBack="menu";Show("settings");});
					ActionAt(3,"Об игре",()=>Show("credits"));
					ActionAt(4,"Выход",()=>{game.Save();Application.Quit();});
					break;
				case "settings":
					panelTitle.text="Настройки";
					if(cards!=null){panelBody.gameObject.SetActive(false);break;}
					panelBody.text="Настройки доступны после обновления Canvas.";
					ActionAt(0,"Назад",()=>Show(settingsBack));
					break;
				case "credits":
					panelTitle.text="Дагестанская долина";
					panelBody.text="Дипломная игра • v2.0\nГорное хозяйство, история и созидание.\nМодели и лицензии — Documentation/AssetLicenses.md";
					ActionAt(0,"В меню",()=>Show("menu"));break;
				case "confirm":
					panelTitle.text="Начать заново?";panelBody.text="Текущее сохранение будет удалено.";
					ActionAt(0,"Отмена",()=>Show("menu"));ActionAt(1,"Начать новую игру",()=>{game.NewGame();Close();});break;
				case "final":
					panelTitle.text="Праздник урожая";panelBody.text="Двор восстановлен. Спасибо за труд! Теперь можно продолжать свободную игру.";
					ActionAt(0,"Свободная игра",Close);ActionAt(1,"В меню",ReturnToMenu);break;
			}
			for(int i=0;i<actions.Length;i++)
				if(!actionUsed[i]){actions[i].gameObject.SetActive(false);handlers[i]=null;}
			LayoutContext();
		}
		private void LayoutContext()
		{
			var window=panel.transform.Find("Context window") as RectTransform;
			if(window==null)return;
			bool detail=screen=="plot"||screen=="animal";
			bool pause=screen=="pause";
			bool compact=pause||screen=="menu"||screen=="confirm"||screen=="credits"||screen=="final"||screen=="workshop";
			window.anchorMin=window.anchorMax=detail?new Vector2(1,.5f):new Vector2(.5f,.5f);
			window.anchoredPosition=detail?new Vector2(-388,0):Vector2.zero;
			float pauseHeight = pause && actionUsed.Length > 3 && actionUsed[3] ? 434 : 365;
			window.sizeDelta=detail?new Vector2(730,540):compact?new Vector2(620,pause?pauseHeight:screen=="menu"?650:490):new Vector2(1080,760);
			var shade=panel.transform.Find("Backdrop");
			if(shade!=null&&shade.TryGetComponent<Image>(out var background))background.color=detail?new Color(.11f,.075f,.04f,.16f):new Color(.11f,.075f,.04f,.48f);
			if(detail)
			{
				panelBody.rectTransform.anchoredPosition=new Vector2(92,-178);
				panelBody.rectTransform.sizeDelta=new Vector2(-220,174);
			}
			if(compact)
			{
				panelBody.gameObject.SetActive(!pause);
				panelBody.rectTransform.anchoredPosition=new Vector2(0,-135);
				panelBody.rectTransform.sizeDelta=new Vector2(-58,105);
			}
			int count=0;for(int i=0;i<actionUsed.Length;i++)if(actionUsed[i])count++;
			int row=0;
			for(int i=0;i<actions.Length;i++)
			{
				if(!actionUsed[i])continue;
				var r=(RectTransform)actions[i].transform;var image=actions[i].image;
				bool secondary=(compact&&i>0||detail&&i==3)&&secondaryActionSprite!=null;
				image.sprite=secondary?secondaryActionSprite:primaryActionSprite;
				image.color=secondary?new Color32(248,239,218,255):Color.white;
				actionLabels[i].color=secondary?new Color32(81,57,38,255):new Color32(255,244,215,255);
				var typography=secondary?cartoonSecondaryAction:cartoonPrimaryAction;
				if(typography!=null&&actionLabels[i].fontSharedMaterial!=typography)
				{
					actionLabels[i].fontSharedMaterial=typography;
					actionLabels[i].UpdateMeshPadding();
				}
				if(detail)
				{
					r.anchoredPosition=new Vector2(i%2==0?-166:166,132-i/2*70);
					r.sizeDelta=new Vector2(308,60);
					if(count==1){r.anchoredPosition=new Vector2(0,80);r.sizeDelta=new Vector2(610,65);}
				}
				else if(compact)
				{
					r.anchoredPosition=new Vector2(0,(pause?52:42)+(count-1-row++)*69);
					r.sizeDelta=new Vector2(pause?425:480,59);
				}
				else
				{
					r.anchoredPosition=new Vector2(i%2==0?-220:220,300-i/2*72);
					r.sizeDelta=new Vector2(420,62);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
					if (screen == "test" && i == 6) r.anchoredPosition = new Vector2(0, 76);
#endif
					if(screen=="map"&&(i==6||i==5))r.anchoredPosition=new Vector2(i==6?-220:220,37);
					if(screen=="contracts"){r.anchoredPosition=new Vector2(0,320-row*65);row++;r.sizeDelta=new Vector2(955,59);}
					if(screen=="tasks"){r.anchoredPosition=new Vector2((row%3-1)*327,160-row/3*70);row++;r.sizeDelta=new Vector2(308,60);}
				}
			}
		}

		private void StartMatch()
		{
			if(game.CurrentZone!=ZoneId.Yard||!game.CanMatch&&!game.IsUnlocked(ZoneId.Grove)){Close();return;}
			practice=!game.CanMatch;miniResult=miniWon=miniBusy=false;if(resultView!=null)resultView.Hide();
			screen="match";panel.SetActive(false);reactionPanel.SetActive(false);matchPanel.SetActive(true);
			if(experience!=null)experience.PanelOpened(matchPanel);
			Time.timeScale=1;board.Reset();chosen=-1;DrawMatch();
		}
		private void SelectTile(int index)
		{
			if(miniBusy||miniResult||board.Won||board.Lost)return;
			if(chosen<0){chosen=index;DrawMatch();soundscape?.Cue("Select");return;}
			if(chosen==index){chosen=-1;DrawMatch();return;}
			if(Mathf.Abs(chosen%5-index%5)+Mathf.Abs(chosen/5-index/5)!=1){chosen=index;DrawMatch();return;}
			StartCoroutine(AnimateSwap(chosen,index));
		}
		private System.Collections.IEnumerator AnimateSwap(int a,int b)
		{
			miniBusy=true;chosen=-1;
			for(int i=0;i<matchCells.Length;i++)matchCells[i].interactable=false;
			var r1=matchIcons[a].rectTransform;var r2=matchIcons[b].rectTransform;
			Vector2 p1=r1.anchoredPosition,p2=r2.anchoredPosition;
			Vector2 delta=((RectTransform)matchCells[b].transform).anchoredPosition-((RectTransform)matchCells[a].transform).anchoredPosition;
			int[] before=new int[25];for(int i=0;i<25;i++)before[i]=board[i];
			int oldMoves=board.Moves,oldCarrots=board.Carrots;soundscape?.Cue("Swap");
			for(float t=0;t<1;t+=Time.unscaledDeltaTime/.17f)
			{
				float u=t*t*(3-2*t);r1.anchoredPosition=p1+delta*u;r2.anchoredPosition=p2-delta*u;yield return null;
			}
			board.Swap(a,b);bool success=board.Moves!=oldMoves||board.Carrots!=oldCarrots;
			r1.anchoredPosition=p1;r2.anchoredPosition=p2;DrawMatch();
			if(success)
			{
				soundscape?.Cue(board.Carrots-oldCarrots>=3?"Combo":"Match");
				for(float t=0;t<1;t+=Time.unscaledDeltaTime/.30f)
				{
					for(int i=0;i<25;i++)if(before[i]!=board[i])
					{
						var rect=matchIcons[i].rectTransform;rect.anchoredPosition=Vector2.up*(1-t)*58;
						rect.localScale=Vector3.one*(.68f+.32f*t+.14f*Mathf.Sin(t*Mathf.PI));matchIcons[i].color=new Color(1,1,1,t);
					}
					yield return null;
				}
			}
			else
			{
				soundscape?.Cue("Miss");miniLabel.text="Соедините три одинаковые фишки";
				yield return new WaitForSecondsRealtime(.32f);
			}
			for(int i=0;i<25;i++){matchIcons[i].rectTransform.anchoredPosition=Vector2.zero;matchIcons[i].rectTransform.localScale=Vector3.one;matchIcons[i].color=Color.white;matchCells[i].interactable=true;}
			miniBusy=false;DrawMatch();
			if(board.Won||board.Lost)ShowMiniResult(true,board.Won);
		}
		private void DrawMatch()
		{
			miniLabel.text="Три в ряд · морковь "+board.Carrots+"/8 · ходы "+board.Moves;
			matchRetry.gameObject.SetActive(board.Lost&&!miniResult);
			for(int i=0;i<matchCells.Length;i++)
			{
				int t=board[i];bool illustrated=matchIcons!=null&&matchIcons.Length==25&&matchSprites!=null&&matchSprites.Length==4&&matchSprites[t]!=null;
				matchLabels[i].text=illustrated?"":TileNames[t];
				if(illustrated){matchIcons[i].sprite=matchSprites[t];matchIcons[i].enabled=true;matchIcons[i].rectTransform.localScale=Vector3.one*(i==chosen?1.12f:1f);}
				matchCells[i].image.color=i==chosen?new Color32(230,198,112,255):illustrated?Color.white:TileColors[t];
			}
		}
		private void StartReaction()
		{
			if(game.CurrentZone!=ZoneId.Grove||!game.CanReaction&&!game.IsUnlocked(ZoneId.Terraces)){Close();return;}
			practice=!game.CanReaction;miniResult=miniWon=miniBusy=false;if(resultView!=null)resultView.Hide();
			screen="reaction";panel.SetActive(false);matchPanel.SetActive(false);reactionPanel.SetActive(true);
			if(experience!=null)experience.PanelOpened(reactionPanel);
			Time.timeScale=1;attempts=hits=0;phase=0;reactionEnded=false;reactionHold=0;reactionRetry.gameObject.SetActive(false);reactionStop.interactable=true;
			reactionTarget.anchorMin=new Vector2(.39f,0);reactionTarget.anchorMax=new Vector2(.61f,1);
			reactionLabel.text="Точный сбор · 0/3 попаданий · 0/5 попыток";
		}
		private void StopReaction()
		{
			if(reactionEnded||miniBusy||Time.unscaledTime<reactionHold)return;
			float x=Mathf.PingPong(phase,1);bool hit=x>=.39f&&x<=.61f;bool perfect=Mathf.Abs(x-.5f)<=.045f;
			if(hit)hits++;attempts++;reactionHold=Time.unscaledTime+.55f;
			reactionLabel.text=(perfect?"Идеально!":hit?"Отлично!":"Промах")+" · "+hits+"/3 · "+attempts+"/5";
			soundscape?.Cue(perfect?"Perfect":hit?"Hit":"Miss");
			StartCoroutine(ReactionFeedback(hit));
		}
		private System.Collections.IEnumerator ReactionFeedback(bool hit)
		{
			miniBusy=true;reactionStop.interactable=false;
			var image=reactionMarker.GetComponent<Image>();Color original=image!=null?image.color:Color.white;
			if(image!=null)image.color=hit?new Color(.97f,.80f,.27f):new Color(.88f,.34f,.23f);
			for(float t=0;t<1;t+=Time.unscaledDeltaTime/.42f){reactionMarker.localScale=Vector3.one*(1+.35f*Mathf.Sin(t*Mathf.PI));yield return null;}
			reactionMarker.localScale=Vector3.one;if(image!=null)image.color=original;
			miniBusy=false;
			if(hits>=3||attempts>=5){reactionEnded=true;ShowMiniResult(false,hits>=3);}
			else{reactionStop.interactable=true;reactionLabel.text="Точный сбор · "+hits+"/3 попаданий · "+attempts+"/5 попыток";}
		}
		private void ShowMiniResult(bool match,bool won)
		{
			miniResult=true;miniWon=won;int reward=0;
			if(won)
			{
				if(practice)reward=game.PracticeReward(match);
				else if(match)game.MatchWon();else game.ReactionWon();
			}
			soundscape?.Cue(won?"Victory":"Defeat");
			string description=won?(practice?(reward>0?"Награда: +"+reward+" монет":"Награда этого уровня уже получена"):(match?"Предгорная роща открыта!":"Садовые террасы открыты!")):"Не получилось — попробуйте ещё раз.";
			if(resultView!=null)resultView.Show(won,description,match?board.Carrots+"/8 моркови":hits+"/3 попаданий",ContinueMini);
			else{if(match)miniLabel.text=description;else reactionLabel.text=description;miniResult=false;}
		}
		private void ContinueMini()
		{
			bool match=screen=="match",won=miniWon,training=practice;miniResult=false;
			if(resultView!=null)resultView.Hide();
			if(!won){if(match)StartMatch();else StartReaction();return;}
			if(!training)game.FocusZone(match?ZoneId.Grove:ZoneId.Terraces);
			Close();
		}
	}
}
