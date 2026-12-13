using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Core;
using DagestanValley.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		[MenuItem("Dagestan Valley/Art/3. Apply final UI and lighting (keep existing world)")]
		public static void ApplyPremiumPresentation()
		{
			if(EditorApplication.isPlayingOrWillChangePlaymode)return;
			if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
			var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
			var game=Object.FindObjectOfType<GameManager>();
			var cam=Camera.main;
			if(game==null||cam==null){Debug.LogError("FarmWorld GameManager/Camera missing.");return;}
			if(Object.FindObjectOfType<ValleyHUD>(true)==null)
			{
				Debug.LogError("The local three-zone world has not been built. Run art option 2 first.");return;
			}
			try
			{
				EnsureFolders();ConfigureUrp();ConfigureLighting(scene.GetRootGameObjects());ConfigurePost(cam);
				ApplySurfaceTextures();ConfigureAmbientOcclusion();
				BuildHud(game,cam);
				EditorSceneManager.MarkSceneDirty(scene);
				AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
				RefreshExistingMenuTypography(scene);
				AssetDatabase.SaveAssets();
				Debug.Log("Premium presentation saved. Existing world, gameplay roots and serialized references were retained. All UI widgets are scene objects.");
			}
			catch(Exception ex){Debug.LogError("Presentation update stopped: "+ex);}
		}

		private static Button GraphicButton(string name,Transform parent,Vector2 anchor,Vector2 offset,Vector2 size,string key)
		{
			var r=Rect(name,parent,anchor,anchor,offset,size);
			var im=r.gameObject.AddComponent<Image>();im.sprite=ReferenceSprite(key);im.preserveAspect=true;
			if(im.sprite==null){im.sprite=rounded;im.color=Cream;Label("Label",r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,name,22,Ink);}
			var button=r.gameObject.AddComponent<Button>();button.targetGraphic=im;
			var colors=button.colors;colors.highlightedColor=new Color(1,.96f,.86f);colors.pressedColor=new Color(.78f,.72f,.59f);button.colors=colors;return button;
		}
		private static Image Illustration(Transform parent,string name,string key,Vector2 anchor,Vector2 pos,Vector2 size)
		{
			var r=Rect(name,parent,anchor,anchor,pos,size);
			var im=r.gameObject.AddComponent<Image>();im.sprite=ReferenceSprite(key);im.preserveAspect=true;im.raycastTarget=false;return im;
		}
		private static RectTransform Card(string name,Transform parent,Vector2 pos,Vector2 size)
		{
			var r=Rect(name,parent,new Vector2(.5f,.5f),new Vector2(.5f,.5f),pos,size);
			var im=r.gameObject.AddComponent<Image>();im.sprite=ReferenceSprite("Slot");im.type=Image.Type.Sliced;im.raycastTarget=false;return r;
		}
		private static RectTransform CardGroup(string name,Transform panel)
		{
			return Rect(name,panel,Vector2.zero,Vector2.one,new Vector2(0,-38),new Vector2(-48,-110));
		}
		private static TMP_Text CardText(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,string text,float fontSize=26)
		{
			var t=Label(name,parent,anchor,anchor,pos,size,text,fontSize,Ink);t.fontStyle=FontStyles.Bold;return t;
		}
		private static Slider SettingSlider(Transform parent,Vector2 pos)
		{
			var root=Rect("Slider",parent,new Vector2(.5f,.5f),new Vector2(.5f,.5f),pos,new Vector2(420,60));
			var touchArea=root.gameObject.AddComponent<Image>();touchArea.color=new Color(1,1,1,0);
			var bg=Rect("Track",root,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(0,-38));
			var bgImg=bg.gameObject.AddComponent<Image>();bgImg.sprite=rounded;bgImg.type=Image.Type.Sliced;bgImg.color=new Color32(210,190,154,255);
			var fillArea=Rect("Fill area",root,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-30,-40));
			var fill=Rect("Fill",fillArea,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			var fillImg=fill.gameObject.AddComponent<Image>();fillImg.sprite=rounded;fillImg.type=Image.Type.Sliced;fillImg.color=new Color32(114,161,70,255);fillImg.raycastTarget=false;
			var handleArea=Rect("Handle area",root,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-30,0));
			var handle=Rect("Handle",handleArea,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(42,42));
			var handleImg=handle.gameObject.AddComponent<Image>();handleImg.sprite=SliderThumb();handleImg.preserveAspect=true;
			var slider=root.gameObject.AddComponent<Slider>();slider.targetGraphic=handleImg;slider.fillRect=fill;slider.handleRect=handle;
			slider.direction=Slider.Direction.LeftToRight;slider.minValue=0;slider.maxValue=1;slider.value=.8f;return slider;
		}
		private static ValleyCardViews BuildCardViews(RectTransform panel)
		{
			var v=panel.gameObject.AddComponent<ValleyCardViews>();
			var resources=new[]{"Wheat","Carrot","Berry","Egg","Wool","Milk","Cheese","Wood"};
			var animals=new[]{"Chicken","Sheep","Cow"};
			var shopArt=new[]{"Well","Sheep","Bridge","Cow","Workshop","Stock"};
			var stock=CardGroup("Inventory grid",panel);
			var stockCounts=new Object[8];
			for(int i=0;i<8;i++)
			{
				var card=Card(resources[i],stock,new Vector2((i%4-1.5f)*244,(.5f-i/4)*270),new Vector2(224,246));
				Illustration(card,"Resource",resources[i],new Vector2(.5f,1),new Vector2(0,-83),new Vector2(142,142));
				CardText("Name",card,new Vector2(.5f,0),new Vector2(0,76),new Vector2(210,38),GameManager.ResourceNames[i],26);
				stockCounts[i]=CardText("Quantity",card,new Vector2(.5f,0),new Vector2(0,30),new Vector2(210,44),"0",38);
			}
			var shop=CardGroup("Shop cards",panel);
			var shopTitles=new Object[6];var shopPrices=new Object[6];var shopStatus=new Object[6];var shopBuy=new Object[6];
			var shopCards=new Object[6];var shopTabs=new Object[3];
			string[] categories={"Постройки","Животные","Улучшения"};
			for(int i=0;i<3;i++)shopTabs[i]=UiButton("Category "+i,shop,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2((i-1)*326,267),new Vector2(305,46),categories[i],out _);
			for(int i=0;i<6;i++)
			{
				var card=Card(shopArt[i],shop,new Vector2((i%2-.5f)*345,115-i/2*248),new Vector2(322,238));shopCards[i]=card.gameObject;
				Illustration(card,"Artwork",shopArt[i],new Vector2(.5f,1),new Vector2(0,-53),new Vector2(94,94));
				shopTitles[i]=CardText("Name",card,new Vector2(.5f,0),new Vector2(0,119),new Vector2(286,34),"",25);
				Illustration(card,"Coin","Coin",new Vector2(.5f,0),new Vector2(-39,87),new Vector2(27,27));
				shopPrices[i]=CardText("Price",card,new Vector2(.5f,0),new Vector2(18,87),new Vector2(105,30),"",24);
				shopStatus[i]=CardText("Status",card,new Vector2(.5f,0),new Vector2(0,59),new Vector2(295,28),"",19);
				shopBuy[i]=UiButton("Buy",card,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,26),new Vector2(275,42),"Купить",out _);
			}
			var upgrade=Card("Plot upgrade",shop,new Vector2(0,-12),new Vector2(570,310));
			Illustration(upgrade,"Plot","Plot",new Vector2(.5f,1),new Vector2(0,-78),new Vector2(136,136));
			CardText("Name",upgrade,new Vector2(.5f,0),new Vector2(0,126),new Vector2(530,45),"Улучшение грядки",29);
			CardText("Hint",upgrade,new Vector2(.5f,0),new Vector2(0,63),new Vector2(530,77),"Выберите нужную грядку в мире.\nСтоимость и покупка — в её карточке.",23);
			upgrade.gameObject.SetActive(false);
			var journal=CardGroup("Quest journal",panel);
			var journalCurrent=CardText("Current objective",Card("Story objective",journal,new Vector2(252,180),new Vector2(485,143)),new Vector2(.5f,.5f),Vector2.zero,new Vector2(460,128),"",29);
			var progressCard=Card("Chapter progress",journal,new Vector2(252,53),new Vector2(485,101));
			var journalProgress=CardText("Story progress",progressCard,new Vector2(.5f,.5f),new Vector2(0,17),new Vector2(460,53),"",24);
			var progressTrack=Rect("Track",progressCard,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-24),new Vector2(424,14));
			Plate(progressTrack,new Color32(166,142,104,255),false);
			var progressFill=Rect("Fill",progressTrack,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			var journalFill=progressFill.gameObject.AddComponent<Image>();journalFill.sprite=ReferenceSprite("Primary");journalFill.type=Image.Type.Filled;journalFill.fillMethod=Image.FillMethod.Horizontal;journalFill.raycastTarget=false;
			var journalOrders=CardText("Orders",Card("Additional progress",journal,new Vector2(252,-55),new Vector2(485,100)),new Vector2(.5f,.5f),Vector2.zero,new Vector2(460,91),"",24);
			var journalRows=new Object[16];var journalChecks=new Object[16];
			var history=Card("Campaign history",journal,new Vector2(-254,66),new Vector2(488,374));
			var viewport=Rect("Viewport",history,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-18,-18));
			var viewportImage=viewport.gameObject.AddComponent<Image>();viewportImage.color=new Color(1,1,1,.005f);
			viewport.gameObject.AddComponent<RectMask2D>();
			var content=Rect("Quest entries",viewport,new Vector2(0,1),new Vector2(1,1),Vector2.zero,new Vector2(0,16*53));
			content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
			var scroll=history.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
			for(int i=0;i<16;i++)
			{
				var row=Rect("Quest "+(i+1),content,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-26-i*53),new Vector2(-6,49));
				Plate(row,new Color32(248,238,212,255),false);
				var label=Label("Quest description",row,Vector2.zero,Vector2.one,new Vector2(14,0),new Vector2(-40,0),"",20,Ink);
				label.alignment=TextAlignmentOptions.MidlineLeft;journalRows[i]=label;
				var check=Illustration(row,"Completed","Check",new Vector2(0,.5f),new Vector2(18,0),new Vector2(29,29));check.enabled=false;journalChecks[i]=check;
			}
			scroll.verticalNormalizedPosition=1;
			var map=CardGroup("Location cards",panel);
			var mapStatus=new Object[3];var mapGo=new Object[3];string[] mapArt={"Well","Sheep","Plot"};
			for(int i=0;i<3;i++)
			{
				var card=Card("Zone "+i,map,new Vector2((i-1)*330,22),new Vector2(306,376));
				var zoneArt=Illustration(card,"Zone artwork",mapArt[i],new Vector2(.5f,1),new Vector2(0,-115),new Vector2(202,202));
				var preview=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ZonePreviews/"+i+".png");
				if(preview!=null){zoneArt.sprite=preview;zoneArt.rectTransform.sizeDelta=new Vector2(278,180);}
				CardText("Name",card,new Vector2(.5f,0),new Vector2(0,130),new Vector2(284,63),GameManager.ZoneNames[i],28);
				mapStatus[i]=CardText("Status",card,new Vector2(.5f,0),new Vector2(0,80),new Vector2(278,42),"",21);
				mapGo[i]=UiButton("Travel",card,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,29),new Vector2(260,50),"Перейти",out _);
			}
			var orders=CardGroup("Order cards",panel);
			var orderTitles=new Object[2];var orderRewards=new Object[2];var orderStatus=new Object[2];var orderDeliver=new Object[2];var orderIcons=new Object[6];var orderCounts=new Object[6];
			for(int i=0;i<2;i++)
			{
				var card=Card("Order "+i,orders,new Vector2((i-.5f)*500,0),new Vector2(480,514));
				orderTitles[i]=CardText("Title",card,new Vector2(.5f,1),new Vector2(0,-40),new Vector2(450,56),"Заказ",30);
				for(int j=0;j<3;j++)
				{
					var slot=Card("Required item "+j,card,new Vector2((j-1)*143,30),new Vector2(135,182));
					orderIcons[i*3+j]=Illustration(slot,"Product","Wheat",new Vector2(.5f,1),new Vector2(0,-65),new Vector2(108,108));
					orderCounts[i*3+j]=CardText("Have / need",slot,new Vector2(.5f,0),new Vector2(0,28),new Vector2(125,43),"0 / 4",25);
				}
				Illustration(card,"Reward coin","Coin",new Vector2(.5f,0),new Vector2(-44,167),new Vector2(52,52));
				orderRewards[i]=CardText("Reward",card,new Vector2(.5f,0),new Vector2(43,167),new Vector2(150,58),"230",38);
				orderStatus[i]=CardText("Status",card,new Vector2(.5f,0),new Vector2(0,107),new Vector2(450,42),"",23);
				orderDeliver[i]=UiButton("Deliver",card,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,46),new Vector2(400,60),"Сдать заказ",out _);
			}
			var detail=Rect("Context detail",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-246,48),new Vector2(190,205));
			var detailIcon=Illustration(detail,"Product artwork","Plot",new Vector2(.5f,1),new Vector2(0,-65),new Vector2(124,124));
			var detailStatus=CardText("State",detail,new Vector2(.5f,0),new Vector2(0,51),new Vector2(190,39),"",20);
			var track=Card("Progress",detail,new Vector2(0,-78),new Vector2(170,22));
			var fill=Rect("Fill",track,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-6,-6));
			var detailProgress=fill.gameObject.AddComponent<Image>();detailProgress.sprite=ReferenceSprite("Primary");detailProgress.type=Image.Type.Filled;detailProgress.fillMethod=Image.FillMethod.Horizontal;detailProgress.raycastTarget=false;
			var settings=CardGroup("Settings controls",panel);
			var music=SettingSlider(settings,new Vector2(72,224));
			var sound=SettingSlider(settings,new Vector2(72,154));
			var ambience=SettingSlider(settings,new Vector2(72,84));
			CardText("Music",settings,new Vector2(.5f,.5f),new Vector2(-290,224),new Vector2(250,55),"Музыка",27);
			CardText("Sound",settings,new Vector2(.5f,.5f),new Vector2(-290,154),new Vector2(250,55),"Звуки",27);
			var musicValue=CardText("Music amount",settings,new Vector2(.5f,.5f),new Vector2(350,224),new Vector2(115,45),"80%",25);
			var soundValue=CardText("Sound amount",settings,new Vector2(.5f,.5f),new Vector2(350,154),new Vector2(115,45),"80%",25);
			CardText("Ambience",settings,new Vector2(.5f,.5f),new Vector2(-290,84),new Vector2(250,55),"Природа",27);
			var ambienceValue=CardText("Ambience amount",settings,new Vector2(.5f,.5f),new Vector2(350,84),new Vector2(115,45),"65%",25);
			CardText("Quality",settings,new Vector2(.5f,.5f),new Vector2(-290,14),new Vector2(250,55),"Качество",27);
			CardText("Resolution",settings,new Vector2(.5f,.5f),new Vector2(-290,-52),new Vector2(250,55),"Разрешение",27);
			CardText("Mode",settings,new Vector2(.5f,.5f),new Vector2(-290,-132),new Vector2(250,55),"Режим",27);
			var qualityNext=UiButton("Quality",settings,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(130,14),new Vector2(480,60),"",out TMP_Text qualityValue);
			var resolutionNext=UiButton("Resolution",settings,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(130,-52),new Vector2(480,60),"",out TMP_Text resolutionValue);
			var windowToggle=UiButton("Window",settings,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(130,-132),new Vector2(480,60),"",out TMP_Text windowValue);
			var apply=UiButton("Apply",settings,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(170,38),new Vector2(300,62),"Применить",out _);
			var back=UiButton("Back",settings,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-170,38),new Vector2(300,62),"Назад",out _,new Color32(118,80,49,255));
			SetRefs(v,new Dictionary<string,Object>{
				{"stock",stock.gameObject},{"shop",shop.gameObject},{"map",map.gameObject},{"orders",orders.gameObject},{"settings",settings.gameObject},{"detail",detail.gameObject},
				{"journal",journal.gameObject},{"shopUpgrade",upgrade.gameObject},{"journalCurrent",journalCurrent},{"journalProgress",journalProgress},{"journalOrders",journalOrders},{"journalFill",journalFill},
				{"detailIcon",detailIcon},{"detailProgress",detailProgress},{"detailStatus",detailStatus},{"music",music},{"sound",sound},{"ambience",ambience},{"ambienceValue",ambienceValue},
				{"musicValue",musicValue},{"soundValue",soundValue},{"qualityValue",qualityValue},{"resolutionValue",resolutionValue},{"windowValue",windowValue},
				{"qualityNext",qualityNext},{"resolutionNext",resolutionNext},{"windowToggle",windowToggle},{"apply",apply},{"back",back}});
			var so=new SerializedObject(v);
			foreach(var pair in new Dictionary<string,Object[]>{
				{"stockCounts",stockCounts},{"shopTitles",shopTitles},{"shopPrices",shopPrices},{"shopStatus",shopStatus},{"shopBuy",shopBuy},
				{"shopCards",shopCards},{"shopTabs",shopTabs},{"journalRows",journalRows},{"journalChecks",journalChecks},
				{"mapStatus",mapStatus},{"mapGo",mapGo},{"orderTitles",orderTitles},{"orderRewards",orderRewards},{"orderStatus",orderStatus},
				{"orderDeliver",orderDeliver},{"orderIcons",orderIcons},{"orderCounts",orderCounts},
				{"resources",resources.Select(x=>(Object)ReferenceSprite(x)).ToArray()},{"animals",animals.Select(x=>(Object)ReferenceSprite(x)).ToArray()}})
				SetArray(so,pair.Key,pair.Value);
			so.ApplyModifiedPropertiesWithoutUndo();
			journal.gameObject.SetActive(false);stock.gameObject.SetActive(false);shop.gameObject.SetActive(false);map.gameObject.SetActive(false);orders.gameObject.SetActive(false);settings.gameObject.SetActive(false);detail.gameObject.SetActive(false);
			return v;
		}

		private static void ApplySurfaceTextures()
		{
			const string dir="Assets/Textures/Valley/V2";Directory.CreateDirectory(dir);
			AssetDatabase.Refresh();
			foreach(string key in new[]{"Meadow","Limestone","Timber","Soil"})
			{
				string path=dir+"/"+key+".png";
				if(!File.Exists(path))
				{
					const int size=256;var tex=new Texture2D(size,size,TextureFormat.RGB24,false);
					for(int y=0;y<size;y++)for(int x=0;x<size;x++)
					{
						float u=x/(float)size,v=y/(float)size;
						float n=Mathf.PerlinNoise(u*9+17,v*9+31);
						float fine=Mathf.PerlinNoise(u*47+3,v*47+11);
						float grain=key=="Timber"?Mathf.PerlinNoise(u*46+11,v*3+29):fine;
						float c=Mathf.Clamp01(.90f+n*.055f+grain*.045f);
						tex.SetPixel(x,y,new Color(c,c,c));
					}
					tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
					AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
				}
				var importer=AssetImporter.GetAtPath(path) as TextureImporter;
				if(importer!=null){importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.SaveAndReimport();}
				var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
				foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Materials"}))
				{
					var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
					if(mat==null||!mat.HasProperty("_BaseMap"))continue;
					if(!AssetDatabase.GetAssetPath(mat).StartsWith(MatRoot+"/",StringComparison.Ordinal))continue;
					string n=mat.name.ToLowerInvariant();
					bool use=key=="Meadow"&&(n.Contains("meadow")||n.Contains("grass"))||key=="Limestone"&&(n.Contains("limestone")||n.Contains("rock")||n.Contains("stone"))||key=="Timber"&&(n.Contains("timber")||n.Contains("walnut")||n.Contains("wood"))||key=="Soil"&&n.Contains("soil");
					if(!use)continue;
					mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",new Vector2(.55f,.55f));EditorUtility.SetDirty(mat);
				}
			}
		}
		private static void ConfigureAmbientOcclusion()
		{
			var pipeline=GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
			if(pipeline==null)return;
			var pipelineObject=new SerializedObject(pipeline);var list=pipelineObject.FindProperty("m_RendererDataList");
			if(list==null||list.arraySize==0)return;
			var renderer=list.GetArrayElementAtIndex(0).objectReferenceValue as UniversalRendererData;
			if(renderer==null)return;
			try
			{
				var type=typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
				if(type==null){Debug.Log("SSAO not exposed by installed URP; skipped.");return;}
				var feature=renderer.rendererFeatures.FirstOrDefault(x=>x!=null&&x.GetType()==type);
				if(feature==null)
				{
					feature=ScriptableObject.CreateInstance(type) as ScriptableRendererFeature;
					if(feature==null)return;
					feature.name="Valley Ambient Occlusion";AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);
				}
				feature.SetActive(true);var so=new SerializedObject(feature);
				var cfg=so.FindProperty("m_Settings");
				if(cfg!=null)
				{
					var intensity=cfg.FindPropertyRelative("Intensity");if(intensity!=null)intensity.floatValue=.45f;
					var radius=cfg.FindPropertyRelative("Radius");if(radius!=null)radius.floatValue=.35f;
					var down=cfg.FindPropertyRelative("Downsample");if(down!=null)down.boolValue=true;
				}
				so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);
				var ro=new SerializedObject(renderer);var map=ro.FindProperty("m_RendererFeatureMap");
				if(map!=null)
				{
					map.arraySize=renderer.rendererFeatures.Count;
					for(int i=0;i<map.arraySize;i++)
					{
						long localId=0;var item=renderer.rendererFeatures[i];
						if(item!=null)AssetDatabase.TryGetGUIDAndLocalFileIdentifier(item,out string ignored,out localId);
						map.GetArrayElementAtIndex(i).longValue=localId;
					}
					ro.ApplyModifiedPropertiesWithoutUndo();
				}
				Debug.Log("SSAO enabled on Valley renderer; verify desktop/mobile performance.");
			}
			catch(Exception ex){Debug.LogWarning("SSAO skipped: "+ex.Message);}
		}
	}
}
