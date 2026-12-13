using System;
using DagestanValley.Animals;
using DagestanValley.Core;
using DagestanValley.Economy;
using DagestanValley.Farming;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DagestanValley.UI
{
	/// <summary>Scene-authored card layouts. Runtime only updates bindings.</summary>
	public sealed class ValleyCardViews:MonoBehaviour
	{
		[SerializeField] private GameObject stock,shop,map,orders,settings,detail,journal,shopUpgrade;
		[SerializeField] private GameObject[] shopCards;
		[SerializeField] private Button[] shopTabs;
		[SerializeField] private TMP_Text journalCurrent,journalProgress,journalOrders;
		private int category;
		[SerializeField] private TMP_Text[] journalRows;
		[SerializeField] private Image[] journalChecks;
		[SerializeField] private Image journalFill;
		private static readonly string[] QuestTitles={"Посадить пшеницу","Собрать пшеницу","Собрать яйца","Первый сюжетный заказ","Колодец и три в ряд","Морковь в роще","Сбор дерева","Овца и шерсть","Восемь заказов","Мост и точный сбор","Ягоды и коровник","Молоко и мастерская","Сыр и двенадцать заказов","Улучшение и заказы","Праздничное оформление","Финальная поставка"};
		[SerializeField] private TMP_Text[] stockCounts,shopTitles,shopPrices,shopStatus,mapStatus,orderTitles,orderRewards,orderStatus,orderCounts;
		[SerializeField] private Button[] shopBuy,mapGo,orderDeliver;
		[SerializeField] private Image[] orderIcons;
		[SerializeField] private Sprite[] resources,animals;
		[SerializeField] private Image detailIcon,detailProgress;
		[SerializeField] private TMP_Text detailStatus;
		[SerializeField] private Slider music,sound,ambience;
		[SerializeField] private TMP_Text musicValue,soundValue,ambienceValue,qualityValue,resolutionValue,windowValue;
		private bool settingsOpen;
		[SerializeField] private Button qualityNext,resolutionNext,windowToggle,apply,back;
		private static readonly PurchaseId[] ShopIds={PurchaseId.Well,PurchaseId.Sheep,PurchaseId.Bridge,PurchaseId.Cow,PurchaseId.Workshop,PurchaseId.Festival};
		private GameManager game;
		private Action close,goBack;
		private int quality,resolution;
		private bool fullscreen;

		public void Bind(GameManager manager,Action closePanel,Action backPanel)
		{
			game=manager;close=closePanel;goBack=backPanel;
			if(shopTabs!=null)for(int i=0;i<shopTabs.Length;i++){int tab=i;shopTabs[i].onClick.AddListener(()=>{category=tab;RefreshShop();});}
			for(int i=0;i<shopBuy.Length;i++){int index=i;shopBuy[i].onClick.AddListener(()=>game.Buy(ShopIds[index],null));}
			for(int i=0;i<mapGo.Length;i++){ZoneId zone=(ZoneId)i;mapGo[i].onClick.AddListener(()=>{game.FocusZone(zone);close();});}
			for(int i=0;i<orderDeliver.Length;i++){bool story=i==0;orderDeliver[i].onClick.AddListener(()=>game.Deliver(story));}
			music.onValueChanged.AddListener(_=>PreviewSound());sound.onValueChanged.AddListener(_=>PreviewSound());
			if(ambience!=null)ambience.onValueChanged.AddListener(_=>PreviewSound());
			qualityNext.onClick.AddListener(()=>{quality=(quality+1)%Mathf.Max(1,QualitySettings.names.Length);SettingsLabels();});
			resolutionNext.onClick.AddListener(()=>{resolution=(resolution+1)%Mathf.Max(1,Screen.resolutions.Length);SettingsLabels();});
			windowToggle.onClick.AddListener(()=>{fullscreen=!fullscreen;SettingsLabels();});
			apply.onClick.AddListener(()=>{if(ambience!=null)PlayerPrefs.SetFloat("Valley.Ambience",ambience.value);game.ApplyPresentationSettings(music.value,sound.value,quality,fullscreen,resolution);ValleySoundscape.ClearPreview();goBack();});
			back.onClick.AddListener(()=>goBack());
			#if !UNITY_STANDALONE && !UNITY_EDITOR
			resolutionNext.interactable=false;windowToggle.interactable=false;
			#endif
			HideAll();
		}
		public void Show(string name)
		{
			if(settingsOpen&&name!="settings")ValleySoundscape.ClearPreview();settingsOpen=name=="settings";
			stock.SetActive(name=="stock");shop.SetActive(name=="shop");map.SetActive(name=="map");
			orders.SetActive(name=="orders");settings.SetActive(name=="settings");detail.SetActive(name=="animal"||name=="plot");
			if(journal!=null)journal.SetActive(name=="tasks");
		}
		public void HideAll()=>Show("");
		public void RefreshStock()
		{
			for(int i=0;i<stockCounts.Length;i++){int amount=game.Economy.Count((ItemId)i);stockCounts[i].text=amount.ToString();stockCounts[i].color=amount==0?new Color32(143,123,97,255):new Color32(72,103,42,255);}
		}
		public void SelectShopCategory(int tab){category=Mathf.Clamp(tab,0,2);}
		public void RefreshShop()
		{
			LayoutShopCategory();
			for(int i=0;i<ShopIds.Length;i++)
			{
				var id=ShopIds[i];var def=game.ShopItem(id);
				if(def==null){shopBuy[i].interactable=false;shopStatus[i].text="Недоступно";continue;}
				shopTitles[i].text=def.displayName;shopPrices[i].text=def.coinPrice.ToString();
				bool owned=game.Owned(id),unlocked=game.PurchaseAvailable(id);
				bool affordable=game.Economy.Coins>=def.coinPrice;
				if(def.materialCost!=null)foreach(var cost in def.materialCost)affordable&=game.Economy.Count(cost.item)>=cost.amount;
				shopStatus[i].text=owned?"Построено":game.PurchaseHint(id);
				shopStatus[i].color=owned||unlocked&&affordable?new Color32(59,101,42,255):new Color32(145,85,54,255);
				var label=shopBuy[i].GetComponentInChildren<TMP_Text>(true);if(label!=null)label.text=owned?"Куплено":!unlocked?"Закрыто":!affordable?"Не хватает":"Купить";
				shopBuy[i].interactable=unlocked&&affordable&&!owned;
			}
		}
		private void LayoutShopCategory()
		{
			if(shopCards==null||shopCards.Length!=ShopIds.Length)return;
			int visible=0;int count=category==0?4:category==1?2:0;
			for(int i=0;i<shopCards.Length;i++)
			{
				bool animal=ShopIds[i]==PurchaseId.Sheep||ShopIds[i]==PurchaseId.Cow;
				bool show=category==0&&!animal||category==1&&animal;
				shopCards[i].SetActive(show);
				if(!show)continue;
				var r=(RectTransform)shopCards[i].transform;
				r.anchoredPosition=new Vector2((visible%2-.5f)*345,count==4?115-visible/2*248:-8);
				r.sizeDelta=new Vector2(322,238);visible++;
			}
			if(shopUpgrade!=null)shopUpgrade.SetActive(category==2);
			if(shopTabs!=null)for(int i=0;i<shopTabs.Length;i++)
			{
				var tab=shopTabs[i];tab.interactable=i!=category;
				if(tab.image!=null)tab.image.color=i==category?new Color32(187,218,156,255):Color.white;
			}
		}
		public bool HasJournal=>journal!=null;
		public void RefreshJournal()
		{
			if(journal==null)return;
			journalCurrent.text=game.QuestText();
			journalProgress.text="Уровень "+game.FarmLevel+" · опыт "+game.FarmExperience+"\nИстория "+Mathf.Clamp(game.Quest-1,0,16)+"/16 · поручения "+game.ContractCount+"/16";
			journalOrders.text=game.Quest==16?GameManager.Describe(BalanceDefaults.FestivalOrder()):
				"Заказы: "+game.Orders+" · сюжетные "+game.StoryOrders+"/11";
			if(journalFill!=null)journalFill.fillAmount=Mathf.Clamp01((game.Quest-1)/16f);
			if(journalRows!=null)for(int i=0;i<journalRows.Length;i++)
			{
				int id=i+1;bool done=id<game.Quest,current=id==game.Quest;
				journalRows[i].text="Q"+id.ToString("00")+"  "+QuestTitles[i]+(done?"  • готово":current?"  • сейчас":"");
				journalRows[i].color=done?new Color32(64,112,46,255):current?new Color32(140,90,35,255):new Color32(130,113,91,255);
				if(journalChecks!=null&&i<journalChecks.Length)journalChecks[i].enabled=done;
			}
		}
		public void RefreshMap()
		{
			for(int i=0;i<mapGo.Length;i++)
			{
				var z=(ZoneId)i;bool unlocked=game.IsUnlocked(z);
				mapStatus[i].text=game.CurrentZone==z?"Вы здесь":unlocked?"Открыто":i==1?"Испытание во дворе":"Испытание у переправы";
				mapGo[i].interactable=unlocked&&game.CurrentZone!=z;
				var label=mapGo[i].GetComponentInChildren<TMP_Text>(true);if(label!=null)label.text=game.CurrentZone==z?"Вы здесь":unlocked?"Перейти":"Закрыто";
			}
		}
		public void RefreshOrders()
		{
			for(int i=0;i<2;i++)
			{
				bool story=i==0;var required=game.OrderRequirements(story);
				orderTitles[i].text=story?"Сюжетный заказ "+Mathf.Min(game.StoryOrders+1,11)+"/11":"Повторяемый заказ";
				orderRewards[i].text=game.OrderReward(story).ToString();
				orderStatus[i].text=story&&required.Length==0?"Все заказы выполнены":game.CanDeliver(story)?"Готов к сдаче":story&&!game.StoryAvailable||game.Quest<4?"Пока закрыт":"Соберите продукты";
				orderDeliver[i].interactable=game.CanDeliver(story);
				for(int j=0;j<3;j++)
				{
					int index=i*3+j;var slot=orderIcons[index].transform.parent.gameObject;
					slot.SetActive(j<required.Length);
					if(j>=required.Length)continue;
					var item=required[j];int have=game.Economy.Count(item.item);
					orderIcons[index].sprite=resources[(int)item.item];orderCounts[index].text=have+" / "+item.amount;
					orderCounts[index].color=have>=item.amount?new Color32(58,103,43,255):new Color32(141,75,47,255);
				}
			}
		}
		public void RefreshAnimal(AnimalPen pen)
		{
			detailIcon.sprite=animals[(int)pen.Id];
			float duration=Mathf.Max(1,pen.Duration);
			detailProgress.fillAmount=pen.State==ProductionState.Ready?1:pen.State==ProductionState.Producing?1-pen.Remaining/duration:0;
			detailStatus.text=!pen.IsOwned?"Не куплено":pen.State==ProductionState.Ready?"Готово":pen.State==ProductionState.Producing?Mathf.CeilToInt(pen.Remaining)+" с":"Ожидает корм";
		}
		public void RefreshPlot(CropPlot plot)
		{
			var p=plot.Snapshot();
			detailIcon.sprite=resources[p!=null?(int)p.crop:0];
			detailProgress.fillAmount=plot.State==PlotState.Ready?1:plot.State==PlotState.Growing&&p!=null?1-plot.Remaining/Mathf.Max(1,p.durationSeconds):0;
			detailStatus.text=plot.State==PlotState.Ready?"Урожай готов":plot.State==PlotState.Growing?Mathf.CeilToInt(plot.Remaining)+" с":"Свободная грядка";
		}
		public void BeginSettings()
		{
			var s=game.CurrentSettings;
			music.SetValueWithoutNotify(s!=null?s.music:.8f);sound.SetValueWithoutNotify(s!=null?s.sound:.8f);
			if(ambience!=null)ambience.SetValueWithoutNotify(PlayerPrefs.GetFloat("Valley.Ambience",.65f));
			quality=QualitySettings.GetQualityLevel();fullscreen=Screen.fullScreen;
			resolution=0;var sizes=Screen.resolutions;
			for(int i=0;i<sizes.Length;i++)if(sizes[i].width==Screen.width&&sizes[i].height==Screen.height)resolution=i;
			SettingsLabels();
		}
		private void PreviewSound()
		{
			ValleySoundscape.MusicPreview=music.value;ValleySoundscape.SoundPreview=sound.value;
			if(ambience!=null)ValleySoundscape.AmbiencePreview=ambience.value;
			SettingsLabels();
		}
		private void SettingsLabels()
		{
			musicValue.text=Mathf.RoundToInt(music.value*100)+"%";soundValue.text=Mathf.RoundToInt(sound.value*100)+"%";
			if(ambience!=null&&ambienceValue!=null)ambienceValue.text=Mathf.RoundToInt(ambience.value*100)+"%";
			var names=QualitySettings.names;qualityValue.text=names.Length>quality?names[quality]:"Стандарт";
			var sizes=Screen.resolutions;resolutionValue.text=sizes.Length>resolution?sizes[resolution].width+" x "+sizes[resolution].height:Screen.width+" x "+Screen.height;
			windowValue.text=fullscreen?"Полный экран":"Оконный";
		}
	}
}
