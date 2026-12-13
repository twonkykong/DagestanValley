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
		private CropPlot plot;
		private AnimalPen animal;
		private Action[] handlers;
		private string screen="";
		private float nextRefresh;
		private bool pointerTracking;
		private Vector2 start;
		private MatchBoard board=new MatchBoard();
		private int chosen=-1,attempts,hits;
		private float phase;
		private bool reactionEnded;
		private static readonly string[] TileNames={"Морковь","Ягода","Зерно","Лист"};
		private static readonly Color32[] TileColors={new Color32(220,146,69,255),new Color32(169,86,103,255),new Color32(222,191,106,255),new Color32(112,151,87,255)};

		private void Start()
		{
			handlers=new Action[actions.Length];
			for(int i=0;i<actions.Length;i++) { int k=i;actions[i].onClick.AddListener(()=>handlers[k]?.Invoke()); }
			for(int i=0;i<matchCells.Length;i++) { int k=i;matchCells[i].onClick.AddListener(()=>SelectTile(k)); }
			tasksButton.onClick.AddListener(()=>Show("tasks"));
			shopButton.onClick.AddListener(()=>Show("shop"));
			mapButton.onClick.AddListener(()=>Show("map"));
			ordersButton.onClick.AddListener(()=>Show("orders"));
			stockButton.onClick.AddListener(()=>Show("stock"));
			pauseButton.onClick.AddListener(()=>Show("pause"));
			closeButton.onClick.AddListener(Close);
			matchClose.onClick.AddListener(Close);matchRetry.onClick.AddListener(StartMatch);
			reactionClose.onClick.AddListener(Close);reactionRetry.onClick.AddListener(StartReaction);
			reactionStop.onClick.AddListener(StopReaction);
			game.Completed+=OnCompleted;
			game.ZoneChanged+=ClearSelection;
			Close();
			Refresh();
		}
		private void OnDestroy()
		{
			Time.timeScale=1;
			if(game!=null) { game.Completed-=OnCompleted;game.ZoneChanged-=ClearSelection; }
		}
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
			if(Input.GetKeyDown(KeyCode.Escape)) { if(screen!="") Close();else Show("pause"); }
			if(screen=="")
			{
				if(Input.touchCount==1)
				{
					var t=Input.GetTouch(0);
					if(t.phase==TouchPhase.Began) Begin(t.position,t.fingerId);
					if(t.phase==TouchPhase.Ended) End(t.position);
					if(t.phase==TouchPhase.Canceled) pointerTracking=false;
				}
				else if(Input.touchCount>1) pointerTracking=false;
				else
				{
					if(Input.GetMouseButtonDown(0)) Begin(Input.mousePosition,-1);
					if(Input.GetMouseButtonUp(0)) End(Input.mousePosition);
				}
			}
			if(screen=="reaction"&&!reactionEnded)
			{
				phase+=Time.unscaledDeltaTime*0.8f;
				float x=Mathf.PingPong(phase,1);
				reactionMarker.anchorMin=new Vector2(x,0);reactionMarker.anchorMax=new Vector2(x,1);
			}
			if(Time.unscaledTime>=nextRefresh) { nextRefresh=Time.unscaledTime+0.18f;Refresh(); }
		}
		private void Begin(Vector2 p,int id)
		{
			pointerTracking=EventSystem.current==null||!(id<0?EventSystem.current.IsPointerOverGameObject():EventSystem.current.IsPointerOverGameObject(id));
			start=p;
		}
		private void End(Vector2 p)
		{
			if(!pointerTracking) return;pointerTracking=false;
			if((p-start).sqrMagnitude>400) return;
			if(!Physics.Raycast(worldCamera.ScreenPointToRay(p),out RaycastHit hit,200)) return;
			plot=hit.collider.GetComponentInParent<CropPlot>();animal=hit.collider.GetComponentInParent<AnimalPen>();
			if(plot!=null) Show("plot");else if(animal!=null) Show("animal");
		}
		private void Show(string name)
		{
			screen=name;panel.SetActive(true);matchPanel.SetActive(false);reactionPanel.SetActive(false);
			Time.timeScale=name=="pause"||name=="confirm"||name=="final"?0:1;
			Refresh();
		}
		private void Close()
		{
			screen="";panel.SetActive(false);matchPanel.SetActive(false);reactionPanel.SetActive(false);
			Time.timeScale=1;pointerTracking=false;
		}
		private void ActionAt(int i,string title,Action call,bool enabled=true)
		{
			if(i>=actions.Length) return;
			actions[i].gameObject.SetActive(true);actionLabels[i].text=title;
			handlers[i]=call;actions[i].interactable=enabled;
		}
		private void Refresh()
		{
			if(!game.IsReady) return;
			questLabel.text=game.QuestText();
			coinLabel.text="●  "+game.Economy.Coins;
			zoneLabel.text=GameManager.ZoneNames[(int)game.CurrentZone];
			noticeLabel.text=game.Notice;
			if(!panel.activeSelf||handlers==null) return;
			for(int i=0;i<actions.Length;i++){actions[i].gameObject.SetActive(false);handlers[i]=null;}
			panelBody.text="";
			switch(screen)
			{
				case "plot":
					if(plot==null){Close();return;}
					panelTitle.text="Террасная грядка";
					panelBody.text=plot.State==PlotState.Growing?"До урожая: "+Mathf.CeilToInt(plot.Remaining)+" с":plot.State==PlotState.Ready?"Урожай созрел!":"Выберите культуру. Семена бесплатны.";
					if(plot.State==PlotState.Empty) for(int i=0;i<3;i++){CropId c=(CropId)i;ActionAt(i,GameManager.ResourceNames[i],()=>game.Plant(plot,c),game.CropAvailable(c));}
					else if(plot.State==PlotState.Ready) ActionAt(0,"Собрать урожай",()=>game.ActOnPlot(plot));
					ActionAt(3,"Улучшить · 250",()=>game.Buy(PurchaseId.PlotUpgrade,plot),game.PurchaseAvailable(PurchaseId.PlotUpgrade)&&!plot.IsUpgraded);
					break;
				case "animal":
					if(animal==null){Close();return;}
					panelTitle.text=animal.Definition.displayName;
					panelBody.text=!animal.IsOwned?"Сначала купите животное.":animal.State==ProductionState.Producing?"Продукция через "+Mathf.CeilToInt(animal.Remaining)+" с":animal.State==ProductionState.Ready?"Продукция готова":"Корм: "+GameManager.ResourceNames[(int)animal.Definition.feed.item]+" ×"+animal.Definition.feed.amount;
					ActionAt(0,animal.State==ProductionState.Ready?"Собрать":"Покормить",()=>game.ActOnAnimal(animal),animal.IsOwned&&animal.State!=ProductionState.Producing&&game.Quest>=3);
					break;
				case "tasks":
					panelTitle.text="Журнал заданий";panelBody.text=game.QuestText()+"\n\nЗаказы: "+game.Orders+" · сюжетные "+game.StoryOrders+"/11";
					if(game.CanMatch) ActionAt(0,"Три в ряд",StartMatch);
					if(game.CanReaction) ActionAt(0,"Точный сбор",StartReaction);
					if(game.CurrentZone==ZoneId.Grove) ActionAt(1,"Собрать полено · "+game.WoodAvailable,game.CollectWood,game.WoodAvailable>0);
					if(game.Owned(PurchaseId.Workshop)) ActionAt(2,game.WorkshopState==ProductionState.Ready?"Забрать сыр":game.WorkshopState==ProductionState.Producing?"Сыр: "+Mathf.CeilToInt(game.WorkshopRemaining)+" с":"Приготовить сыр",game.Workshop,game.WorkshopState!=ProductionState.Producing);
					if(game.Quest==16) {panelBody.text+="\n"+GameManager.Describe(BalanceDefaults.FestivalOrder());ActionAt(3,"Отправить на ярмарку",game.Finish);}
					break;
				case "orders":
					panelTitle.text="Доска заказов";panelBody.text=game.OrderText(true)+"\n\n"+game.OrderText(false);
					ActionAt(0,"Сдать сюжетный заказ",()=>game.Deliver(true),game.StoryAvailable);
					ActionAt(1,"Сдать повторяемый заказ",()=>game.Deliver(false),game.Quest>=4);
					break;
				case "stock":
					panelTitle.text="Склад";
					for(int i=0;i<8;i++) panelBody.text+=GameManager.ResourceNames[i]+"  ·  "+game.Economy.Count((ItemId)i)+(i%2==0?"        ":"\n");
					break;
				case "shop":
					panelTitle.text="Лавка аула";panelBody.text="Монеты: "+game.Economy.Coins+"\nУлучшение грядки — через её карточку.";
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
					panelTitle.text="Карта долины";panelBody.text="Три места одного горного хозяйства.";
					for(int i=0;i<3;i++){ZoneId z=(ZoneId)i;ActionAt(i,GameManager.ZoneNames[i]+(game.IsUnlocked(z)?"":" · закрыто"),()=>{game.FocusZone(z);Close();},game.IsUnlocked(z));}
					if(game.CanMatch) ActionAt(3,"Испытание: Три в ряд",StartMatch);
					if(game.CanReaction) ActionAt(3,"Испытание: Точный сбор",StartReaction);
					break;
				case "pause":
					panelTitle.text="Пауза";panelBody.text="Прогресс сохранён.";ActionAt(0,"Продолжить",Close);
					ActionAt(1,"Сохранить",game.Save);ActionAt(2,"Новая игра",()=>Show("confirm"));
					break;
				case "confirm":
					panelTitle.text="Начать заново?";panelBody.text="Текущее сохранение будет удалено.";
					ActionAt(0,"Отмена",()=>Show("pause"));ActionAt(1,"Начать новую игру",()=>{game.NewGame();Close();});break;
				case "final":
					panelTitle.text="Праздник урожая";panelBody.text="Двор восстановлен. Спасибо за труд! Теперь можно продолжать свободную игру.";
					ActionAt(0,"Свободная игра",Close);break;
			}
		}
		private void StartMatch()
		{
			if(!game.CanMatch){Close();return;}
			screen="match";panel.SetActive(false);reactionPanel.SetActive(false);matchPanel.SetActive(true);
			Time.timeScale=0;board.Reset();chosen=-1;DrawMatch();
		}
		private void SelectTile(int index)
		{
			if(board.Won||board.Lost)return;
			if(chosen<0){chosen=index;DrawMatch();return;}
			if(chosen==index){chosen=-1;DrawMatch();return;}
			board.Swap(chosen,index);chosen=-1;DrawMatch();
			if(board.Won){game.MatchWon();Close();}
		}
		private void DrawMatch()
		{
			miniLabel.text="Три в ряд · морковь "+board.Carrots+"/8 · ходы "+board.Moves+(board.Lost?" · попробуйте снова":"");
			matchRetry.gameObject.SetActive(board.Lost);
			for(int i=0;i<matchCells.Length;i++)
			{
				int t=board[i];matchLabels[i].text=TileNames[t];
				matchCells[i].image.color=i==chosen?new Color32(255,235,174,255):TileColors[t];
			}
		}
		private void StartReaction()
		{
			if(!game.CanReaction){Close();return;}
			screen="reaction";panel.SetActive(false);matchPanel.SetActive(false);reactionPanel.SetActive(true);
			Time.timeScale=0;attempts=hits=0;phase=0;reactionEnded=false;reactionRetry.gameObject.SetActive(false);reactionStop.interactable=true;
			reactionTarget.anchorMin=new Vector2(0.39f,0);reactionTarget.anchorMax=new Vector2(0.61f,1);
			reactionLabel.text="Точный сбор · 0/3 попаданий · 0/5 попыток";
		}
		private void StopReaction()
		{
			if(reactionEnded)return;
			float x=Mathf.PingPong(phase,1);if(x>=0.39f&&x<=0.61f)hits++;attempts++;
			reactionLabel.text="Точный сбор · "+hits+"/3 попаданий · "+attempts+"/5 попыток";
			if(hits>=3){reactionEnded=true;game.ReactionWon();Close();return;}
			if(attempts>=5){reactionEnded=true;reactionStop.interactable=false;reactionRetry.gameObject.SetActive(true);}
		}
	}
}
