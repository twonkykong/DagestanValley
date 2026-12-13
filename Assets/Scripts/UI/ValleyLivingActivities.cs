using System;
using System.Collections.Generic;
using System.Linq;
using DagestanValley.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace DagestanValley.UI
{
	[Serializable]
	public sealed class DecorSpot
	{
		public int zone,slot;
		public Transform anchor;
		public GameObject guide;
	}

	/// <summary>Scene-authored panels and placement anchors. Runtime creates only bought decor prefabs.</summary>
	public sealed class ValleyLivingActivities:MonoBehaviour
	{
		public GameManager game;
		public ValleyHUD hud;
		public ValleyCamera cameraController;
		public ValleySoundscape audio;
		public GameObject decorPanel,mergePanel,fishPanel;
		public GameObject[] decorations;
		public DecorSpot[] spots;
		public Material ghostMaterial;
		public Button[] slotButtons;
		public TMP_Text[] slotLabels;
		public TMP_Text decorName,decorInfo,decorRecord,buyText,moveText;
		public Button previous,next,buy,rotate,move,sell,decorClose;
		public Image decorIcon;
		public Sprite[] decorIcons;
		public Button[] mergeColumns;
		public Image[] mergeTiles;
		public TMP_Text[] mergeTileLabels;
		public TMP_Text mergeStatus,mergeNext,mergeResult;
		public Button mergeRetry,mergeClose,mergeBank;
		public RectTransform noticeLayer;
		private readonly float[] tilePulse=new float[36];
		private readonly int[] previousBoard=new int[36];
		private bool padPointer;
		private Vector2 padStart;
		private int padFinger=-2;
		public Sprite[] mergeSprites;
		public Image fishTension,fishProgress;
		public TMP_Text fishStatus,fishDetails,fishActionLabel;
		public Button fishAction,fishRetry,fishClose;
		public static readonly string[] Names={"Клумба с маками","Жёлтые цветы","Лавандовая клумба","Белые ромашки","Глиняный горшок","Цветочный вазон","Деревянная скамья","Каменная скамья","Садовый фонарь","Высокий фонарь","Бочка","Корзина","Каменный вазон","Ковёр","Низкий плетень","Куст ягод","Маленькая яблоня","Цветущее дерево","Кормушка для птиц","Декоративная арка"};
		public static readonly int[] Prices={35,35,45,40,25,55,60,75,65,90,35,30,70,95,50,80,110,125,85,145};
		private static readonly string[] TierNames={"Семя","Росток","Пшеница","Морковь","Ягоды","Корзина","Большой урожай"};
		private static readonly Color32[] TierColors={new Color32(210,205,158,255),new Color32(154,194,111,255),new Color32(232,198,103,255),new Color32(239,158,83,255),new Color32(211,120,143,255),new Color32(185,147,98,255),new Color32(246,219,137,255)};
		private static readonly string[] FishNames={"Пескарь","Окунь","Форель","Горный усач","Золотая форель"};
		private readonly Dictionary<int,GameObject> placed=new Dictionary<int,GameObject>();
		private readonly int[] board=new int[36];
		private int slot,kind,rotation,moveFrom=-1,mergeScore,nextTier;
		private bool mergeFinished;
		private GameObject ghost;
		private int fishPhase,caught;
		private float fishClock,biteAt,biteEnd,tension,progress,fightClock,fishRoundTime;
		private string fishMessage="";
		private int Zone=>(int)game.CurrentZone;
		private bool InDecor=>hud.CurrentScreen=="decorate";
		private bool InMerge=>hud.CurrentScreen=="merge";
		private bool InFish=>hud.CurrentScreen=="fishing";
		private void Start()
		{
			for(int i=0;i<slotButtons.Length;i++){int index=i;slotButtons[i].onClick.AddListener(()=>SelectSlot(index));}
			previous.onClick.AddListener(()=>Choose(-1));next.onClick.AddListener(()=>Choose(1));
			buy.onClick.AddListener(Buy);rotate.onClick.AddListener(Rotate);move.onClick.AddListener(Move);sell.onClick.AddListener(Sell);
			decorClose.onClick.AddListener(hud.ExitLiving);mergeClose.onClick.AddListener(hud.ExitLiving);fishClose.onClick.AddListener(hud.ExitLiving);
			for(int i=0;i<mergeColumns.Length;i++){int col=i;mergeColumns[i].onClick.AddListener(()=>Drop(col));}
			mergeRetry.onClick.AddListener(ResetMerge);mergeBank.onClick.AddListener(()=>{if(!mergeFinished&&mergeScore>0){FinishMerge();RefreshMerge();}});fishAction.onClick.AddListener(FishClick);fishRetry.onClick.AddListener(ResetFish);
			game.ZoneChanged+=OnZoneChanged;
			RebuildDecor();Hide();
		}
		private void OnDestroy(){if(game!=null)game.ZoneChanged-=OnZoneChanged;}
		private void OnZoneChanged(){Hide();RebuildDecor();}
		public void Open(WorldAction action)
		{
			if(!game.IsReady||game.Quest<2)return;
			if(action==WorldAction.Forage){Forage();return;}
			if(action==WorldAction.DecorStation&&hud.EnterLiving("decorate"))
			{
				decorPanel.SetActive(true);decorPanel.transform.SetAsLastSibling();RaiseNotice();
				moveFrom=-1;SelectSlot(0);ShowGuides(true);return;
			}
			if(action==WorldAction.MergeStation&&game.CurrentZone==ZoneId.Yard&&hud.EnterLiving("merge"))
			{
				mergePanel.SetActive(true);mergePanel.transform.SetAsLastSibling();RaiseNotice();ResetMerge();return;
			}
			if(action==WorldAction.FishingStation&&game.CurrentZone==ZoneId.Grove&&hud.EnterLiving("fishing"))
			{
				fishPanel.SetActive(true);fishPanel.transform.SetAsLastSibling();RaiseNotice();ResetFish();
			}
		}
		private void RaiseNotice(){if(noticeLayer!=null)noticeLayer.SetAsLastSibling();}
		public void Hide()
		{
			if(decorPanel!=null)decorPanel.SetActive(false);
			if(mergePanel!=null)mergePanel.SetActive(false);
			if(fishPanel!=null)fishPanel.SetActive(false);
			ShowGuides(false);ClearGhost();moveFrom=-1;padPointer=false;
		}
		private void ShowGuides(bool show)
		{
			if(spots==null||game==null)return;
			foreach(var spot in spots)if(spot.guide!=null)spot.guide.SetActive(show&&spot.zone==Zone);
		}
		private void Forage()
		{
			if(!game.Living.ForageReady(game.CurrentZone,game.FarmSeconds))return;
			int bit=1<<Zone;bool first=(game.Living.plantMask&bit)==0;
			game.Living.plantMask|=bit;game.Living.forageAt[Zone]=game.FarmSeconds+100;
			int reward=first?15:6;game.Economy.AddCoins(reward);
			game.CommitLiving((Zone==0?"Цветы":Zone==1?"Грибы":"Дикие ягоды")+" найдены! +"+reward+" монет"+(first?" · новая запись в коллекции":""));
			audio?.Cue("Harvest");
		}
		private DecorSpot Spot(int zone,int index)=>spots.FirstOrDefault(x=>x.zone==zone&&x.slot==index);
		private DecorPlacement At(int index)=>game.Living.decorations.FirstOrDefault(x=>x.zone==Zone&&x.slot==index);
		private int Key(int zone,int index)=>zone*6+index;
		private void ClearGhost()
		{
			if(ghost!=null){ghost.SetActive(false);Destroy(ghost);ghost=null;}
		}
		private void RebuildDecor()
		{
			foreach(var obj in placed.Values)if(obj!=null){obj.SetActive(false);Destroy(obj);}
			placed.Clear();
			if(!game.IsReady)return;
			foreach(var entry in game.Living.decorations)
			{
				var spot=Spot(entry.zone,entry.slot);
				if(spot==null||entry.kind<0||entry.kind>=decorations.Length||decorations[entry.kind]==null)continue;
				var obj=Instantiate(decorations[entry.kind],spot.anchor);
				obj.transform.localPosition=Vector3.zero;obj.transform.localRotation=Quaternion.Euler(0,entry.rotation*90,0);
				obj.name=Names[entry.kind];placed[Key(entry.zone,entry.slot)]=obj;
			}
		}
		private void SelectSlot(int index)
		{
			slot=Mathf.Clamp(index,0,5);
			var spot=Spot(Zone,slot);if(spot==null)return;
			var item=At(slot);if(item!=null&&moveFrom<0){kind=item.kind;rotation=item.rotation;}
			var right=Camera.main!=null?Camera.main.transform.right:Vector3.right;right.y=0;right.Normalize();
			cameraController.Focus(spot.anchor.position-right*3.1f);
			RefreshDecor();
		}
		private void Choose(int direction)
		{
			if(At(slot)!=null||moveFrom>=0)return;
			kind=(kind+direction+Names.Length)%Names.Length;rotation=0;RefreshDecor();
		}
		private void RefreshDecor()
		{
			ClearGhost();
			var current=At(slot);var source=moveFrom>=0?At(moveFrom):null;
			bool occupied=current!=null;
			int display=source!=null?source.kind:occupied?current.kind:kind;
			decorName.text=Names[display];
			decorIcon.sprite=decorIcons[display];
			decorInfo.text=source!=null?(occupied?"Выберите свободную площадку.":"Перемещение бесплатно."):occupied?"Декорация установлена. Поворот и перенос бесплатны.":"Стоимость: "+Prices[display]+" монет. Выберите площадку и подтвердите.";
			decorRecord.text="Монеты: "+game.Economy.Coins+" · декор "+game.Living.decorations.Count+"/18\nКоллекция природы "+Bits(game.Living.plantMask)+"/3 · рыбы "+Bits(game.Living.fishMask)+"/5";
			buy.interactable=!occupied&&source==null&&game.Economy.CanAfford(Prices[kind]);
			buyText.text=occupied?"Установлено":"Купить · "+Prices[kind];
			rotate.interactable=source==null;
			previous.interactable=next.interactable=!occupied&&source==null;
			move.interactable=source!=null||occupied;
			moveText.text=source!=null?(occupied?"Отменить перенос":"Поставить здесь"):"Перенести";
			sell.interactable=occupied&&source==null;
			for(int i=0;i<slotButtons.Length;i++)
			{
				slotLabels[i].text=(i+1)+(At(i)!=null?" ●":" ○");
				slotButtons[i].image.color=i==slot?new Color(.75f,.91f,.65f):Color.white;
				var pad=Spot(Zone,i);if(pad!=null&&pad.guide!=null){var line=pad.guide.GetComponent<LineRenderer>();if(line!=null)line.startColor=line.endColor=i==slot?new Color(.43f,.93f,.34f,1):At(i)!=null?new Color(.92f,.64f,.27f,.9f):new Color(.96f,.86f,.45f,.85f);}
			}
			var spot=Spot(Zone,slot);
			if(!occupied&&spot!=null&&decorations[display]!=null)
			{
				ghost=Instantiate(decorations[display],spot.anchor);
				ghost.name="Placement preview";ghost.transform.localPosition=Vector3.zero;
				ghost.transform.localRotation=Quaternion.Euler(0,(source!=null?source.rotation:rotation)*90,0);
				if(ghostMaterial!=null)foreach(var renderer in ghost.GetComponentsInChildren<Renderer>(true))
					renderer.sharedMaterials=Enumerable.Repeat(ghostMaterial,renderer.sharedMaterials.Length).ToArray();
			}
		}
		private void Buy()
		{
			if(!InDecor||At(slot)!=null||moveFrom>=0||!game.Economy.TrySpend(Prices[kind]))return;
			game.Living.decorations.Add(new DecorPlacement{zone=Zone,slot=slot,kind=kind,rotation=rotation});
			game.CommitLiving("Декорация установлена.");audio?.Cue("Build");RebuildDecor();RefreshDecor();
		}
		private void Rotate()
		{
			if(!InDecor||moveFrom>=0)return;
			var item=At(slot);
			if(item==null)rotation=(rotation+1)%4;
			else{item.rotation=(item.rotation+1)%4;game.CommitLiving("Декорация повёрнута.");RebuildDecor();}
			RefreshDecor();audio?.Cue("Tap");
		}
		private void Move()
		{
			if(!InDecor)return;
			if(moveFrom<0){if(At(slot)==null)return;moveFrom=slot;RefreshDecor();return;}
			var entry=At(moveFrom);
			if(entry==null||At(slot)!=null){moveFrom=-1;RefreshDecor();return;}
			entry.slot=slot;moveFrom=-1;game.CommitLiving("Декорация перемещена.");RebuildDecor();RefreshDecor();
		}
		private void Sell()
		{
			var item=At(slot);if(!InDecor||item==null||moveFrom>=0)return;
			game.Living.decorations.Remove(item);int refund=Prices[item.kind]/2;game.Economy.AddCoins(refund);
			game.CommitLiving("Декорация продана. +"+refund+" монет");RebuildDecor();RefreshDecor();
		}
		private static int Bits(int value){int count=0;while(value>0){count+=value&1;value>>=1;}return count;}
		private void ResetMerge()
		{
			for(int i=0;i<board.Length;i++){board[i]=-1;previousBoard[i]=-1;tilePulse[i]=0;}
			mergeScore=0;mergeFinished=false;nextTier=UnityEngine.Random.Range(0,3);mergeResult.text="";
			RefreshMerge();
		}
		private void Drop(int col)
		{
			if(!InMerge||mergeFinished||col<0||col>=6)return;
			int row=5;while(row>=0&&board[row*6+col]>=0)row--;
			if(row<0)return;
			int index=row*6+col;board[index]=nextTier;nextTier=UnityEngine.Random.Range(0,3);
			audio?.Cue("Swap");
			int chains=0;
			// A deterministic falling-column merge puzzle. Collapse only after
			// resolving each merge, then scan for newly adjacent equal crops.
			while(chains<36)
			{
				int a=-1,b=-1;
				for(int j=35;j>=0&&a<0;j--)
				{
					if(board[j]<0)continue;
					int right=j%6<5?j+1:-1,down=j/6<5?j+6:-1;
					if(right>=0&&board[right]==board[j]){a=j;b=right;}
					else if(down>=0&&board[down]==board[j]){a=j;b=down;}
				}
				if(a<0)break;
				int tier=board[a];board[a]=-1;board[b]=tier>=6?-1:tier+1;
				mergeScore+=(tier+1)*10*(chains+1);chains++;
				Collapse();
			}
			if(chains>0)audio?.Cue(chains>1?"Combo":"Match");
			if(board.All(x=>x>=0))FinishMerge();
			RefreshMerge();
		}
		private void Collapse()
		{
			for(int col=0;col<6;col++)
			{
				int to=5;
				for(int row=5;row>=0;row--)if(board[row*6+col]>=0){int tier=board[row*6+col];board[row*6+col]=-1;board[to*6+col]=tier;to--;}
				for(int row=to;row>=0;row--)board[row*6+col]=-1;
			}
		}
		private void FinishMerge()
		{
			if(mergeFinished)return;
			mergeFinished=true;game.Living.mergeRuns++;
			bool best=mergeScore>game.Living.mergeBest;game.Living.mergeBest=Mathf.Max(game.Living.mergeBest,mergeScore);
			int reward=0;
			if(game.Quest>=4&&mergeScore>=40&&game.FarmSeconds>=game.Living.mergeRewardAt)
			{
				reward=Mathf.Clamp(mergeScore/20,4,25);game.Economy.AddCoins(reward);game.Living.mergeRewardAt=game.FarmSeconds+90;
			}
			mergeResult.text=(best?"Новый рекорд! ":"Корзина заполнена. ")+(reward>0?"+"+reward+" монет":"Результат сохранён.");
			game.CommitLiving("Слияние: "+mergeScore+" очков.");audio?.Cue("Victory");
		}
		private void RefreshMerge()
		{
			mergeStatus.text="Очки "+mergeScore+" · рекорд "+game.Living.mergeBest;
			mergeNext.text="Следующая фишка: "+TierNames[nextTier];
			for(int i=0;i<36;i++)
			{
				int tier=board[i];
				mergeTiles[i].enabled=tier>=0;mergeTiles[i].color=Color.white;
				mergeTiles[i].sprite=tier<0?null:mergeSprites[tier];mergeTiles[i].preserveAspect=true;
				if(tier!=previousBoard[i]&&tier>=0)tilePulse[i]=.28f;
				previousBoard[i]=tier;
				var background=mergeTiles[i].transform.parent.GetComponent<Image>();if(background!=null)background.color=tier<0?new Color32(231,214,177,255):TierColors[tier];
				mergeTileLabels[i].text=tier<0?"":(tier+1).ToString();
			}
			for(int col=0;col<6;col++)mergeColumns[col].interactable=!mergeFinished&&board[col]<0;
			mergeRetry.interactable=true;mergeBank.interactable=!mergeFinished&&mergeScore>0;
		}
		private void ResetFish()
		{
			fishPhase=0;caught=0;fishClock=0;fishRoundTime=45;progress=tension=0;fishMessage="Забросьте удочку. Дождитесь поклёвки.";
			RefreshFish();
		}
		private void FishClick()
		{
			if(!InFish)return;
			switch(fishPhase)
			{
				case 0:fishPhase=1;biteAt=fishClock+UnityEngine.Random.Range(1.6f,3.8f);fishMessage="Тихо… ждём поклёвку.";audio?.Cue("Water");break;
				case 1:fishMessage="Рано! Забросьте снова.";fishPhase=0;audio?.Cue("Miss");break;
				case 2:fishPhase=3;progress=0;tension=.25f;fightClock=0;fishMessage="Подтягивайте леску, не перегружая её.";audio?.Cue("Hit");break;
				case 3:
					tension+=.21f;progress+=.16f;
					if(tension>=1){fishPhase=0;fishMessage="Леска сорвалась. Попробуйте ещё.";audio?.Cue("Miss");}
					else if(progress>=1)CatchFish();
					else audio?.Cue("Tap");
					break;
			}
			RefreshFish();
		}
		private void CatchFish()
		{
			int roll=UnityEngine.Random.Range(0,100);
			int species=roll<40?0:roll<70?1:roll<90?2:roll<98?3:4;
			bool first=(game.Living.fishMask&(1<<species))==0;
			game.Living.fishMask|=1<<species;caught++;fishPhase=0;
			fishMessage=FishNames[species]+" пойман!"+(first?" Новая рыба в коллекции.":"");
			game.CommitLiving("Рыбалка: "+FishNames[species]);audio?.Cue(first?"Level":"Collect");
		}
		private void FinishFish()
		{
			fishPhase=4;game.Living.fishRuns++;game.Living.fishingBest=Mathf.Max(game.Living.fishingBest,caught);
			int reward=0;
			if(game.Quest>=4&&caught>0&&game.FarmSeconds>=game.Living.fishRewardAt)
			{
				reward=Mathf.Min(25,caught*7);game.Economy.AddCoins(reward);game.Living.fishRewardAt=game.FarmSeconds+90;
			}
			fishMessage="Улов: "+caught+(reward>0?" · +"+reward+" монет":" · результат сохранён.");
			game.CommitLiving("Рыбалка завершена. "+fishMessage);audio?.Cue(caught>0?"Victory":"Defeat");
		}
		private void Update()
		{
			if(InDecor){UpdatePadInput();return;}
			if(InMerge)
			{
				for(int i=0;i<tilePulse.Length;i++)if(tilePulse[i]>0)
				{
					tilePulse[i]=Mathf.Max(0,tilePulse[i]-Time.unscaledDeltaTime);
					float t=1-tilePulse[i]/.28f;
					mergeTiles[i].rectTransform.localScale=Vector3.one*(.84f+.16f*t+.20f*Mathf.Sin(t*Mathf.PI));
				}
				return;
			}
			if(!InFish||fishPhase==4)return;
			float dt=Time.unscaledDeltaTime;fishClock+=dt;fishRoundTime-=dt;
			if(fishRoundTime<=0){FinishFish();RefreshFish();return;}
			if(fishPhase==1&&fishClock>=biteAt){fishPhase=2;biteEnd=fishClock+.85f;fishMessage="Клюёт! Нажмите!";audio?.Cue("Ready");}
			else if(fishPhase==2&&fishClock>=biteEnd){fishPhase=0;fishMessage="Рыба уплыла. Забросьте снова.";}
			else if(fishPhase==3)
			{
				fightClock+=dt;tension=Mathf.Max(0,tension-dt*.24f);
				if(fightClock>9){fishPhase=0;fishMessage="Рыба сорвалась.";audio?.Cue("Miss");}
			}
			RefreshFish();
		}
		private bool OverUi(int id)
		{
			return EventSystem.current!=null&&(id<0?EventSystem.current.IsPointerOverGameObject():EventSystem.current.IsPointerOverGameObject(id));
		}
		private void BeginPad(Vector2 p,int id){padPointer=!OverUi(id);padStart=p;padFinger=id;}
		private void EndPad(Vector2 p,int id)
		{
			if(!padPointer||id!=padFinger)return;padPointer=false;
			if(OverUi(id)||(p-padStart).sqrMagnitude>Mathf.Pow(Mathf.Max(9,Screen.height*.012f),2))return;
			var cam=Camera.main;if(cam==null)return;
			var plane=new Plane(Vector3.up,game.ZoneOrigin());
			var ray=cam.ScreenPointToRay(p);
			if(!plane.Raycast(ray,out float distance))return;
			Vector3 point=ray.GetPoint(distance);
			var target=spots.Where(x=>x.zone==Zone).OrderBy(x=>(x.anchor.position-point).sqrMagnitude).FirstOrDefault();
			if(target!=null&&(target.anchor.position-point).sqrMagnitude<2.1f*2.1f)SelectSlot(target.slot);
		}
		private void UpdatePadInput()
		{
			if(Input.touchCount>1){padPointer=false;return;}
			if(Input.touchCount==1)
			{
				var t=Input.GetTouch(0);
				if(t.phase==TouchPhase.Began)BeginPad(t.position,t.fingerId);
				if(t.phase==TouchPhase.Moved&&(t.position-padStart).sqrMagnitude>144)padPointer=false;
				if(t.phase==TouchPhase.Ended)EndPad(t.position,t.fingerId);
				if(t.phase==TouchPhase.Canceled)padPointer=false;
			}
			else
			{
				if(Input.GetMouseButtonDown(0))BeginPad(Input.mousePosition,-1);
				if(Input.GetMouseButton(0)&&((Vector2)Input.mousePosition-padStart).sqrMagnitude>144)padPointer=false;
				if(Input.GetMouseButtonUp(0))EndPad(Input.mousePosition,-1);
			}
		}
		private void RefreshFish()
		{
			fishStatus.text=fishMessage;
			fishDetails.text="Время "+Mathf.Max(0,Mathf.CeilToInt(fishRoundTime))+" с · улов "+caught+" · рекорд "+game.Living.fishingBest+"\nКоллекция "+Bits(game.Living.fishMask)+"/5: "+string.Join(", ",FishNames.Where((name,index)=>(game.Living.fishMask&(1<<index))!=0));
			fishActionLabel.text=fishPhase==0?"Забросить":fishPhase==1?"Подсечь":fishPhase==2?"Клюёт!":fishPhase==3?"Подтянуть":"Раунд завершён";
			fishAction.interactable=fishPhase!=4;fishRetry.interactable=fishPhase==4;
			fishTension.fillAmount=fishPhase==3?tension:0;
			fishTension.color=tension>.78f?new Color(.87f,.30f,.20f):new Color(.42f,.66f,.22f);
			fishProgress.fillAmount=fishPhase==3?progress:0;
		}
	}
}
