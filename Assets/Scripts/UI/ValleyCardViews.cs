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
		[SerializeField] private GameObject stock,shop,map,orders,settings,detail;
		[SerializeField] private TMP_Text[] stockCounts,shopTitles,shopPrices,shopStatus,mapStatus,orderTitles,orderRewards,orderStatus,orderCounts;
		[SerializeField] private Button[] shopBuy,mapGo,orderDeliver;
		[SerializeField] private Image[] orderIcons;
		[SerializeField] private Sprite[] resources,animals;
		[SerializeField] private Image detailIcon,detailProgress;
		[SerializeField] private TMP_Text detailStatus;
		[SerializeField] private Slider music,sound;
		[SerializeField] private TMP_Text musicValue,soundValue,qualityValue,resolutionValue,windowValue;
		[SerializeField] private Button qualityNext,resolutionNext,windowToggle,apply,back;
		private static readonly PurchaseId[] ShopIds={PurchaseId.Well,PurchaseId.Sheep,PurchaseId.Bridge,PurchaseId.Cow,PurchaseId.Workshop,PurchaseId.Festival};
		private GameManager game;
		private Action close,goBack;
		private int quality,resolution;
		private bool fullscreen;

		public void Bind(GameManager manager,Action closePanel,Action backPanel)
		{
			game=manager;close=closePanel;goBack=backPanel;
			for(int i=0;i<shopBuy.Length;i++){int index=i;shopBuy[i].onClick.AddListener(()=>game.Buy(ShopIds[index],null));}
			for(int i=0;i<mapGo.Length;i++){ZoneId zone=(ZoneId)i;mapGo[i].onClick.AddListener(()=>{game.FocusZone(zone);close();});}
			for(int i=0;i<orderDeliver.Length;i++){bool story=i==0;orderDeliver[i].onClick.AddListener(()=>game.Deliver(story));}
			music.onValueChanged.AddListener(_=>SettingsLabels());sound.onValueChanged.AddListener(_=>SettingsLabels());
			qualityNext.onClick.AddListener(()=>{quality=(quality+1)%Mathf.Max(1,QualitySettings.names.Length);SettingsLabels();});
			resolutionNext.onClick.AddListener(()=>{resolution=(resolution+1)%Mathf.Max(1,Screen.resolutions.Length);SettingsLabels();});
			windowToggle.onClick.AddListener(()=>{fullscreen=!fullscreen;SettingsLabels();});
			apply.onClick.AddListener(()=>{game.ApplyPresentationSettings(music.value,sound.value,quality,fullscreen,resolution);goBack();});
			back.onClick.AddListener(()=>goBack());
			#if !UNITY_STANDALONE && !UNITY_EDITOR
			resolutionNext.interactable=false;windowToggle.interactable=false;
			#endif
			HideAll();
		}
		public void Show(string name)
		{
			stock.SetActive(name=="stock");shop.SetActive(name=="shop");map.SetActive(name=="map");
			orders.SetActive(name=="orders");settings.SetActive(name=="settings");detail.SetActive(name=="animal"||name=="plot");
		}
		public void HideAll()=>Show("");
		public void RefreshStock()
		{
			for(int i=0;i<stockCounts.Length;i++)stockCounts[i].text=game.Economy.Count((ItemId)i).ToString();
		}
		public void RefreshShop()
		{
			for(int i=0;i<ShopIds.Length;i++)
			{
				var id=ShopIds[i];var def=game.ShopItem(id);
				if(def==null){shopBuy[i].interactable=false;shopStatus[i].text="Недоступно";continue;}
				shopTitles[i].text=def.displayName;shopPrices[i].text=def.coinPrice.ToString();
				bool owned=game.Owned(id),unlocked=game.PurchaseAvailable(id);
				bool affordable=game.Economy.Coins>=def.coinPrice;
				if(def.materialCost!=null)foreach(var cost in def.materialCost)affordable&=game.Economy.Count(cost.item)>=cost.amount;
				shopStatus[i].text=owned?"Построено":!unlocked?"Откроется: Q"+def.unlockQuest.ToString("00"):!affordable?"Не хватает ресурсов":id==PurchaseId.Bridge?"Дополнительно: 5 дерева":"Готово к покупке";
				shopBuy[i].interactable=unlocked&&affordable&&!owned;
			}
		}
		public void RefreshMap()
		{
			for(int i=0;i<mapGo.Length;i++)
			{
				var z=(ZoneId)i;bool unlocked=game.IsUnlocked(z);
				mapStatus[i].text=game.CurrentZone==z?"Вы здесь":unlocked?"Открыто":i==1?"Пройдите три в ряд":"Отремонтируйте мост";
				mapGo[i].interactable=unlocked&&game.CurrentZone!=z;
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
			float duration=Mathf.Max(1,pen.Definition.productionSeconds);
			detailProgress.fillAmount=pen.State==ProductionState.Ready?1:pen.State==ProductionState.Producing?1-pen.Remaining/duration:0;
			detailStatus.text=pen.State==ProductionState.Ready?"Готово":pen.State==ProductionState.Producing?Mathf.CeilToInt(pen.Remaining)+" с":"Ожидает корм";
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
			quality=QualitySettings.GetQualityLevel();fullscreen=Screen.fullScreen;
			resolution=0;var sizes=Screen.resolutions;
			for(int i=0;i<sizes.Length;i++)if(sizes[i].width==Screen.width&&sizes[i].height==Screen.height)resolution=i;
			SettingsLabels();
		}
		private void SettingsLabels()
		{
			musicValue.text=Mathf.RoundToInt(music.value*100)+"%";soundValue.text=Mathf.RoundToInt(sound.value*100)+"%";
			var names=QualitySettings.names;qualityValue.text=names.Length>quality?names[quality]:"Стандарт";
			var sizes=Screen.resolutions;resolutionValue.text=sizes.Length>resolution?sizes[resolution].width+" x "+sizes[resolution].height:Screen.width+" x "+Screen.height;
			windowValue.text=fullscreen?"Полный экран":"Оконный";
		}
	}
}
