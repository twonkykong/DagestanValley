using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Animals;
using DagestanValley.Core;
using DagestanValley.Farming;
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
		private static void BuildExperience(GameManager game,Camera camera,ValleyHUD hud,RectTransform root,
			RectTransform quest,TMP_Text questLabel,TMP_Text coins,RectTransform notice,
			Button stock,Button orders,Button tasks,Button shop,Button map,RectTransform panel,RectTransform match,RectTransform reaction)
		{
			var exp=root.gameObject.AddComponent<ValleyExperience>();
			exp.game=game;exp.hud=hud;exp.worldCamera=camera;exp.cameraController=camera.GetComponent<ValleyCamera>();
			exp.root=root;exp.questLabel=questLabel;exp.coinLabel=coins;exp.notice=notice;exp.coinTarget=coins.rectTransform;
			exp.stockTarget=(RectTransform)stock.transform;exp.noticeGroup=notice.gameObject.AddComponent<CanvasGroup>();
			exp.noticeGroup.blocksRaycasts=false;exp.noticeGroup.interactable=false;
			exp.resourceSprites=new[]{"Wheat","Carrot","Berry","Egg","Wool","Milk","Cheese","Wood"}.Select(ReferenceSprite).ToArray();
			exp.coinSprite=ReferenceSprite("Coin");exp.checkSprite=ReferenceSprite("Check");exp.plotSprite=ReferenceSprite("Plot");
			var old=game.gameObject.scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="Valley UX World");
			if(old!=null)Object.DestroyImmediate(old);
			var world=new GameObject("Valley UX World").transform;
			var material=FeedbackMaterial();

			// The objective is a compact live chapter card, with a separate quest number and progress.
			quest.sizeDelta=new Vector2(765,110);quest.anchoredPosition=new Vector2(402,-68);
			questLabel.rectTransform.anchoredPosition=new Vector2(62,11);questLabel.rectTransform.sizeDelta=new Vector2(-147,-42);
			questLabel.alignment=TextAlignmentOptions.MidlineLeft;questLabel.fontSizeMax=29;questLabel.fontSizeMin=20;
			exp.questNumber=Label("Quest ID",quest,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(43,-31),new Vector2(80,30),"Q01",20,Ink);
			exp.questNumber.fontStyle=FontStyles.Bold;
			var icon=quest.Find("Tasks illustration") as RectTransform;
			if(icon!=null){icon.anchoredPosition=new Vector2(43,15);icon.sizeDelta=new Vector2(56,56);}
			var track=Rect("Chapter track",quest,new Vector2(0,0),new Vector2(1,0),new Vector2(47,15),new Vector2(-120,10));
			Plate(track,new Color32(173,146,101,255),false);
			var bar=Rect("Chapter fill",track,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			exp.chapterProgress=bar.gameObject.AddComponent<Image>();exp.chapterProgress.sprite=ReferenceSprite("Primary");exp.chapterProgress.type=Image.Type.Filled;
			exp.chapterProgress.fillMethod=Image.FillMethod.Horizontal;exp.chapterProgress.raycastTarget=false;
			exp.chapterLabel=Label("Chapter counter",quest,new Vector2(1,0),new Vector2(1,0),new Vector2(-78,33),new Vector2(145,26),"История 0/16",17,Ink);
			exp.questButton=quest.gameObject.AddComponent<Button>();exp.questButton.targetGraphic=quest.GetComponent<Image>();exp.questButton.targetGraphic.raycastTarget=true;

			exp.markerLayer=Rect("World markers",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			exp.markerLayer.SetAsFirstSibling();
			var list=new List<WorldMarker>();
			var serialized=new SerializedObject(game);
			var plots=serialized.FindProperty("plots");var pens=serialized.FindProperty("pens");var anchors=serialized.FindProperty("zoneAnchors");
			var origins=new Transform[3];for(int i=0;i<3;i++)origins[i]=anchors.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
			for(int i=0;i<plots.arraySize;i++)
			{
				var plot=plots.GetArrayElementAtIndex(i).objectReferenceValue as CropPlot;
				if(plot==null)continue;
				list.Add(Marker(exp,world,material,WorldAction.Plot,plot.Zone,plot.transform,new Vector3(0,1.3f,0),"Plot",new Vector2(1.65f,1.45f),plot,null));
			}
			for(int i=0;i<pens.arraySize;i++)
			{
				var pen=pens.GetArrayElementAtIndex(i).objectReferenceValue as AnimalPen;
				if(pen==null)continue;
				var zone=pen.Id==AnimalId.Sheep?ZoneId.Grove:ZoneId.Yard;
				string key=pen.Id==AnimalId.Chicken?"Chicken":pen.Id==AnimalId.Sheep?"Sheep":"Cow";
				list.Add(Marker(exp,world,material,WorldAction.Animal,zone,pen.transform,new Vector3(0,2.1f,0),key,pen.Id==AnimalId.Chicken?new Vector2(1.7f,1.7f):new Vector2(2.2f,2),null,pen));
			}
			void Site(WorldAction kind,ZoneId zone,Vector3 position,string key,Vector2 size,float height)
			{
				if(origins[(int)zone]==null)return;
				var point=new GameObject(kind+" interaction anchor").transform;
				point.SetParent(world,false);point.position=origins[(int)zone].TransformPoint(position);
				var marker=Marker(exp,world,material,kind,zone,point,new Vector3(0,height,0),key,size,null,null);
				var hitbox=point.gameObject.AddComponent<BoxCollider>();hitbox.center=new Vector3(0,.70f,0);hitbox.size=new Vector3(size.x*2,1.4f,size.y*2);hitbox.enabled=false;
				marker.hitbox=hitbox;list.Add(marker);
			}
			Site(WorldAction.Orders,ZoneId.Yard,new Vector3(-7,0,10.4f),"Tasks",new Vector2(.94f,.6f),2.3f);
			Site(WorldAction.Well,ZoneId.Yard,new Vector3(-1,0,7),"Well",new Vector2(1.7f,1.7f),1.25f);
			Site(WorldAction.CowSite,ZoneId.Yard,new Vector3(12,0,-10.5f),"Cow",new Vector2(2.25f,2.25f),1.35f);
			Site(WorldAction.Workshop,ZoneId.Yard,new Vector3(-12,0,-10.5f),"Workshop",new Vector2(2.2f,2.2f),1.6f);
			Site(WorldAction.SheepSite,ZoneId.Grove,new Vector3(11,0,9.3f),"Sheep",new Vector2(2.2f,2.2f),1.4f);
			Site(WorldAction.Wood,ZoneId.Grove,new Vector3(-12,0,8),"Wood",new Vector2(1.65f,1.35f),1.5f);
			Site(WorldAction.Bridge,ZoneId.Grove,new Vector3(12,0,-10),"Bridge",new Vector2(1.65f,1.5f),2.0f);
			Site(WorldAction.MatchStation,ZoneId.Yard,new Vector3(-10,0,-2.5f),"Carrot",new Vector2(1.65f,1.25f),1.8f);
			Site(WorldAction.Festival,ZoneId.Terraces,new Vector3(10,0,9),"Shop",new Vector2(1.65f,1.65f),1.5f);
			Site(WorldAction.Travel,ZoneId.Yard,new Vector3(0,0,-13),"Map",new Vector2(1.4f,.9f),1.4f);
			Site(WorldAction.Travel,ZoneId.Grove,new Vector3(0,0,-12),"Map",new Vector2(1.4f,.9f),1.4f);
			for(int i=0;i<3;i++)
			{
				var zone=(ZoneId)i;
				Site(WorldAction.DecorStation,zone,new Vector3(-5,0,-12),"Shop",new Vector2(1.05f,.85f),1.65f);
				Site(WorldAction.Forage,zone,new Vector3(-15,0,-4),"Berry",new Vector2(1.0f,.9f),1.15f);
			}
			Site(WorldAction.MergeStation,ZoneId.Yard,new Vector3(7,0,9),"Wheat",new Vector2(1.3f,1.05f),1.65f);
			Site(WorldAction.FishingStation,ZoneId.Grove,new Vector3(-15,0,2),"Berry",new Vector2(1.25f,1.0f),1.65f);
			exp.markers=list.ToArray();

			// Lower central guidance is contextual and outside the navigation touch targets.
			var guide=Rect("Guidance",root,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,85),new Vector2(850,68));
			Plate(guide,new Color32(51,67,35,224),false);
			exp.guideLabel=Label("Next step",guide,Vector2.zero,Vector2.one,new Vector2(-77,0),new Vector2(-156,0),"",23,Cream);
			exp.guideLabel.alignment=TextAlignmentOptions.MidlineLeft;
			exp.guideGroup=guide.gameObject.AddComponent<CanvasGroup>();exp.guideGroup.blocksRaycasts=true;
			exp.focusButton=UiButton("Focus goal",guide,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-88,0),new Vector2(158,49),"К цели",out TMP_Text focus);
			exp.focusLabel=focus;
			exp.centerButton=UiButton("Center camera",root,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-54,-75),new Vector2(82,51),"Домой",out _,new Color32(100,77,43,255));
			exp.zoomIn=UiButton("Zoom in",root,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-54,55),new Vector2(82,51),"+",out _,new Color32(100,77,43,255));
			exp.zoomOut=UiButton("Zoom out",root,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-54,-10),new Vector2(82,51),"-",out _,new Color32(100,77,43,255));
			exp.navigation=new[]{stock,orders,tasks,shop,map};exp.badges=new Image[5];exp.activeIndicators=new Image[5];
			for(int i=0;i<exp.navigation.Length;i++)
			{
				var nav=(RectTransform)exp.navigation[i].transform;
				var selected=Rect("Selected tab",nav,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,4),new Vector2(83,7));
				exp.activeIndicators[i]=Plate(selected,Green,false);exp.activeIndicators[i].enabled=false;
				var badge=Rect("Attention",nav,Vector2.one,Vector2.one,new Vector2(-10,-9),new Vector2(25,25));
				exp.badges[i]=Plate(badge,new Color32(220,143,54,255),false);exp.badges[i].enabled=false;
			}

			// Scene-authored effects: no Instantiate or runtime Canvas construction.
			exp.rewardLayer=Rect("Reward animation layer",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			exp.rewardLayer.SetAsLastSibling();exp.rewards=new RewardView[6];
			for(int i=0;i<exp.rewards.Length;i++)
			{
				var r=Rect("Reward "+i,exp.rewardLayer,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(145,104));
				var group=r.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
				var image=Illustration(r,"Resource","Wheat",new Vector2(.5f,.5f),new Vector2(-22,0),new Vector2(78,78));
				var text=Label("Gain",r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(43,3),new Vector2(90,60),"+1",34,Cream);
				text.fontStyle=FontStyles.Bold;
				var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.14f,.10f,.05f,.85f);shadow.effectDistance=new Vector2(2,-2);
				exp.rewards[i]=new RewardView{rect=r,icon=image,label=text,group=group};r.gameObject.SetActive(false);
			}
			var fade=Rect("Zone fade",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			exp.zoneFade=fade.gameObject.AddComponent<Image>();exp.zoneFade.color=new Color(.10f,.16f,.12f,0);exp.zoneFade.raycastTarget=false;exp.zoneFade.enabled=false;
			foreach(var window in new[]{panel,match,reaction})
			{
				window.gameObject.AddComponent<CanvasGroup>();window.gameObject.AddComponent<ValleyModalMotion>();
				// Clicking the overlay outside the window dismisses it through the same Back path.
				var shade=window.parent.GetComponent<Image>();Color shadeColor=shade.color;shade.enabled=false;
				var backdrop=Rect("Backdrop",window.parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);backdrop.SetAsFirstSibling();
				var backdropImage=backdrop.gameObject.AddComponent<Image>();backdropImage.color=shadeColor;
				var back=backdrop.gameObject.AddComponent<Button>();back.targetGraphic=backdropImage;back.transition=Selectable.Transition.None;
				UnityEditor.Events.UnityEventTools.AddPersistentListener(back.onClick,hud.Back);
				window.parent.SetAsLastSibling();
			}
			// Keep rewards and fade above windows and keep them non-blocking.
			notice.SetAsLastSibling();exp.rewardLayer.SetAsLastSibling();fade.SetAsLastSibling();
			exp.actionIcons=new Image[7];
			for(int i=0;i<7;i++)
			{
				var button=panel.Find("Action "+i);
				if(button!=null){exp.actionIcons[i]=Illustration(button,"Action icon","Wheat",new Vector2(0,.5f),new Vector2(31,0),new Vector2(48,48));exp.actionIcons[i].enabled=false;}
			}
			exp.audioSource=root.gameObject.AddComponent<AudioSource>();exp.audioSource.playOnAwake=false;exp.audioSource.spatialBlend=0;
			exp.clickClip=FeedbackClip("Tap",.095f,650,410,false);exp.successClip=FeedbackClip("Reward",.28f,550,880,true);exp.errorClip=FeedbackClip("Unavailable",.17f,235,150,false);
			foreach(var button in root.GetComponentsInChildren<Button>(true))
			{
				// Full-screen shade is never scaled.
				if(button.name=="Backdrop")continue;
				var motion=button.gameObject.AddComponent<ValleyButtonMotion>();motion.experience=exp;
			}
			SetRefs(hud,new Dictionary<string,Object>{{"experience",exp}});
			for(int i=0;i<origins.Length;i++)if(origins[i]!=null)CreatePollen(world,origins[i].position,material,i);
			report.Add("UX: "+list.Count+" authored world markers, outline rings, quest focus, camera controls, 6 reward views, button/modal motions, 3 SFX.");
		}

		private static WorldMarker Marker(ValleyExperience exp,Transform world,Material material,WorldAction action,ZoneId zone,
			Transform anchor,Vector3 offset,string key,Vector2 half,CropPlot plot,AnimalPen pen)
		{
			var r=Rect(action+" "+anchor.name,exp.markerLayer,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(200,68));
			var bg=r.gameObject.AddComponent<Image>();bg.sprite=ReferenceSprite("Hud");bg.type=Image.Type.Sliced;
			var button=r.gameObject.AddComponent<Button>();button.targetGraphic=bg;
			var icon=Illustration(r,"Marker icon",key,new Vector2(0,.5f),new Vector2(32,3),new Vector2(54,54));
			var text=Label("State",r,Vector2.zero,Vector2.one,new Vector2(25,5),new Vector2(-59,-11),"",24,Ink);
			text.fontStyle=FontStyles.Bold;text.margin=new Vector4(2,2,2,2);text.fontSizeMin=15;
			var track=Rect("Progress",r,new Vector2(0,0),new Vector2(1,0),new Vector2(24,7),new Vector2(-76,7));
			var image=track.gameObject.AddComponent<Image>();image.sprite=ReferenceSprite("Primary");image.type=Image.Type.Filled;
			image.fillMethod=Image.FillMethod.Horizontal;image.fillAmount=0;image.raycastTarget=false;
			var ring=new GameObject("Outline "+anchor.name,typeof(LineRenderer)).transform;
			ring.SetParent(world,false);
			var line=ring.GetComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.sharedMaterial=material;line.alignment=LineAlignment.View;
			line.numCornerVertices=4;line.numCapVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
			line.widthMultiplier=.06f;line.positionCount=4;
			Vector3 p=anchor.position+Vector3.up*.10f;
			line.SetPositions(new[]{p+new Vector3(-half.x,0,-half.y),p+new Vector3(-half.x,0,half.y),p+new Vector3(half.x,0,half.y),p+new Vector3(half.x,0,-half.y)});
			line.enabled=false;r.gameObject.SetActive(false);
			return new WorldMarker{action=action,zone=zone,anchor=anchor,offset=offset,rect=r,button=button,background=bg,icon=icon,label=text,progress=image,outline=line,plot=plot,pen=pen};
		}

		private static void CaptureZoneThumbnails(Camera camera,Transform[] zones)
		{
			// Optional real editor previews; illustration fallback remains available.
			const string dir="Assets/UI/ZonePreviews";Directory.CreateDirectory(dir);
			var oldPosition=camera.transform.position;var oldRotation=camera.transform.rotation;float oldSize=camera.orthographicSize;
			var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
			RenderTexture buffer=null;Texture2D texture=null;
			try
			{
				buffer=RenderTexture.GetTemporary(560,320,24,RenderTextureFormat.ARGB32);
				texture=new Texture2D(560,320,TextureFormat.RGB24,false);
				camera.targetTexture=buffer;camera.orthographicSize=13.5f;
				for(int i=0;i<zones.Length;i++)
				{
					camera.transform.position=zones[i].position+new Vector3(2.2f,16.7f,-19.8f);
					camera.transform.rotation=oldRotation;
					camera.Render();RenderTexture.active=buffer;
					texture.ReadPixels(new Rect(0,0,560,320),0,0);texture.Apply();
					string path=dir+"/"+i+".png";File.WriteAllBytes(path,texture.EncodeToPNG());
					AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
					var importer=AssetImporter.GetAtPath(path) as TextureImporter;
					if(importer!=null){importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();}
				}
				report.Add("Map: three editor-rendered zone previews.");
			}
			catch(Exception ex){report.Add("Map camera previews unavailable, existing illustrated fallback used: "+ex.Message);}
			finally
			{
				camera.targetTexture=oldTarget;camera.orthographicSize=oldSize;camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
				RenderTexture.active=oldActive;if(texture!=null)Object.DestroyImmediate(texture);
				if(buffer!=null)RenderTexture.ReleaseTemporary(buffer);
			}
		}

		private static void DressZoneLandmarks(Transform root,string key)
		{
			var mesh=new DagestanLandscapeMesh(palette.Length,712);
			if(key=="Grove")
			{
				// Visual wood store represents existing CollectWood capacity; no new resource logic.
				Vector3 center=new Vector3(-12,0,8);
				for(int row=0;row<3;row++)for(int col=0;col<4-row;col++)
				{
					float x=center.x+(col-(3-row)*.5f)*.49f,y=.24f+row*.43f;
					Vector3 a = new Vector3(x, y, center.z - 1);
					Vector3 b = new Vector3(x, y, center.z + 1);
					Profile(mesh,new[]{a,b},new[]{new Vector2(.245f,.245f),new Vector2(.245f,.245f)},12,12);
					Profile(mesh,new[]{a-Vector3.forward*.008f,a-Vector3.forward*.016f},new[]{new Vector2(.20f,.20f),new Vector2(.20f,.20f)},27,12);
				}
				foreach(float x in new[]{-13.35f,-10.65f})
					mesh.Stone(new Vector3(x,.66f,8),new Vector3(.15f,1.32f,.22f),0,13,.025f);
				var site=new Vector3(12,0,-10);
				foreach(float x in new[]{-1f,1f})mesh.Stone(site+new Vector3(x,.48f,0),new Vector3(.24f,.96f,.24f),0,12,.025f);
				mesh.Stone(site+new Vector3(0,.83f,0),new Vector3(2.15f,.18f,.18f),0,13,.035f);
				mesh.Stone(site+new Vector3(0,.56f,0),new Vector3(1.7f,.42f,.12f),0,27,.02f);
				// Small harvest-sorting station beside the crossing sign.
				foreach(float x in new[]{-.68f,.68f})
					foreach(float z in new[]{-1.10f,-.45f})
						mesh.Stone(site+new Vector3(x,.43f,z),new Vector3(.13f,.86f,.13f),0,12,.02f);
				mesh.Stone(site+new Vector3(0,.86f,-.77f),new Vector3(1.65f,.14f,1.02f),0,13,.025f);
				mesh.Stone(site+new Vector3(0,.95f,-.77f),new Vector3(1.30f,.045f,.70f),0,30,.01f);
				for(int j=0;j<7;j++)
					mesh.Stone(site+new Vector3(-.54f+j*.18f,.985f,-.77f),new Vector3(.15f,.03f,.42f),0,j==3?5:j==2||j==4?23:27,.015f);
				mesh.Stone(site+new Vector3(.12f,1.025f,-.77f),new Vector3(.065f,.08f,.48f),0,12,.01f);
			}
			else
			{
				// Terraced orchard and planting borders on the far bank.
				for(int i=0;i<5;i++)
				{
					var p=new Vector3(-12+i*3.2f,0,10.7f);
					mesh.Wall(p+new Vector3(-1.3f,0,-1),p+new Vector3(1.3f,0,-1),-.05f,.28f,.30f,0);
					for(int j=0;j<4;j++)
					{
						var stem=p+new Vector3(-.84f+j*.56f,.03f,0);
						Branch(mesh,stem,stem+Vector3.up*.8f,.04f,.014f,12);
						Crown(mesh,stem+Vector3.up*.74f,new Vector3(.36f,.25f,.31f),5);
						for(int k=0;k<4;k++)Crown(mesh,stem+new Vector3(Mathf.Cos(k*1.6f)*.22f,.69f,Mathf.Sin(k*1.6f)*.20f),new Vector3(.075f,.075f,.075f),17);
					}
				}
			}
			mesh.Save(key+" functional landmarks",root,ArtRoot+"/"+key+"Landmarks.asset",palette);
		}

		private static Material FeedbackMaterial()
		{
			string path="Assets/Materials/ValleyFeedback.mat";
			var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
			if(mat==null)
			{
				var shader=Shader.Find("DagestanValley/Feedback");
				if(shader==null)throw new InvalidOperationException("Valley feedback shader not imported.");
				mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);
			}
			return mat;
		}

		private static void CreatePollen(Transform root,Vector3 center,Material mat,int seed)
		{
			var obj=new GameObject("Meadow pollen "+seed,typeof(ParticleSystem));
			obj.transform.SetParent(root,false);obj.transform.position=center+new Vector3(0,1.8f,0);
			var ps=obj.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
			var main=ps.main;main.loop=true;main.playOnAwake=true;main.duration=8;main.startLifetime=new ParticleSystem.MinMaxCurve(3,6);
			main.startSpeed=new ParticleSystem.MinMaxCurve(.025f,.13f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.055f);
			main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.92f,.65f,.38f),new Color(.92f,1,.75f,.66f));
			main.maxParticles=55;main.simulationSpace=ParticleSystemSimulationSpace.World;main.cullingMode=ParticleSystemCullingMode.Pause;
			var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(31,2.5f,25);
			var emission=ps.emission;emission.rateOverTime=7;
			var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(.12f,.25f);velocity.y=new ParticleSystem.MinMaxCurve(.025f,.12f);velocity.z=new ParticleSystem.MinMaxCurve(-.12f,.12f);
			var color=ps.colorOverLifetime;color.enabled=true;
			var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.25f),new GradientAlphaKey(.8f,.7f),new GradientAlphaKey(0,1)});
			color.color=new ParticleSystem.MinMaxGradient(gradient);
			var renderer=obj.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
			renderer.renderMode=ParticleSystemRenderMode.Billboard;
		}

		private static AudioClip FeedbackClip(string key,float seconds,float start,float end,bool chord)
		{
			const string dir="Assets/Audio/UI";Directory.CreateDirectory(dir);
			string path=dir+"/"+key+".wav";
			if(!File.Exists(path))
			{
				const int rate=22050;int count=Mathf.RoundToInt(rate*seconds);
				using(var file=File.Create(path))using(var w=new BinaryWriter(file))
				{
					w.Write(new[]{'R','I','F','F'});w.Write(36+count*2);w.Write(new[]{'W','A','V','E'});
					w.Write(new[]{'f','m','t',' '});w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
					w.Write(new[]{'d','a','t','a'});w.Write(count*2);
					double phase=0;
					for(int i=0;i<count;i++)
					{
						float t=i/(float)count;double frequency=Mathf.Lerp(start,end,t);
						phase+=2*Math.PI*frequency/rate;
						double wave=Math.Sin(phase)*.72+Math.Sin(phase*2)*.12+(chord?Math.Sin(phase*1.5)*.24:0);
						float envelope=Mathf.Clamp01(t/.04f)*Mathf.Pow(1-t,2);
						w.Write((short)(Mathf.Clamp((float)wave*envelope*.34f,-1,1)*32767));
					}
				}
			}
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
		}
	}
}
