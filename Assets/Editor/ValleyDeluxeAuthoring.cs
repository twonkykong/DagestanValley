using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Core;
using DagestanValley.Data;
using DagestanValley.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private static Font TryRoundedFont()
		{
			const string dir="Assets/Fonts";
			const string file=dir+"/Nunito.ttf";
			Directory.CreateDirectory(dir);
			try
			{
				if(!File.Exists(file))
				{
					byte[] fontBytes=DownloadFontResource("https://raw.githubusercontent.com/google/fonts/main/ofl/nunito/Nunito%5Bwght%5D.ttf");
					byte[] license=DownloadFontResource("https://raw.githubusercontent.com/google/fonts/main/ofl/nunito/OFL.txt");
					if(fontBytes.Length<10000||license.Length<500)throw new IOException("Invalid font or license response.");
					File.WriteAllBytes(dir+"/Nunito-OFL.txt",license);File.WriteAllBytes(file,fontBytes);
				}
				AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
				var fontFile=AssetDatabase.LoadAssetAtPath<Font>(file);
				if(fontFile!=null&&fontFile.HasCharacter('ё')&&fontFile.HasCharacter('Я'))return fontFile;
			}
			catch(Exception ex){report.Add("Nunito unavailable, retaining Cyrillic fallback: "+ex.Message);}
			return null;
		}
		private static byte[] DownloadFontResource(string url)
		{
			var request=System.Net.WebRequest.CreateHttp(url);request.Timeout=7500;request.ReadWriteTimeout=7500;
			using(var response=request.GetResponse())using(var stream=response.GetResponseStream())using(var output=new MemoryStream())
			{stream.CopyTo(output);return output.ToArray();}
		}
		private static Sprite SliderThumb()
		{
			const string path="Assets/UI/SliderThumbDeluxe.png";
			if(!File.Exists(path))
			{
				var tex=new Texture2D(96,96,TextureFormat.RGBA32,false);
				for(int y=0;y<96;y++)for(int x=0;x<96;x++)
				{
					float d=new Vector2(x-47.5f,y-47.5f).magnitude;
					float a=Mathf.Clamp01(43.5f-d);
					Color c=d>39?new Color(.51f,.35f,.19f):Color.Lerp(new Color(.82f,.62f,.35f),new Color(1,.96f,.80f),y/95f);
					if(d<29)c=Color.Lerp(c,new Color(.99f,.96f,.87f),.30f);
					c.a=a;tex.SetPixel(x,y,c);
				}
				tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
			}
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			var importer=AssetImporter.GetAtPath(path) as TextureImporter;
			if(importer!=null){importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();}
			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}
		private static void BuildDeluxePresentation(GameManager game,ValleyHUD hud,RectTransform root)
		{
			var audio=AuthorSoundscape(root.gameObject,game,hud,false);
			var exp=root.GetComponent<ValleyExperience>();if(exp!=null)BuildWorldFeedback(exp,root);
			var result=Modal("Challenge results",root,new Vector2(760,600));
			var view=result.parent.gameObject.AddComponent<ValleyMiniResult>();view.card=result;
			view.title=Label("Result heading",result,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-172),new Vector2(-55,74),"Отличная работа!",42,Ink);view.title.fontStyle=FontStyles.Bold;
			view.description=Label("Reward",result,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-264),new Vector2(-78,90),"",31,Ink);
			view.score=Label("Score",result,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-338),new Vector2(-65,58),"",27,Ink);
			view.stars=new Image[3];
			for(int i=0;i<3;i++)view.stars[i]=Illustration(result,"Medal "+i,"Coin",new Vector2(.5f,1),new Vector2((i-1)*110,-85),new Vector2(i==1?100:80,i==1?100:80));
			view.next=UiButton("Continue",result,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,120),new Vector2(520,70),"Продолжить",out view.buttonLabel);
			view.exit=UiButton("Exit challenge",result,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,40),new Vector2(420,58),"В хозяйство",out _,new Color32(120,80,48,255));
			result.parent.gameObject.SetActive(false);
			SetRefs(hud,new Dictionary<string,Object>{{"resultView",view},{"soundscape",audio}});
			report.Add("Deluxe UI: authored mini-game results, medals, replay/continue, 6 musical themes and separate ambience.");
		}
		private static AudioSource Source(GameObject target,bool loop)
		{
			var source=target.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;source.ignoreListenerPause=true;source.volume=0;
			return source;
		}
		private static ValleySoundscape AuthorSoundscape(GameObject target,GameManager game,ValleyHUD hud,bool menu)
		{
			foreach(string dir in new[]{"Assets/Audio/Deluxe/Music","Assets/Audio/Deluxe/Ambience","Assets/Audio/Deluxe/Effects"})Directory.CreateDirectory(dir);
			AssetDatabase.Refresh();
			var audio=target.AddComponent<ValleySoundscape>();audio.game=game;audio.hud=hud;audio.menu=menu;
			audio.musicA=Source(target,true);audio.musicB=Source(target,true);audio.ambientA=Source(target,true);audio.ambientB=Source(target,true);
			audio.fx=Source(target,false);audio.fx.volume=1;
			audio.tracks=Enumerable.Range(0,6).Select(i=>ScoreClip(i)).ToArray();
			audio.ambiences=Enumerable.Range(0,3).Select(i=>NatureClip(i)).ToArray();
			audio.effectNames=new[]{"Tap","Hover","Open","Close","Select","Swap","Match","Combo","Miss","Hit","Perfect","Victory","Defeat","Plant","Harvest","Feed","Collect","Wood","Craft","Cheese","Build","Order","Quest","Level","Travel","Bird","Rustle","Stream","Chicken","Sheep","Cow","Coin","Upgrade","Ready","Water","Page","Error","Reward","Confirm","Wind"};
			audio.effects=audio.effectNames.Select((name,i)=>FoleyClip(name,i)).ToArray();
			return audio;
		}
		private static AudioClip ScoreClip(int theme)
		{
			string[] names={"Menu","Courtyard","Grove","Terraces","Challenge","Festival"};
			int[] bpm={84,90,78,86,110,102};
			float beat=60f/bpm[theme];int bars=16;float seconds=bars*4*beat;
			string path="Assets/Audio/Deluxe/Music/"+names[theme]+".wav";
			if(!File.Exists(path))
			{
				const int rate=22050;var samples=new float[Mathf.RoundToInt(seconds*rate)];
				int[] scale={0,2,3,5,7,9,10,12};int[] chords={0,3,4,0,0,5,3,4,0,3,4,5,3,4,0,0};
				int[] melody={0,2,4,3,2,1,0,2,4,5,4,2,3,2,1,0};
				int tonic=57+new[]{0,2,-2,5,0,2}[theme];
				for(int bar=0;bar<bars;bar++)
				{
					int root=chords[bar];float at=bar*4*beat;
					for(int k=0;k<8;k++)
					{
						int degree=(root+new[]{0,2,4,2,0,2,4,2}[k])%7;
						Tone(samples,rate,at+k*beat*.5f,beat*.68f,tonic+scale[degree]-12,.090f,0);
					}
					Tone(samples,rate,at,beat*1.8f,tonic+scale[root]-24,.105f,0);
					Tone(samples,rate,at+2*beat,beat*1.8f,tonic+scale[(root+4)%7]-24,.078f,0);
					if(bar%4!=3||theme==4||theme==5)
					{
						for(int k=0;k<4;k++)
						{
							int d=(melody[(bar*3+k+theme*2)%melody.Length]+root)%8;
							if(k==3&&bar%2==1)continue;
							Tone(samples,rate,at+k*beat+(k%2==1?.11f*beat:0),beat*(k==0?.93f:.75f),tonic+scale[d],theme==2?.10f:.13f,1);
						}
					}
					for(int k=0;k<4;k++)if(theme==4||theme==5||k==0||k==2)Perc(samples,rate,at+k*beat,k%2==0?.043f:.021f,theme*41+bar*7+k);
				}
				WriteWave(path,samples,rate,true);
			}
			return ImportAudio(path,true);
		}
		private static void Tone(float[] samples,int rate,float start,float length,int midi,float volume,int voice)
		{
			int offset=Mathf.RoundToInt(start*rate),count=Mathf.RoundToInt(length*rate);
			double frequency=440*Math.Pow(2,(midi-69)/12.0);
			for(int i=0;i<count&&offset+i<samples.Length;i++)
			{
				double t=i/(double)rate,phase=2*Math.PI*frequency*t;
				double envelope=voice==0?Math.Min(1,t/.008)*Math.Exp(-t*5.2):Math.Min(1,t/.055)*Math.Min(1,(length-t)/.11)*(.88+.12*Math.Sin(t*28));
				double wave=voice==0?Math.Sin(phase)+.28*Math.Sin(phase*2)+.13*Math.Sin(phase*3):Math.Sin(phase+.12*Math.Sin(t*30))+.19*Math.Sin(phase*2);
				samples[offset+i]+=(float)(wave*Math.Max(0,envelope)*volume);
			}
		}
		private static void Perc(float[] samples,int rate,float start,float volume,int seed)
		{
			var random=new System.Random(seed);int offset=Mathf.RoundToInt(start*rate);
			for(int i=0;i<rate*.12f&&offset+i<samples.Length;i++)
			{
				double t=i/(double)rate;double wave=Math.Sin(2*Math.PI*(115*t-180*t*t))*.65+(random.NextDouble()*2-1)*.35;
				samples[offset+i]+=(float)(wave*Math.Exp(-t*37)*volume);
			}
		}
		private static AudioClip NatureClip(int zone)
		{
			string path="Assets/Audio/Deluxe/Ambience/"+new[]{"YardWind","GroveLeaves","TerraceWater"}[zone]+".wav";
			if(!File.Exists(path))
			{
				const int rate=22050;const int seconds=18;var samples=new float[rate*seconds];var random=new System.Random(140+zone);
				double low=0,mid=0;
				for(int i=0;i<samples.Length;i++)
				{
					double t=i/(double)rate,white=random.NextDouble()*2-1;low=low*.996+white*.004;mid=mid*.91+white*.09;
					double swell=.72+.20*Math.Sin(t*2*Math.PI/6)+.08*Math.Sin(t*2*Math.PI/3);
					samples[i]=(float)((low*2.7+mid*(zone==2?.55:.22))*swell*.26);
				}
				WriteWave(path,samples,rate,true);
			}
			return ImportAudio(path,true);
		}
		private static AudioClip FoleyClip(string name,int seed)
		{
			string path="Assets/Audio/Deluxe/Effects/"+name+".wav";
			if(!File.Exists(path))
			{
				const int rate=22050;bool musical=new[]{"Match","Combo","Perfect","Victory","Defeat","Quest","Level","Order","Coin","Reward","Upgrade","Ready"}.Contains(name);
				bool natural=new[]{"Plant","Harvest","Feed","Wood","Craft","Build","Rustle","Stream","Water","Wind"}.Contains(name);
				bool creature=new[]{"Bird","Chicken","Sheep","Cow"}.Contains(name);
				float seconds=musical?.58f+(seed%4)*.16f:natural?.32f+(seed%4)*.11f:creature?.65f:.12f+(seed%4)*.055f;
				var samples=new float[Mathf.RoundToInt(rate*seconds)];var random=new System.Random(seed+810);double phase=0,low=0;
				for(int i=0;i<samples.Length;i++)
				{
					double t=i/(double)rate,u=t/seconds;double noise=random.NextDouble()*2-1;low=low*.78+noise*.22;
					double freq=creature?(name=="Cow"?110:name=="Sheep"?220:820)*(1+.18*Math.Sin(t*17)):name=="Miss"||name=="Error"?230-100*u:420+seed%9*43-135*u;
					phase+=2*Math.PI*freq/rate;
					double envelope=Math.Min(1,u/.045)*Math.Pow(1-u,1.8);
					double wave=natural?low*.9+Math.Sin(phase*.24)*.16:creature?Math.Sin(phase)*.55+.28*Math.Sin(phase*2)+low*.10:Math.Sin(phase)*.55+.18*Math.Sin(phase*2)+noise*.065;
					samples[i]=(float)(wave*envelope*(musical?.11f:.34f));
				}
				if(musical)
				{
					int root=64+seed%5;int[] notes=name=="Defeat"?new[]{7,3,0}:new[]{0,4,7,12};
					for(int k=0;k<notes.Length;k++)Tone(samples,rate,k*seconds/notes.Length,seconds*.45f,root+notes[k],.17f,0);
				}
				WriteWave(path,samples,rate,false);
			}
			return ImportAudio(path,false);
		}
		private static void WriteWave(string path,float[] samples,int rate,bool loop)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			int edge=Mathf.Min(samples.Length/8,loop?rate/9:rate/100);
			using(var stream=File.Create(path))using(var w=new BinaryWriter(stream))
			{
				w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+samples.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
				w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(samples.Length*2);
				for(int i=0;i<samples.Length;i++){float gain=Mathf.Clamp01(Mathf.Min(i,samples.Length-1-i)/(float)Mathf.Max(1,edge));w.Write((short)(Mathf.Clamp(samples[i]*gain,-.94f,.94f)*32767));}
			}
		}
		private static AudioClip ImportAudio(string path,bool streaming)
		{
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			var importer=AssetImporter.GetAtPath(path) as AudioImporter;
			if(importer!=null)
			{
				var setting=importer.defaultSampleSettings;setting.loadType=streaming?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
				setting.compressionFormat=streaming?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;setting.quality=.65f;importer.defaultSampleSettings=setting;
				importer.forceToMono=true;importer.SaveAndReimport();
			}
			return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
		}
		private static void BuildSeparateMenu(Scene farm,Transform art,Camera farmCamera)
		{
			var sun=RenderSettings.sun;var sky=RenderSettings.skybox;var ambientSky=RenderSettings.ambientSkyColor;var ambientEquator=RenderSettings.ambientEquatorColor;var ambientGround=RenderSettings.ambientGroundColor;
			var fogColor=RenderSettings.fogColor;float fogStart=RenderSettings.fogStartDistance,fogEnd=RenderSettings.fogEndDistance;
			var menu=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
			try
			{
				SceneManager.SetActiveScene(menu);
				RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=ambientSky;RenderSettings.ambientEquatorColor=ambientEquator;RenderSettings.ambientGroundColor=ambientGround;
				RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=fogColor;RenderSettings.fogStartDistance=fogStart;RenderSettings.fogEndDistance=fogEnd;
				var environment=Object.Instantiate(art.gameObject);environment.name="Scenic mountain farm";environment.transform.position=Vector3.zero;
				SceneManager.MoveGameObjectToScene(environment,menu);
				foreach(var component in environment.GetComponentsInChildren<MonoBehaviour>(true))if(!(component is ValleyFoliageMotion))Object.DestroyImmediate(component);
				foreach(var collider in environment.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
				var light=new GameObject("Menu sunlight").AddComponent<Light>();light.type=LightType.Directional;light.color=sun!=null?sun.color:new Color(1,.95f,.84f);light.intensity=sun!=null?sun.intensity:1.55f;light.transform.rotation=Quaternion.Euler(43,-38,0);light.shadows=LightShadows.Soft;RenderSettings.sun=light;
				var cam=new GameObject("Scenic camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();cam.CopyFrom(farmCamera);cam.tag="MainCamera";
				cam.transform.position=new Vector3(3.2f,15.2f,-19f);cam.transform.LookAt(new Vector3(-3.2f,1,3.8f));cam.orthographicSize=11.4f;cam.clearFlags=CameraClearFlags.Skybox;
				var data=cam.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.renderShadows=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
				var volume=new GameObject("Menu grading").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/ValleyColor.asset");
				var host=new GameObject("Main Menu Controller");var controller=host.AddComponent<ValleyMainMenu>();controller.saves=host.AddComponent<SaveService>();controller.scenicCamera=cam;
				var originalSave=farm.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<SaveService>(true)).FirstOrDefault();
				if(originalSave!=null)EditorUtility.CopySerialized(originalSave,controller.saves);
				controller.audio=AuthorSoundscape(host,null,null,true);
				new GameObject("Event System",typeof(EventSystem),typeof(StandaloneInputModule));
				var canvasObject=new GameObject("Main Menu Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
				var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
				var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
				var root=Rect("Safe Area",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);controller.safeArea=root;
				var shade=Rect("Title shade",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
				var shadeImage=shade.gameObject.AddComponent<Image>();shadeImage.color=new Color(.13f,.20f,.12f,.22f);shadeImage.raycastTarget=false;
				var main=Rect("Menu panel",root,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(395,0),new Vector2(720,890));Plate(main,new Color32(255,244,218,255),false);
				controller.main=main.gameObject;
				Illustration(main,"Emblem","Wheat",new Vector2(.5f,1),new Vector2(0,-94),new Vector2(126,126));
				var title=Label("Game title",main,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-224),new Vector2(-55,140),"Дагестанская\nдолина",58,Ink);title.fontStyle=FontStyles.Bold;
				controller.summary=Label("Save summary",main,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-310),new Vector2(-55,60),"",24,Ink);
				Button MenuButton(string id,string label,int n)=>UiButton(id,main,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-390-n*86),new Vector2(535,72),label,out _);
				controller.resume=MenuButton("Continue","Продолжить",0);controller.start=MenuButton("New","Новая игра",1);controller.settings=MenuButton("Settings","Настройки",2);controller.about=MenuButton("Credits","Об игре",3);controller.quit=MenuButton("Quit","Выход",4);
				var confirm=Modal("New farm confirmation",root,new Vector2(800,390));controller.confirmation=confirm.parent.gameObject;
				Label("Confirm",confirm,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-92),new Vector2(-70,118),"Начать заново?\nТекущий прогресс будет удалён.",34,Ink);
				controller.confirm=UiButton("Start again",confirm,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(170,62),new Vector2(300,66),"Новая игра",out _);
				controller.cancel=UiButton("Cancel",confirm,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-170,62),new Vector2(300,66),"Отмена",out _,new Color32(120,80,48,255));
				var options=Modal("Menu settings",root,new Vector2(1060,670));controller.options=options.parent.gameObject;
				Label("Heading",options,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-55),new Vector2(-50,70),"Настройки",42,Ink);
				Slider MenuSlider(string name,float y,out TMP_Text amount)
				{
					Label(name,options,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-310,y),new Vector2(230,52),name,27,Ink);
					amount=Label(name+" percent",options,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(355,y),new Vector2(115,52),"",25,Ink);
					return SettingSlider(options,new Vector2(52,y));
				}
				controller.music=MenuSlider("Музыка",180,out controller.musicValue);controller.sound=MenuSlider("Звуки",100,out controller.soundValue);controller.ambience=MenuSlider("Природа",20,out controller.ambienceValue);
				Label("Quality label",options,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-310,-65),new Vector2(230,52),"Качество",27,Ink);
				controller.quality=UiButton("Quality",options,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(52,-65),new Vector2(420,60),"",out controller.qualityValue);
				controller.back=UiButton("Back",options,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-185,50),new Vector2(330,68),"Назад",out _,new Color32(120,80,48,255));
				controller.apply=UiButton("Apply",options,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(185,50),new Vector2(330,68),"Применить",out _);
				var credits=Modal("About",root,new Vector2(820,460));controller.credits=credits.parent.gameObject;
				Label("About game",credits,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-158),new Vector2(-85,240),"Дагестанская долина\nУютная история о горном хозяйстве.\nДипломный проект · Unity",33,Ink);
				var creditsBack=UiButton("Back",credits,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,60),new Vector2(390,65),"В меню",out _);
				UnityEditor.Events.UnityEventTools.AddObjectPersistentListener(creditsBack.onClick,controller.Show,controller.main);
				var load=Modal("Loading",root,new Vector2(880,300));controller.loading=load.parent.gameObject;
				controller.loadingText=Label("Loading status",load,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,65),new Vector2(780,75),"Подготовка долины",35,Ink);
				var track=Rect("Loading track",load,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-45),new Vector2(700,28));Plate(track,new Color32(185,161,120,255),false);
				var fill=Rect("Fill",track,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);controller.loadingFill=fill.gameObject.AddComponent<Image>();controller.loadingFill.sprite=rounded;controller.loadingFill.type=Image.Type.Filled;controller.loadingFill.fillMethod=Image.FillMethod.Horizontal;controller.loadingFill.color=new Color32(109,158,66,255);
				foreach(var p in new[]{controller.confirmation,controller.options,controller.credits,controller.loading})p.SetActive(false);
				foreach(var b in root.GetComponentsInChildren<Button>(true))b.gameObject.AddComponent<ValleyButtonMotion>();
				EditorSceneManager.MarkSceneDirty(menu);
				if(!EditorSceneManager.SaveScene(menu,"Assets/Scenes/MainMenu.unity"))throw new IOException("MainMenu scene could not be saved.");
				var scenes=new List<EditorBuildSettingsScene>{new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",true),new EditorBuildSettingsScene(ScenePath,true)};
				scenes.AddRange(EditorBuildSettings.scenes.Where(x=>x.path!="Assets/Scenes/MainMenu.unity"&&x.path!=ScenePath));EditorBuildSettings.scenes=scenes.ToArray();
				report.Add("MainMenu scene saved separately, first in Build Settings; FarmWorld second.");
			}
			finally{SceneManager.SetActiveScene(farm);EditorSceneManager.CloseScene(menu,true);}
		}
		private static void BuildWorldFeedback(ValleyExperience exp,RectTransform root)
		{
			var materialPath="Assets/Materials/ValleySilhouette.mat";
			var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
			var shader=Shader.Find("DagestanValley/Silhouette");
			if(material==null&&shader!=null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}
			if(material!=null)
			{
				foreach(var marker in exp.markers)
				{
					if(marker.plot==null&&marker.pen==null)continue;
					foreach(var old in marker.anchor.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Valley silhouette").ToArray())Object.DestroyImmediate(old.gameObject);
					var list=new List<MeshRenderer>();
					foreach(var filter in marker.anchor.GetComponentsInChildren<MeshFilter>(true))
					{
						var source=filter.GetComponent<MeshRenderer>();if(source==null||!source.enabled||filter.sharedMesh==null||!filter.gameObject.activeInHierarchy)continue;
						if(filter.name.IndexOf("marker",StringComparison.OrdinalIgnoreCase)>=0||filter.name.IndexOf("outline",StringComparison.OrdinalIgnoreCase)>=0)continue;
						var obj=new GameObject("Valley silhouette",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(filter.transform,false);obj.layer=filter.gameObject.layer;
						obj.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
						var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterials=Enumerable.Repeat(material,filter.sharedMesh.subMeshCount).ToArray();
						renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;list.Add(renderer);
						if(list.Count>=14)break;
					}
					marker.silhouettes=list.ToArray();
				}
			}
			var world=GameObject.Find("Valley UX World");if(world!=null)
			{
				var obj=new GameObject("Harvest and planting particles",typeof(ParticleSystem));obj.transform.SetParent(world.transform,false);
				var ps=obj.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
				var main=ps.main;main.loop=false;main.playOnAwake=false;main.duration=.7f;main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.7f);
				main.startSpeed=new ParticleSystem.MinMaxCurve(.9f,2.4f);main.startSize=new ParticleSystem.MinMaxCurve(.055f,.13f);
				main.startColor=new ParticleSystem.MinMaxGradient(new Color(.96f,.86f,.32f,.92f),new Color(.49f,.81f,.25f,.94f));main.maxParticles=64;main.gravityModifier=.45f;main.simulationSpace=ParticleSystemSimulationSpace.World;
				var emission=ps.emission;emission.enabled=false;
				var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.26f;
				var renderer=obj.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=FeedbackMaterial();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.renderMode=ParticleSystemRenderMode.Billboard;
				exp.actionBurst=ps;
			}
			var banner=Rect("Farm level announcement",root,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-153),new Vector2(560,86));
			Plate(banner,new Color32(252,229,169,255),false);
			Illustration(banner,"Level icon","Wheat",new Vector2(0,.5f),new Vector2(48,0),new Vector2(65,65));
			exp.levelBannerText=Label("Level",banner,Vector2.zero,Vector2.one,new Vector2(40,0),new Vector2(-105,0),"Уровень хозяйства",32,Ink);
			exp.levelBannerText.fontStyle=FontStyles.Bold;exp.levelBanner=banner.gameObject.AddComponent<CanvasGroup>();exp.levelBanner.alpha=0;exp.levelBanner.blocksRaycasts=false;exp.levelBanner.interactable=false;
		}

		private static void DressBiome(Transform root,string key)
		{
			bool grove=key=="Grove";
			var detail=new DagestanLandscapeMesh(palette.Length,grove?834:835);
			// Rear timber fence follows the actual terrain, rather than a fixed floating height.
			for(int i=0;i<18;i++)
			{
				float x=-16.6f+i*1.95f,z=12.8f;
				float y=GroundSample(key,x,z);
				detail.Stone(new Vector3(x,y+.51f,z),new Vector3(.21f,1.18f,.22f),0,12,.035f);
				if(i<17)foreach(float dy in new[]{.31f,.70f})
				{
					float y2=GroundSample(key,x+1.95f,z);
					detail.Stone(new Vector3(x+.975f,(y+y2)*.5f+dy,z),new Vector3(1.95f,.14f,.15f),0,13,.025f);
				}
			}
			if(grove)
			{
				// Evergreen forest edge, distinct from the courtyard's rounded orchard trees.
				for(int i=0;i<19;i++)
				{
					float x=i<10?-20+detail.Range(-1.5f,1.5f):18+detail.Range(-.9f,2.0f);
					float z=-11+(i%10)*2.65f+detail.Range(-.6f,.6f);
					var p=new Vector3(x,GroundSample(key,x,z)-.06f,z);float h=detail.Range(3.2f,5.3f);
					Branch(detail,p,p+Vector3.up*h,.15f,.035f,12);
					for(int tier=0;tier<3;tier++)
					{
						float y=h*(.34f+tier*.19f),radius=h*(.28f-tier*.065f);
						for(int s=0;s<11;s++)
						{
							float a=s*2*Mathf.PI/11,b=(s+1)*2*Mathf.PI/11;
							var v1=p+new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);
							var v2=p+new Vector3(Mathf.Cos(b)*radius,y,Mathf.Sin(b)*radius);
							detail.Triangle(v1,p+Vector3.up*(y+h*.38f),v2,tier==0?7:tier==1?25:5);
							detail.Triangle(p+Vector3.up*(y-.055f),v1,v2,7);
						}
					}
				}
				for(int i=0;i<32;i++)
				{
					float x=detail.Range(-16,-10),z=detail.Range(-6,4);float y=GroundSample(key,x,z);
					if(i%4==0)detail.Stone(new Vector3(x,y+.10f,z),new Vector3(.55f,.34f,.45f),i*27,9,.12f);
					else{var p=new Vector3(x,y,z);Branch(detail,p,p+Vector3.up*.25f,.019f,.009f,12);Crown(detail,p+Vector3.up*.27f,new Vector3(.12f,.09f,.12f),26);}
				}
				// A shallow peripheral stream and small footbridge, not a blocking gameplay gate.
				var water=new DagestanLandscapeMesh(palette.Length,836);
				for(int i=0;i<36;i++)
				{
					float z=-11+i*.66f,z2=z+.66f,x=-15.2f+.62f*Mathf.Sin(z*.5f),x2=-15.2f+.62f*Mathf.Sin(z2*.5f);
					Vector3 a=new Vector3(x-.62f,GroundSample(key,x-.62f,z)+.07f,z);
					Vector3 b=new Vector3(x+.62f,GroundSample(key,x+.62f,z)+.07f,z);
					Vector3 c=new Vector3(x2+.62f,GroundSample(key,x2+.62f,z2)+.07f,z2);
					Vector3 d=new Vector3(x2-.62f,GroundSample(key,x2-.62f,z2)+.07f,z2);
					water.Triangle(a,d,c,16);water.Triangle(a,c,b,16);
					if(i%4==0)foreach(float side in new[]{-1f,1f})detail.Stone(new Vector3(x+side*.82f,GroundSample(key,x+side*.82f,z)+.06f,z),new Vector3(.42f,.21f,.54f),i*11,9,.1f);
				}
				var bridge=new Vector3(-15.2f,.15f,-7.8f);
				for(int i=0;i<8;i++)detail.Stone(bridge+new Vector3(-1.05f+i*.30f,.12f,0),new Vector3(.31f,.18f,1.14f),0,13,.025f);
				AnimateWater(water.Save("Woodland brook",root,ArtRoot+"/GroveBrook.asset",palette));
			}
			else
			{
				// Sculpted raised orchard beds, actual retaining masonry and stairways.
				for(int row=0;row<3;row++)
				{
					float z=15.1f+row*2.35f;
					for(int i=0;i<5;i++)
					{
						float x=-10+i*3.4f;float y=GroundSample(key,x,z);
						float top=y+.48f+row*.16f;
						detail.Stone(new Vector3(x,(top+y-.5f)*.5f,z),new Vector3(3.2f,top-y+.5f,1.95f),0,1,.05f);
						detail.Stone(new Vector3(x,top+.035f,z),new Vector3(3.0f,.12f,1.72f),0,5,.035f);
						var p=new Vector3(x,top,z);float h=detail.Range(1.25f,1.9f);
						Branch(detail,p,p+Vector3.up*h,.10f,.028f,12);
						for(int k=0;k<7;k++)
						{
							float angle=k*2*Mathf.PI/7;var tip=p+new Vector3(Mathf.Cos(angle)*.42f,h+detail.Range(-.20f,.25f),Mathf.Sin(angle)*.42f);
							Branch(detail,p+Vector3.up*h*.55f,tip,.045f,.017f,12);
							Crown(detail,tip,new Vector3(.48f,.39f,.46f),k%3==0?28:25);
							Crown(detail,tip+Vector3.up*.20f,new Vector3(.19f,.17f,.19f),k%2==0?23:29);
						}
					}
				}
				for(int i=0;i<9;i++)
				{
					float z=14.1f+i*.48f,x=9.8f,y=GroundSample(key,x,z)+.1f+i*.04f;
					detail.Stone(new Vector3(x,y,z),new Vector3(1.55f,.23f,.58f),0,29,.035f);
				}
				// Flowers and a scenic cascade at the distant edge.
				var cascade=new DagestanLandscapeMesh(palette.Length,837);
				for(int i=0;i<16;i++)
				{
					float z=15.6f+i*.65f,x=15.6f+.24f*Mathf.Sin(i*.6f);
					float y=GroundSample(key,x,z)+.16f;
					detail.Stone(new Vector3(x-1.05f,y+.24f,z),new Vector3(.85f,.85f,.94f),i*15,9,.16f);
					detail.Stone(new Vector3(x+1.05f,y+.18f,z),new Vector3(.75f,.72f,.88f),i*9,8,.13f);
					float z2=z+.65f,y2=GroundSample(key,x,z2)+.16f;
					cascade.Triangle(new Vector3(x-.66f,y,z),new Vector3(x-.66f,y2,z2),new Vector3(x+.66f,y2,z2),16);
					cascade.Triangle(new Vector3(x-.66f,y,z),new Vector3(x+.66f,y2,z2),new Vector3(x+.66f,y,z),16);
				}
				AnimateWater(cascade.Save("Orchard cascade",root,ArtRoot+"/TerraceCascade.asset",palette));
				for(int i=0;i<32;i++)
				{
					float x=detail.Range(-16,-10),z=detail.Range(-12,10);
					var p=new Vector3(x,GroundSample(key,x,z),z);
					Branch(detail,p,p+Vector3.up*.25f,.009f,.004f,5);Crown(detail,p+Vector3.up*.26f,new Vector3(.11f,.06f,.11f),i%2==0?28:23);
				}
			}
			detail.Save(key+" rear fence and distinct landscape",root,ArtRoot+"/"+key+"DeluxeBiome.asset",palette);
			report.Add(key+": timber back fence, "+(grove?"evergreen forest and brook":"terraced orchard, steps and cascade")+".");
		}
		private static void AnimateWater(GameObject obj)
		{
			var shader=Shader.Find("DagestanValley/Water");if(shader==null)return;
			const string path="Assets/Materials/ValleyFlowingWater.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
			if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
			var renderer=obj.GetComponent<MeshRenderer>();var mats=renderer.sharedMaterials;
			if(mats.Length>16){mats[16]=mat;renderer.sharedMaterials=mats;}renderer.shadowCastingMode=ShadowCastingMode.Off;
		}

	}
}
