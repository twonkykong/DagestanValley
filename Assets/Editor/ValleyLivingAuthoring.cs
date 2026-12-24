using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Core;
using DagestanValley.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private static void BuildLivingActivities(GameManager game,ValleyHUD hud,RectTransform root,ValleyExperience exp,ValleySoundscape audio)
		{
			if(exp==null)return;
			const string iconFolder = "Decorations/";
			// Keep the same order as MakeDecor and ValleyLivingActivities.Names.
			string[] iconKeys =
			{
				"Poppies", "YellowFlowers", "Lavender", "WhiteDaisies",
				"ClayPot", "FlowerUrn", "WoodenBench", "StoneBench",
				"GardenLantern", "TallLantern", "Barrel", "Basket",
				"StonePlanter", "Carpet", "WattleFence", "BerryBush",
				"AppleTree", "BlossomingTree", "BirdFeeder", "GardenArch"
			};
			if (iconKeys.Length != ValleyLivingActivities.Names.Length)
				throw new InvalidOperationException("Each decoration needs a matching icon.");

			var icons = new Sprite[iconKeys.Length];
			for (int i = 0; i < iconKeys.Length; i++)
			{
				string key = iconFolder + iconKeys[i];
				icons[i] = ReferenceSprite(key);
				if (icons[i] == null)
					throw new FileNotFoundException($"Missing decoration sprite: Assets/UI/ValleySkin/{key}.png");
			}

			if(palette==null||palette.Length<31)palette=CreatePalette();
			const string dir="Assets/Models/Decorations";
			Directory.CreateDirectory(dir);AssetDatabase.Refresh();
			var living=root.gameObject.AddComponent<ValleyLivingActivities>();
			living.game=game;living.hud=hud;living.cameraController=exp.cameraController;living.audio=audio;living.noticeLayer=exp.notice;
			var world=GameObject.Find("Valley UX World").transform;
			var authored=new GameObject("Living Valley activities").transform;authored.SetParent(world,false);
			var tmp=new GameObject("Temporary decor authoring").transform;
			living.decorations = new GameObject[iconKeys.Length];
			living.decorIcons = icons;
			try
			{
				for (int i = 0; i < iconKeys.Length; i++)
				{
					var mesh=new DagestanLandscapeMesh(palette.Length,1200+i);
					MakeDecor(mesh,i);
					var obj=mesh.Save("Decor item "+i,tmp,dir+"/Decor"+i+".asset",palette);
					living.decorations[i]=PrefabUtility.SaveAsPrefabAsset(obj,dir+"/Decor"+i+".prefab");
					Object.DestroyImmediate(obj);
				}
			}
			finally{Object.DestroyImmediate(tmp.gameObject);}
			var ghostPath="Assets/Materials/ValleyDecorPreview.mat";
			var ghost=AssetDatabase.LoadAssetAtPath<Material>(ghostPath);
			if(ghost==null)
			{
				var shader=Shader.Find("Universal Render Pipeline/Lit");
				ghost=new Material(shader);AssetDatabase.CreateAsset(ghost,ghostPath);
			}
			ghost.SetColor("_BaseColor",new Color(.44f,.83f,.37f,.55f));
			ghost.SetFloat("_Surface",1);ghost.SetFloat("_Blend",0);ghost.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
			ghost.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);ghost.SetFloat("_ZWrite",0);
			ghost.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");ghost.SetOverrideTag("RenderType","Transparent");ghost.renderQueue=3000;
			EditorUtility.SetDirty(ghost);living.ghostMaterial=ghost;

			var gameRefs=new SerializedObject(game);
			var zones=gameRefs.FindProperty("zoneAnchors");
			var spots=new List<DecorSpot>();
			Vector2[][] positions=
			{
				new[]{new Vector2(-14.2f,-6.8f),new Vector2(-8.6f,-6.2f),new Vector2(-5.4f,3.0f),new Vector2(4.5f,4.0f),new Vector2(9.2f,-5.5f),new Vector2(15.7f,-3.0f)},
				new[]{new Vector2(-13.0f,-10.9f),new Vector2(-4.4f,-11.0f),new Vector2(4.3f,-11.0f),new Vector2(6.7f,4.7f),new Vector2(15.0f,1.3f),new Vector2(-5.0f,5.0f)},
				new[]{new Vector2(-13.4f,-10.8f),new Vector2(-4.4f,-11.0f),new Vector2(4.3f,-11.0f),new Vector2(14.5f,-7.2f),new Vector2(-8.2f,1.8f),new Vector2(-4.0f,9.3f)}
			};
			string[] keys={"Yard","Grove","Terraces"};
			for(int zone=0;zone<3;zone++)
			{
				var origin=zones.GetArrayElementAtIndex(zone).objectReferenceValue as Transform;
				if(origin==null)throw new InvalidOperationException("Living Valley missing zone anchor "+zone);
				for(int i=0;i<6;i++)
				{
					var p=positions[zone][i];
					var anchor=new GameObject("Decor pad "+zone+"-"+(i+1)).transform;anchor.SetParent(authored,false);
					anchor.position=origin.TransformPoint(new Vector3(p.x,GroundSample(keys[zone],p.x,p.y)+.07f,p.y));
					var guide=new GameObject("Placement guide",typeof(LineRenderer));guide.transform.SetParent(anchor,false);
					var line=guide.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.sharedMaterial=FeedbackMaterial();
					line.positionCount=4;line.SetPositions(new[]{new Vector3(-1.15f,.03f,-1.15f),new Vector3(-1.15f,.03f,1.15f),new Vector3(1.15f,.03f,1.15f),new Vector3(1.15f,.03f,-1.15f)});
					line.widthMultiplier=.045f;line.startColor=line.endColor=new Color(.94f,.84f,.30f,.93f);line.shadowCastingMode=ShadowCastingMode.Off;
					guide.SetActive(false);spots.Add(new DecorSpot{zone=zone,slot=i,anchor=anchor,guide=guide});
				}
				var mesh=new DagestanLandscapeMesh(palette.Length,1300+zone);
				// Small decoration kiosk, a basket of flowers, or a gathering patch.
				Vector3 desk=new Vector3(-5,0,-12);
				foreach(float x in new[]{-.65f,.65f})foreach(float z in new[]{-.42f,.42f})
					mesh.Stone(desk+new Vector3(x,.37f,z),new Vector3(.14f,.74f,.14f),0,12,.025f);
				mesh.Stone(desk+new Vector3(0,.78f,0),new Vector3(1.55f,.15f,1.12f),0,13,.025f);
				Pottery(mesh,desk+new Vector3(-.43f,.86f,0),.40f);
				Flowers(mesh,desk+new Vector3(-.43f,1.22f,0),.34f,28,5);
				mesh.Stone(desk+new Vector3(.27f,.87f,.1f),new Vector3(.57f,.06f,.62f),0,30,.02f);
				for(int i=0;i<3;i++)mesh.Stone(desk+new Vector3(.15f+i*.12f,.93f,.1f),new Vector3(.06f,.07f,.45f),0,23,.02f);
				Vector3 patch=new Vector3(-15,GroundSample(keys[zone],-15,-4)+.04f,-4);
				for(int i=0;i<9;i++)
				{
					var pos=patch+new Vector3(mesh.Range(-.72f,.72f),0,mesh.Range(-.66f,.66f));
					if(zone==1)
					{
						Branch(mesh,pos,pos+Vector3.up*.23f,.04f,.035f,18);
						Crown(mesh,pos+Vector3.up*.24f,new Vector3(.17f,.075f,.17f),i%2==0?26:28);
					}
					else if(zone==2)
					{
						Crown(mesh,pos+Vector3.up*.22f,new Vector3(.23f,.26f,.22f),25);
						Crown(mesh,pos+new Vector3(.12f,.34f,.1f),new Vector3(.075f,.075f,.075f),17);
					}
					else Flowers(mesh,pos,.23f,i%2==0?23:28,3);
				}
				if(zone==0)
				{
					var station=new Vector3(7,0,9);
					foreach(float x in new[]{-.85f,.85f})foreach(float z in new[]{-.58f,.58f})
						mesh.Stone(station+new Vector3(x,.45f,z),new Vector3(.16f,.9f,.16f),0,12,.025f);
					mesh.Stone(station+new Vector3(0,.93f,0),new Vector3(2.0f,.16f,1.45f),0,13,.035f);
					for(int row=0;row<3;row++)for(int col=0;col<4;col++)
					{
						float size=.11f+row*.055f;
						Crown(mesh,station+new Vector3((col-1.5f)*.38f,1.03f+size,(row-1)*.32f),Vector3.one*size,new[]{23,28,17,5}[col]);
					}
				}
				if(zone==1)
				{
					var dock=new Vector3(-15,0,2);
					for(int i=0;i<8;i++)mesh.Stone(dock+new Vector3(-.95f+i*.27f,.10f,0),new Vector3(.28f,.22f,1.20f),0,13,.025f);
					Branch(mesh,dock+new Vector3(.6f,.2f,.4f),dock+new Vector3(-.58f,1.48f,.4f),.035f,.008f,12);
					Branch(mesh,dock+new Vector3(-.58f,1.48f,.4f),dock+new Vector3(-.58f,.22f,.4f),.009f,.009f,30);
					Crown(mesh,dock+new Vector3(-.58f,.27f,.4f),new Vector3(.055f,.08f,.055f),28);
					Pottery(mesh,dock+new Vector3(.82f,.22f,-.2f),.45f);
				}
				var stationMesh=mesh.Save("Living landmarks "+zone,authored,dir+"/Landmarks"+zone+".asset",palette);
				stationMesh.transform.position=origin.position;
			}
			living.spots=spots.ToArray();
			BuildDecorPanel(root, living, iconFolder + iconKeys[0]);
			BuildMergePanel(root,living);BuildFishingPanel(root,living);
			foreach(var panel in new[]{living.decorPanel,living.mergePanel,living.fishPanel})
			{
				foreach(var button in panel.GetComponentsInChildren<Button>(true))
				{
					var motion=button.gameObject.AddComponent<ValleyButtonMotion>();motion.experience=exp;
				}
				panel.SetActive(false);
			}
			SetRefs(hud,new Dictionary<string,Object>{{"living",living}});
			report.Add("Living Valley: 20 decoration prefabs, 18 reserved placement pads, harvest merge board, fishing and 3 nature collection points.");
		}
		private static void Flowers(DagestanLandscapeMesh m,Vector3 pos,float height,int color,int count)
		{
			for(int i=0;i<count;i++)
			{
				float a=i*2.39996f,r=.07f+height*.31f*(i%3);
				Vector3 p=pos+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
				Vector3 top=p+Vector3.up*(height*(.73f+.08f*(i%4)));
				Branch(m,p,top,.012f,.006f,25);
				Crown(m,p+Vector3.up*height*.42f+new Vector3(.065f,0,0),new Vector3(.075f,.035f,.04f),5);
				for(int k=0;k<5;k++)
				{
					float t=k*2*Mathf.PI/5;
					Crown(m,top+new Vector3(Mathf.Cos(t)*.05f,0,Mathf.Sin(t)*.05f),new Vector3(.042f,.025f,.042f),color);
				}
				Crown(m,top+Vector3.up*.014f,new Vector3(.036f,.026f,.036f),23);
			}
		}
		private static void MakeDecor(DagestanLandscapeMesh m,int id)
		{
			if(id<4)
			{
				m.Stone(new Vector3(0,.10f,0),new Vector3(1.55f,.23f,.93f),0,0,.07f);
				m.Stone(new Vector3(0,.235f,0),new Vector3(1.38f,.06f,.76f),0,15,.07f);
				for(int i=0;i<6;i++)Flowers(m,new Vector3(-.5f+i%3*.50f,.27f,-.24f+i/3*.48f),.42f,new[]{28,23,17,18}[id],4);
			}
			else if(id==4||id==5||id==12)
			{
				Pottery(m,Vector3.zero,id==4?.54f:.70f);
				if(id==12)m.Stone(new Vector3(0,.12f,0),new Vector3(.73f,.22f,.73f),0,29,.05f);
				if(id!=4)Flowers(m,new Vector3(0,.72f,0),.58f,id==5?28:23,9);
			}
			else if(id==6||id==7)
			{
				int mat=id==6?13:29;
				foreach(float x in new[]{-.68f,.68f})
				{
					m.Stone(new Vector3(x,.21f,0),new Vector3(.22f,.42f,.60f),0,id==6?12:0,.04f);
					m.Stone(new Vector3(x,.70f,.25f),new Vector3(.12f,.8f,.12f),0,id==6?12:0,.03f);
				}
				m.Stone(new Vector3(0,.48f,0),new Vector3(1.72f,.16f,.64f),0,mat,.035f);
				m.Stone(new Vector3(0,.87f,.25f),new Vector3(1.72f,.34f,.13f),0,mat,.035f);
			}
			else if(id==8||id==9)
			{
				float h=id==8?1.05f:1.75f;
				m.Stone(new Vector3(0,.10f,0),new Vector3(.46f,.20f,.46f),0,0,.04f);
				Branch(m,Vector3.up*.18f,Vector3.up*h,.09f,.055f,12);
				m.Stone(Vector3.up*(h+.16f),new Vector3(.31f,.37f,.31f),0,23,.015f);
				foreach(float x in new[]{-.16f,.16f})foreach(float z in new[]{-.16f,.16f})
					m.Stone(new Vector3(x,h+.16f,z),new Vector3(.04f,.41f,.04f),0,12,.01f);
				m.Stone(Vector3.up*(h+.40f),new Vector3(.43f,.13f,.43f),0,12,.07f);
			}
			else if(id==10||id==11)
			{
				float h=id==10?.83f:.45f,r=id==10?.34f:.43f;
				Profile(m,new[]{Vector3.zero,Vector3.up*h*.15f,Vector3.up*h*.55f,Vector3.up*h},new[]{Vector2.one*r*.8f,Vector2.one*r,Vector2.one*r*1.08f,Vector2.one*r*.86f},id==10?13:27,16);
				for(int i=0;i<2;i++)Profile(m,new[]{Vector3.up*(h*(.25f+i*.5f)),Vector3.up*(h*(.31f+i*.5f))},new[]{Vector2.one*r*1.09f,Vector2.one*r*1.09f},12,16);
				if(id==11)for(int i=0;i<5;i++)Crown(m,new Vector3(m.Range(-.22f,.22f),h,m.Range(-.22f,.22f)),Vector3.one*.13f,i%2==0?28:23);
			}
			else if(id==13)
			{
				m.Stone(new Vector3(0,.04f,0),new Vector3(1.68f,.07f,1.04f),0,17,.015f);
				m.Stone(new Vector3(0,.082f,0),new Vector3(1.47f,.018f,.86f),0,12,.005f);
				for(int i=0;i<5;i++)
				{
					float x=-.55f+i*.275f;
					m.Stone(new Vector3(x,.103f,0),new Vector3(.19f,.018f,.19f),45,23,.005f);
					m.Stone(new Vector3(x,.114f,0),new Vector3(.075f,.018f,.075f),45,28,.005f);
				}
				foreach(float z in new[]{-.49f,.49f})for(int i=0;i<13;i++)
					m.Stone(new Vector3(-.73f+i*.12f,.055f,z),new Vector3(.045f,.035f,.17f),0,27,.02f);
			}
			else if(id==14)
			{
				for(int i=0;i<5;i++)m.Stone(new Vector3(-.75f+i*.375f,.40f,0),new Vector3(.10f,.80f,.12f),0,12,.025f);
				for(int i=0;i<4;i++)Branch(m,new Vector3(-.84f,.18f+i*.14f,-.04f),new Vector3(.84f,.18f+i*.14f,.04f),.045f,.045f,13);
			}
			else if(id>=15&&id<=17)
			{
				float h=id==15?.62f:id==16?1.55f:1.75f;
				Branch(m,Vector3.zero,Vector3.up*h,.11f,.028f,12);
				for(int i=0;i<7;i++)
				{
					float a=i*2*Mathf.PI/7;
					Vector3 p=new Vector3(Mathf.Cos(a)*.37f,h*.82f+(i%3)*.10f,Mathf.Sin(a)*.37f);
					Branch(m,Vector3.up*h*.38f,p,.043f,.018f,12);
					Crown(m,p,new Vector3(.37f,.32f,.37f),i%2==0?5:25);
					for(int k=0;k<3;k++)Crown(m,p+new Vector3(m.Range(-.24f,.24f),.20f,m.Range(-.22f,.22f)),Vector3.one*(id==17?.085f:.07f),id==17?18:17);
				}
			}
			else if(id==18)
			{
				Branch(m,Vector3.zero,Vector3.up*1.20f,.085f,.06f,12);
				m.Stone(Vector3.up*1.25f,new Vector3(.64f,.13f,.62f),0,13,.03f);
				foreach(float x in new[]{-.26f,.26f})foreach(float z in new[]{-.24f,.24f})
					m.Stone(new Vector3(x,1.49f,z),new Vector3(.07f,.43f,.07f),0,12,.02f);
				m.Stone(Vector3.up*1.76f,new Vector3(.77f,.14f,.73f),0,26,.06f);
				for(int i=0;i<8;i++)Crown(m,new Vector3(m.Range(-.23f,.23f),1.35f,m.Range(-.22f,.22f)),Vector3.one*.045f,23);
			}
			else
			{
				foreach(float x in new[]{-.72f,.72f})
				{
					Branch(m,new Vector3(x,0,0),new Vector3(x,1.72f,0),.13f,.10f,12);
					for(int i=0;i<5;i++)Crown(m,new Vector3(x+.08f, .29f+i*.29f,.08f),new Vector3(.25f,.19f,.21f),i%2==0?25:5);
				}
				Branch(m,new Vector3(-.72f,1.72f,0),new Vector3(0,2.02f,0),.11f,.11f,13);
				Branch(m,new Vector3(0,2.02f,0),new Vector3(.72f,1.72f,0),.11f,.11f,13);
				for(int i=0;i<6;i++)Crown(m,new Vector3(-.6f+i*.24f,1.95f,.08f),new Vector3(.20f,.16f,.21f),i%2==0?28:5);
			}
		}
		private static void BuildDecorPanel(RectTransform root, ValleyLivingActivities l, string initialIconKey)
		{
			var panel=Rect("Decoration panel",root,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(306,0),new Vector2(570,810));
			Plate(panel,new Color32(251,241,211,255));l.decorPanel=panel.gameObject;
			Label("Heading",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-23,-46),new Vector2(460,72),"Обустройство",40,Ink);
			l.decorClose=UiButton("Close decor",panel,new Vector2(1,1),new Vector2(1,1),new Vector2(-40,-39),new Vector2(60,60),"×",out _,new Color32(120,80,48,255));
			l.decorRecord=Label("Collection and money",panel,Vector2.up,Vector2.one,new Vector2(0,-118),new Vector2(-35,70),"",24,Ink);
			Label("Pick location",panel,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-183),new Vector2(-30,42),"Выберите площадку",25,Ink);
			l.slotButtons=new Button[6];l.slotLabels=new TMP_Text[6];
			for(int i=0;i<6;i++)l.slotButtons[i]=UiButton("Pad "+i,panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2((i-2.5f)*82,-242),new Vector2(74,54),(i+1).ToString(),out l.slotLabels[i]);
			l.decorIcon=Illustration(panel,"Decoration icon",initialIconKey,new Vector2(.5f,1),new Vector2(0,-330),new Vector2(112,112));
			l.previous=UiButton("Previous decor",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-192,-330),new Vector2(78,66),"←",out _);
			l.next=UiButton("Next decor",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(192,-330),new Vector2(78,66),"→",out _);
			l.decorName=Label("Decoration title",panel,Vector2.up,Vector2.one,new Vector2(0,-408),new Vector2(-35,55),"",30,Ink);
			l.decorInfo=Label("Decoration explanation",panel,Vector2.up,Vector2.one,new Vector2(0,-482),new Vector2(-50,90),"",24,Ink);
			l.buy=UiButton("Buy decor",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,221),new Vector2(488,65),"Купить",out l.buyText);
			l.rotate=UiButton("Rotate decor",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-126,142),new Vector2(236,62),"Повернуть",out _,new Color32(120,80,48,255));
			l.move=UiButton("Move decor",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(126,142),new Vector2(236,62),"Перенести",out l.moveText);
			l.sell=UiButton("Sell decor",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,62),new Vector2(488,59),"Продать за полцены",out _,new Color32(120,80,48,255));
		}
		private static void BuildMergePanel(RectTransform root,ValleyLivingActivities l)
		{
			var panel=Modal("Harvest merge",root,new Vector2(1160,914));l.mergePanel=panel.parent.gameObject;
			Label("Heading",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-51),new Vector2(820,67),"Слияние урожая",44,Ink);
			l.mergeClose=UiButton("Close merge",panel,new Vector2(1,1),new Vector2(1,1),new Vector2(-46,-45),new Vector2(64,64),"×",out _,new Color32(120,80,48,255));
			l.mergeStatus=Label("Score",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-118),new Vector2(960,54),"",30,Ink);
			var field=Rect("Basket",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-186,-9),new Vector2(560,560));Plate(field,new Color32(161,120,75,255));
			l.mergeTiles=new Image[36];l.mergeTileLabels=new TMP_Text[36];
			l.mergeSprites=new[]{"Plot","Wheat","Wheat","Carrot","Berry","Stock","Coin"}.Select(k=>ReferenceSprite(k)??ReferenceSprite("Wheat")).ToArray();
			for(int row=0;row<6;row++)for(int col=0;col<6;col++)
			{
				int i=row*6+col;
				var cell=Rect("Cell "+i,field,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2((col-2.5f)*91,(2.5f-row)*91),new Vector2(86,86));
				Plate(cell,new Color32(230,213,177,255),false);
				l.mergeTiles[i]=Illustration(cell,"Crop","Wheat",new Vector2(.5f,.5f),new Vector2(0,5),new Vector2(70,70));
				l.mergeTileLabels[i]=Label("Tier",cell,new Vector2(1,0),new Vector2(1,0),new Vector2(-14,14),new Vector2(28,27),"",19,Ink);
			}
			l.mergeColumns=new Button[6];
			for(int i=0;i<6;i++)l.mergeColumns[i]=UiButton("Drop column "+i,panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-186+(i-2.5f)*91,-326),new Vector2(84,56),"↓",out _);
			l.mergeNext=Label("Next crop",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(312,175),new Vector2(380,85),"",31,Ink);
			Label("How to merge",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(312,38),new Vector2(380,182),"Выберите столбец. Одинаковые соседние культуры объединяются в более крупные. Комбо дают больше очков.",27,Ink);
			l.mergeResult=Label("Merge result",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(312,-117),new Vector2(380,108),"",29,Ink);
			l.mergeRetry=UiButton("New basket",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(312,-245),new Vector2(350,65),"Новая корзина",out _);
			l.mergeBank=UiButton("Bank score",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(312,-325),new Vector2(350,65),"Завершить",out _,new Color32(120,80,48,255));
		}
		private static Sprite LivingFishSprite()
		{
			const string path="Assets/UI/ValleySkin/FishLiving.png";
			if(!File.Exists(path))
			{
				const int w=256,h=144;
				var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
				for(int y=0;y<h;y++)for(int x=0;x<w;x++)
				{
					float px=(x+.5f)/w,py=(y+.5f)/h;
					float body=Mathf.Sqrt(Mathf.Pow((px-.49f)/.32f,2)+Mathf.Pow((py-.50f)/.28f,2));
					bool tail=px>.71f&&px<.95f&&Mathf.Abs(py-.5f)<.10f+(px-.71f)*.82f;
					bool fin=px>.43f&&px<.65f&&py>.68f&&py<.86f-(px-.43f)*.45f;
					Color c=Color.clear;
					if(tail||fin)c=new Color(.30f,.51f,.51f,1);
					if(body<1.035f)c=new Color(.25f,.40f,.38f,Mathf.Clamp01((1.035f-body)*50));
					if(body<.94f)
					{
						c=Color.Lerp(new Color(.96f,.83f,.59f),new Color(.40f,.64f,.53f),Mathf.InverseLerp(.25f,.70f,py));
						float scale=Mathf.Sin(px*90+Mathf.Sin(py*45)*1.5f)*Mathf.Sin(py*60);
						c=Color.Lerp(c,new Color(.89f,.91f,.72f),Mathf.Max(0,scale)*.12f);
					}
					float eye=Vector2.Distance(new Vector2(px,py),new Vector2(.28f,.55f));
					if(eye<.027f)c=new Color(.18f,.18f,.12f);
					if(Vector2.Distance(new Vector2(px,py),new Vector2(.273f,.561f))<.010f)c=Color.white;
					tex.SetPixel(x,y,c);
				}
				tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
			}
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			return ReferenceSprite("FishLiving");
		}
		private static Image LivingBar(Transform panel,string name,Vector2 pos,Color color)
		{
			var track=Rect(name,panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),pos,new Vector2(700,32));Plate(track,new Color32(190,171,135,255),false);
			var fill=Rect("Fill",track,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-8,-8));
			var image=fill.gameObject.AddComponent<Image>();image.sprite=rounded;image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.color=color;image.raycastTarget=false;return image;
		}
		private static void BuildFishingPanel(RectTransform root,ValleyLivingActivities l)
		{
			var panel=Modal("Forest fishing",root,new Vector2(1050,770));l.fishPanel=panel.parent.gameObject;
			Label("Heading",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-53),new Vector2(800,65),"Рыбалка в роще",44,Ink);
			l.fishClose=UiButton("Close fishing",panel,new Vector2(1,1),new Vector2(1,1),new Vector2(-45,-43),new Vector2(64,64),"×",out _,new Color32(120,80,48,255));
			var water=Rect("Pond illustration",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-166),new Vector2(770,145));Plate(water,new Color32(112,171,171,255),false);
			var fish=Illustration(water,"Fish","Wheat",new Vector2(.5f,.5f),Vector2.zero,new Vector2(214,126));fish.sprite=LivingFishSprite();fish.enabled=true;
			l.fishDetails=Label("Fishing statistics",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,104),new Vector2(920,84),"",26,Ink);
			l.fishStatus=Label("Fishing feedback",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,30),new Vector2(920,63),"",30,Ink);
			Label("Tension",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-43),new Vector2(800,34),"Натяжение лески",24,Ink);
			l.fishTension=LivingBar(panel,"Tension track",new Vector2(0,-83),Green);
			Label("Progress",panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-129),new Vector2(800,34),"Подтянуть рыбу",24,Ink);
			l.fishProgress=LivingBar(panel,"Catch track",new Vector2(0,-169),new Color32(87,149,151,255));
			l.fishAction=UiButton("Fishing action",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-184,68),new Vector2(540,74),"Забросить",out l.fishActionLabel);
			l.fishRetry=UiButton("New fishing round",panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(282,68),new Vector2(300,74),"Снова",out _,new Color32(120,80,48,255));
		}
	}
}
