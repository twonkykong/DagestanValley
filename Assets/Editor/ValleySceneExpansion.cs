using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Animals;
using DagestanValley.Core;
using DagestanValley.Data;
using DagestanValley.Farming;
using DagestanValley.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private static void PolishAndExpand(Scene scene, GameObject world, Transform art, CropPlot[] yardPlots, AnimalPen chicken, Camera camera)
		{
			ConfigurePost(camera);
			ApplySurfaceTextures();ConfigureAmbientOcclusion();
			// Remove the old expansion before rebuilding; the original yard gameplay
			// roots remain intact, preserving scene references and saved plot IDs.
			foreach(var root in scene.GetRootGameObjects())
				if(root.name=="Valley Expansion") Object.DestroyImmediate(root);
			var extra=new GameObject("Valley Expansion").transform;
			var grove=new GameObject("Предгорная роща").transform;grove.SetParent(extra,false);grove.localPosition=new Vector3(260,0,0);
			var terraces=new GameObject("Садовые террасы").transform;terraces.SetParent(extra,false);terraces.localPosition=new Vector3(520,0,0);
			DecorateLandscapeDetails(art,"Yard",true);
			BuildZoneGround(grove,"Grove");
			BuildZoneGround(terraces,"Terraces");
			DecorateLandscapeDetails(grove,"Grove",false);
			DecorateLandscapeDetails(terraces,"Terraces",false);
			PaintedPart(art, "Yard border shrubs", "YardBorderShrubs", Vector3.zero, true);
			PaintedPart(grove, "Grove border shrubs", "GroveBorderShrubs", Vector3.zero, true);
			PaintedPart(terraces, "Terraces border shrubs", "TerracesBorderShrubs", Vector3.zero, true);
			var river=new DagestanLandscapeMesh(palette.Length,922);
			river.Ground(-17,17,4,6.6f,0.6f,(x,z)=>-0.09f+0.012f*Mathf.Sin(x*0.9f),(x,y,z)=>16);
			AnimateWater(river.Save("Mountain stream",terraces,ArtRoot+"/TerraceStream.asset",palette));
			var allPlots=new List<CropPlot>(yardPlots);
			foreach(var p in yardPlots) BuildCropStages(p);
			for(int i=0;i<3;i++)
			{
				allPlots.Add(ClonePlot(yardPlots[0],grove,ZoneId.Grove,i,new Vector3(-7+i*7,0,-3.6f)));
				allPlots.Add(ClonePlot(yardPlots[0],terraces,ZoneId.Terraces,i,new Vector3(-7+i*7,0,-3.6f)));
			}
			var cow=CloneAnimal(chicken,art,AnimalId.Cow,new Vector3(12,0,-10.5f));
			var sheep=CloneAnimal(chicken,grove,AnimalId.Sheep,new Vector3(11,0,9.3f));
			BuildDistinctAnimalShelter(cow,true);BuildDistinctAnimalShelter(sheep,false);
			var workshop=BuildShed(art,"Workshop","Workshop",new Vector3(-12,0,-10.5f),3.0f);
			var bridge=BuildShed(terraces,"Repaired crossing","Bridge",new Vector3(0,-0.05f,5.3f),1.0f);
			var festival=new GameObject("Festival decorations").transform;festival.SetParent(terraces,false);
			for(int i=0;i<3;i++)
			{
				string path=FindModel("Props","MarketStall","Stall","Table");
				if(Place(path,festival,"Festival stall "+i,new Vector3(6+i*4,0,9.3f),2.1f,0)==null)
					BuildShed(festival,"Festival stand "+i,"Festival"+i,new Vector3(6+i*4,0,9.3f),1.8f);
			}
			var manager=Object.FindObjectOfType<GameManager>();
			var so=new SerializedObject(manager);
			SetArray(so,"plots",allPlots.Cast<Object>().ToArray());
			SetArray(so,"pens",new Object[]{chicken,sheep,cow});
			SetArray(so,"zoneAnchors",new Object[]{world.transform,grove,terraces});
			var definitions=AssetDatabase.FindAssets("t:ShopDefinition",new[]{"Assets/Data/Shop"})
				.Select(g=>AssetDatabase.LoadAssetAtPath<ShopDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(x=>x!=null).OrderBy(x=>x.id).ToArray();
			SetArray(so,"shop",definitions.Cast<Object>().ToArray());
			SetArray(so,"buildingVisuals",new Object[]{world.transform.Find("Well - purchased")?.gameObject,sheep.gameObject,bridge,cow.gameObject,workshop,null,festival.gameObject});
			so.ApplyModifiedPropertiesWithoutUndo();
			var cam= camera.GetComponent<ValleyCamera>()??camera.gameObject.AddComponent<ValleyCamera>();
			SetRefs(cam,new Dictionary<string,Object>{{"game",manager}});
			var cameraSettings=new SerializedObject(cam);
			cameraSettings.FindProperty("offset").vector3Value=new Vector3(2.2f,16.7f,-19.8f);
			cameraSettings.FindProperty("lookOffset").vector3Value=new Vector3(0,.8f,2.4f);
			cameraSettings.FindProperty("minZoom").floatValue=6.9f;
			cameraSettings.FindProperty("maxZoom").floatValue=13.8f;
			cameraSettings.ApplyModifiedPropertiesWithoutUndo();
			CaptureZoneThumbnails(camera,new[]{world.transform,grove,terraces});
			BuildHud(manager,camera);
			report.Add("Expanded scene: 3 zones, 8 plots, 3 animal pens, store buildings and scene-authored campaign HUD.");
		}

		private static void ConfigurePost(Camera cam)
		{
			cam.allowHDR=true;cam.allowMSAA=true;
			var data=cam.GetUniversalAdditionalCameraData();
			data.renderPostProcessing=true;data.renderShadows=true;
			data.volumeLayerMask=1;data.volumeTrigger=cam.transform;
			data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
			string path="Assets/Settings/ValleyColor.asset";
			var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
			if(profile==null){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
			var tone=VolumeSetting<Tonemapping>(profile);tone.mode.Override(TonemappingMode.ACES);
			var color=VolumeSetting<ColorAdjustments>(profile);color.postExposure.Override(.36f);color.contrast.Override(6f);color.saturation.Override(10f);
			var balance=VolumeSetting<WhiteBalance>(profile);balance.temperature.Override(9f);balance.tint.Override(1f);
			var bloom=VolumeSetting<Bloom>(profile);bloom.threshold.Override(1.05f);bloom.intensity.Override(.12f);bloom.scatter.Override(.52f);
			var vignette=VolumeSetting<Vignette>(profile);vignette.intensity.Override(.08f);vignette.smoothness.Override(.58f);
			var existing=GameObject.Find("Valley Global Volume");
			var volume=existing!=null?existing.GetComponent<Volume>():new GameObject("Valley Global Volume").AddComponent<Volume>();
			if(volume==null)volume=existing.AddComponent<Volume>();
			volume.gameObject.layer=0;volume.gameObject.SetActive(true);volume.enabled=true;
			volume.isGlobal=true;volume.priority=20;volume.weight=1;volume.sharedProfile=profile;
			EditorUtility.SetDirty(volume);EditorUtility.SetDirty(profile);
			foreach(var component in profile.components)if(component!=null)EditorUtility.SetDirty(component);
		}

		private static T VolumeSetting<T>(VolumeProfile profile) where T:VolumeComponent
		{
			if(!profile.TryGet<T>(out var value))
			{
				value=profile.Add<T>(true);AssetDatabase.AddObjectToAsset(value,profile);
			}
			value.active=true;return value;
		}

		private static void BuildZoneGround(Transform root,string key)
		{
			ContinuousTerrain(root,key);
			var walls=new DagestanLandscapeMesh(palette.Length,210);
			walls.Wall(new Vector3(-17,0,-13),new Vector3(17,0,-13),-.55f,1.02f,.5f,0);
			walls.Wall(new Vector3(-17,0,-13),new Vector3(-17,0,13),-.55f,1.02f,.5f,0);
			walls.Wall(new Vector3(17,0,-13),new Vector3(17,0,13),-.55f,1.02f,.5f,0);
			walls.Save("Terrace retaining walls",root,ArtRoot+"/"+key+"Walls.asset",palette);
			var paths=new DagestanLandscapeMesh(palette.Length,582);
			Pave(paths,new[]{new Vector2(-14,-8),new Vector2(-7,-8),new Vector2(0,-8),new Vector2(7,-8),new Vector2(14,-8)},1.5f);
			Pave(paths,new[]{new Vector2(0,-13),new Vector2(0,-8),new Vector2(0,3.5f)},1.5f);
			if(key=="Grove")Pave(paths,new[]{new Vector2(0,3.5f),new Vector2(5,7),new Vector2(10,9)},1.4f);
			paths.Save("Orchard walking paths",root,ArtRoot+"/"+key+"Paths.asset",palette);
			DressZoneLandmarks(root,key);
			DressBiome(root,key);
		}

		private static void Branch(DagestanLandscapeMesh m,Vector3 a,Vector3 b,float ra,float rb,int mat)
		{
			Vector3 axis=(b-a).normalized;
			Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>0.9f?Vector3.right:Vector3.up).normalized;
			Vector3 v=Vector3.Cross(axis,u);
			for(int i=0;i<7;i++)
			{
				float t=i*2*Mathf.PI/7, n=(i+1)*2*Mathf.PI/7;
				Vector3 d=u*Mathf.Cos(t)+v*Mathf.Sin(t),e=u*Mathf.Cos(n)+v*Mathf.Sin(n);
				m.Triangle(a+d*ra,a+e*ra,b+e*rb,mat);
				m.Triangle(a+d*ra,b+e*rb,b+d*rb,mat);
			}
		}
		private static void Crown(DagestanLandscapeMesh m,Vector3 center,Vector3 scale,int mat)
		{
			m.SmoothCrown(center,scale,mat);
		}

		private static void DecorateLandscapeDetails(Transform root,string key,bool yard)
		{
			var trunks=new DagestanLandscapeMesh(palette.Length,736+key.Length);
			var grass=new DagestanLandscapeMesh(palette.Length,842+key.Length);
			var treeSpots=yard?new[]{new Vector3(-10.2f,0,6.6f),new Vector3(-4.2f,0,8.0f),new Vector3(-.9f,0,8.0f),new Vector3(5.0f,0,8.0f),new Vector3(9.8f,0,6.6f),new Vector3(-10.1f,0,-7.5f),new Vector3(10.2f,0,-8.4f),new Vector3(10.5f,0,-1.6f)}:
				new[]{new Vector3(-7,0,3.6f),new Vector3(-4,0,6.9f),new Vector3(0,0,7.1f),new Vector3(6.8f,0,7.5f),new Vector3(8,0,-3.7f),new Vector3(-7.2f,0,-3.2f),new Vector3(2.5f,0,3.7f)};
			for(int k=0;k<treeSpots.Length;k++)
			{
				var p=treeSpots[k];p.x*=1.60f;p.z*=1.48f;
				if(yard&&k==1)p.x=-9.5f;
				if(!yard&&key=="Grove"&&k==0)p.z=11.5f;
				p.y=GroundSample(key,p.x,p.z)-.04f;
				string source=FindModel("Nature",k%2==0?"Oak":"Birch","Tree");
				if(!yard&&Place(source,root,"Scenic tree "+k,p,4.0f+k%3*.55f,k*38)!=null)continue;
				var trees=new DagestanLandscapeMesh(palette.Length,736+key.Length+k*13);
				float h=trees.Range(2.55f,3.4f);
				Vector3 trunk=p+new Vector3(0,h,0);
				Branch(trunks,p,trunk,0.17f,0.05f,12);
				for(int i=0;i<9;i++)
				{
					float t=i*2*Mathf.PI/9+k;
					var tip=trunk+new Vector3(Mathf.Cos(t)*1.12f,trees.Range(-.15f,.85f),Mathf.Sin(t)*1.12f);
					Branch(trunks,p+Vector3.up*h*0.56f,tip,0.075f,0.025f,12);
					Crown(trees,tip-trunk,new Vector3(.69f,.57f,.66f),i%4==0?25:4+i%4);
					for(int l=0;l<3;l++)Crown(trees,tip-trunk+new Vector3(trees.Range(-.42f,.42f),trees.Range(.1f,.45f),trees.Range(-.42f,.42f)),new Vector3(.38f,.29f,.36f),4+(i+l)%4);
				}
				Crown(trees,Vector3.up*.92f,new Vector3(.92f,.65f,.88f),5);
				var canopy=trees.Save("Leaf canopy "+k,root,ArtRoot+"/"+key+"Canopy"+k+".asset",palette);
				canopy.transform.localPosition=trunk;
				var sway=canopy.AddComponent<ValleyFoliageMotion>();sway.phase=k*1.29f;sway.amplitude=.65f+k%3*.15f;
			}
			trunks.Save("Tree trunks and branches",root,ArtRoot+"/"+key+"Trunks.asset",palette);
			for(int i=0;i<7600;i++)
			{
				float x=grass.Range(-17.7f,17.7f),z=grass.Range(-14.4f,13.8f);
				if(yard&&!YardGrassAllowed(x,z))continue;
				if(!yard&&(Mathf.Abs(z+8)<1.1f||Mathf.Abs(x)<1.2f&&z<3.5f||new[]{-7f,0f,7f}.Any(px=>Mathf.Abs(x-px)<2&&Mathf.Abs(z+3.6f)<2)))continue;
				if(key=="Grove"&&Mathf.Abs(x-12)<2.1f&&Mathf.Abs(z+10)<2.1f)continue;
				if(key=="Terraces"&&z>3.9f&&z<6.8f)continue;
				float h=grass.Range(.09f,.23f),w=grass.Range(.022f,.055f);
				for(int b=0;b<3;b++)
				{
					float t=b*2.1f+i;Vector3 v=new Vector3(Mathf.Cos(t)*w,0,Mathf.Sin(t)*w);
					Vector3 c=new Vector3(x,GroundSample(key,x,z)+.018f,z);
					Vector3 tip=c+Vector3.up*h+v*1.5f;
					int mat=4+i%4;
					grass.Triangle(c-v,c+v,tip,mat);grass.Triangle(c+v,c-v,tip,mat);
				}
			}
			grass.Save("Meadow grass tufts",root,ArtRoot+"/"+key+"Grass.asset",palette);
			if(yard){GroundVillage(root);DressValleySlopes(root);}
		}

		private static CropPlot ClonePlot(CropPlot template,Transform parent,ZoneId zone,int index,Vector3 position)
		{
			var clone=Object.Instantiate(template.gameObject,parent);
			clone.name=zone+" plot "+(index+1);clone.transform.localPosition=position;
			var plot=clone.GetComponent<CropPlot>();var s=new SerializedObject(plot);
			s.FindProperty("plotId").stringValue=zone.ToString().ToLowerInvariant()+"-"+(index+1);
			s.FindProperty("zone").enumValueIndex=(int)zone;
			s.FindProperty("startsLocked").boolValue=false;s.ApplyModifiedPropertiesWithoutUndo();
			return plot;
		}

		private static void BuildCropStages(CropPlot plot)
		{
			var so=new SerializedObject(plot);
			foreach(var crop in new[]{"Wheat","Carrot","Berry"})
			{
				string field=crop.ToLowerInvariant()+"Stages";
				var stages=new Object[3];
				for(int stage=0;stage<3;stage++)
				{
					string name="Art "+crop+" "+stage;
					var old=plot.transform.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);
					var group=new GameObject(name).transform;group.SetParent(plot.transform,false);
					string variant=crop=="Berry"?"Strawberry":crop;
					string source=FindModel("Crops",variant+(stage==2?"5":stage==1?"3":"1"),variant+(stage==2?"05":stage==1?"03":"01"),crop+(stage+1));
					if(source==null&&crop=="Berry")source=FindModel("Nature","BerryBush","Bush");
					int count=0;
					int side=crop=="Wheat"?5:3;
					for(int i=0;i<side*side;i++)
					{
						float step=1.50f/(side-1);
						if(Place(source,group,crop+" plant "+i,new Vector3(-.75f+i%side*step,.23f,-.75f+i/side*step),
							new[]{.20f,.43f,.78f}[stage],i*32)!=null)count++;
					}
					if(count==0)
					{
						var mesh=new DagestanLandscapeMesh(palette.Length,stage*19+crop.Length);
						for(int i=0;i<side*side;i++)
						{
							float step=1.50f/(side-1);
							Vector3 p=new Vector3(-.75f+i%side*step,.23f,-.75f+i/side*step);
							float h=.15f+stage*.22f+mesh.Range(-.035f,.055f);
							if(crop=="Wheat")
							{
								for(int k=0;k<4;k++)
								{
									var top=p+new Vector3((k-1.5f)*0.045f,h+0.06f,0.025f*k);
									Branch(mesh,p,top,.009f,.004f,stage==2?27:5);
									if(stage==2)
									{
										for(int grain=0;grain<3;grain++)
											Crown(mesh,top+Vector3.up*(grain*.044f),new Vector3(.024f,.035f,.025f),grain%2==0?27:23);
									}
								}
							}
							else
							{
								for(int k=0;k<5;k++)
								{
									float a=k*2*Mathf.PI/5;
									var tip=p+new Vector3(Mathf.Cos(a)*h*0.65f,h,Mathf.Sin(a)*h*0.65f);
									Crown(mesh,tip,new Vector3(h*0.34f,h*0.55f,h*0.34f),4+k%4);
								}
								if(crop=="Berry"&&stage==2)
									for(int k=0;k<3;k++)Crown(mesh,p+new Vector3((k-1)*0.085f,h*0.55f,0.09f),new Vector3(0.065f,0.065f,0.065f),17);
							}
						}
						mesh.Save(crop+" authored plant mesh",group,ArtRoot+"/"+crop+"Stage"+stage+".asset",palette);
					}
					group.gameObject.SetActive(false);stages[stage]=group.gameObject;
				}
				SetArray(so,field,stages);
			}
			foreach(Transform child in plot.transform)
				if(child.name.StartsWith("Wheat - Stage"))child.gameObject.SetActive(false);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private static AnimalPen CloneAnimal(AnimalPen chicken,Transform parent,AnimalId id,Vector3 pos)
		{
			var clone=Object.Instantiate(chicken.gameObject,parent);
			clone.name=id+" enclosure";clone.transform.localPosition=pos;
			var pen=clone.GetComponent<AnimalPen>();
			var def=AssetDatabase.LoadAssetAtPath<AnimalDefinition>("Assets/Data/Animals/"+id+".asset");
			SetRefs(pen,new Dictionary<string,Object>{{"definition",def}});
			var visual = (GameObject)new SerializedObject(pen).FindProperty("animalVisual").objectReferenceValue;
			// The cloned visual contains the hen rig, including inactive placeholders.
			while (visual.transform.childCount > 0)
				Object.DestroyImmediate(visual.transform.GetChild(0).gameObject);
			bool cow = id == AnimalId.Cow;
			visual.name = id + " visual";
			visual.transform.localPosition = new Vector3(0, .1f, .35f);
			visual.transform.localRotation = Quaternion.Euler(0, cow ? 138 : -138, 0);
			var ready = clone.transform.Find("Product ready");
			if (ready != null) ready.localPosition = Vector3.up * (cow ? 2.1f : 1.6f);

			var t = visual.transform;
			PaintedPart(t, "Body", id + "Body", Vector3.zero);
			PaintedPart(t, "Head", id + "Head", cow ? new Vector3(0,1.004f,.468f) : new Vector3(0,.624f,.261f));
			foreach (int side in new[] { -1, 1 })
			{
				string suffix = side < 0 ? "Left" : "Right";
				float x = side * (cow ? .205f : .159f);
				float y = cow ? .65f : .42f;
				PaintedPart(t, "Fore" + suffix, id + "Fore", new Vector3(x,y,cow ? .338f : .242f));
				PaintedPart(t, "Hind" + suffix, id + "Hind", new Vector3(x,y,cow ? -.487f : -.281f));
			}
			var wander = visual.GetComponent<AnimalWander>();
			var settings = new SerializedObject(wander);
			settings.FindProperty("animator").objectReferenceValue = null;
			settings.FindProperty("boundsSize").vector2Value = cow ? new Vector2(.86f,.44f) : new Vector2(.92f,.66f);
			settings.FindProperty("speed").floatValue = cow ? .37f : .45f;
			settings.ApplyModifiedPropertiesWithoutUndo();
			wander.enabled = true;
			clone.SetActive(false);
			return pen;
		}

		private static void PaintedPart(Transform parent, string label, string key, Vector3 position, bool shrub = false)
		{
			var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtRoot + "/" + key + ".asset");
			var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ValleyPaintedMesh.mat");
			if (mesh == null || paint == null) throw new InvalidOperationException("Missing painted mesh or material: " + key);
			var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
			part.transform.SetParent(parent, false);
			part.transform.localPosition = position;
			part.GetComponent<MeshFilter>().sharedMesh = mesh;
			var renderer = part.GetComponent<MeshRenderer>();
			renderer.sharedMaterial = paint;
			renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			if (shrub)
			{
				renderer.shadowCastingMode = ShadowCastingMode.Off;
				renderer.lightProbeUsage = LightProbeUsage.Off;
			}
		}

		private static GameObject BuildShed(Transform parent,string name,string key,Vector3 pos,float height)
		{
			var root=new GameObject(name).transform;root.SetParent(parent,false);root.localPosition=pos;
			var mesh=new DagestanLandscapeMesh(palette.Length,191+key.Length);
			if(key=="Bridge")
			{
				for(int i=0;i<13;i++)mesh.Stone(new Vector3(0,0.16f,-1.5f+i*0.25f),new Vector3(1.55f,0.17f,0.24f),0,13,0.03f);
				foreach(float x in new[]{-0.8f,0.8f})
				{
					for(int i=0;i<4;i++)mesh.Stone(new Vector3(x,0.63f,-1.5f+i),new Vector3(0.13f,0.9f,0.13f),0,12,0.02f);
					mesh.Stone(new Vector3(x,1.0f,0),new Vector3(0.12f,0.12f,3.1f),0,13,0.02f);
				}
			}
			else
			{
				float half=height*0.55f,depth=height*0.4f;
				mesh.Wall(new Vector3(-half,0,depth),new Vector3(half,0,depth),0,height*0.65f,0.3f,0);
				mesh.Wall(new Vector3(-half,0,-depth),new Vector3(-half,0,depth),0,height*0.65f,0.3f,0);
				mesh.Wall(new Vector3(half,0,-depth),new Vector3(half,0,depth),0,height*0.65f,0.3f,0);
				for(int i=0;i<12;i++)
				{
					float x=-half-0.12f+i*(2*half+0.24f)/12;
					mesh.Stone(new Vector3(x,height*0.72f,0),new Vector3((2*half+0.24f)/12-0.01f,0.14f,depth*2+0.4f),0,12+i%2,0.02f);
				}
				mesh.Stone(new Vector3(0,height*0.22f,-depth-0.02f),new Vector3(height*0.6f,height*0.09f,0.65f),0,13);
			}
			mesh.Save(name+" mesh",root,ArtRoot+"/"+key+".asset",palette);return root.gameObject;
		}

		private static void SetArray(SerializedObject so,string field,Object[] values)
		{
			var p=so.FindProperty(field);if(p==null)throw new InvalidOperationException("Missing serialized field "+field);
			p.arraySize=values.Length;for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
		}
		private static void SetRefs(Object target,Dictionary<string,Object> values)
		{
			var so=new SerializedObject(target);
			foreach(var pair in values)
			{
				var p=so.FindProperty(pair.Key);if(p==null)throw new InvalidOperationException("Missing serialized field "+pair.Key);
				p.objectReferenceValue=pair.Value;
			}
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private static readonly Color Cream=new Color32(255,244,215,255);
		private static readonly Color Ink=new Color32(81,57,38,255);
		private static readonly Color Green=new Color32(86,118,69,255);
		private static TMP_FontAsset font;
		private static Sprite rounded;

		private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offset,Vector2 size)
		{
			var o=new GameObject(name,typeof(RectTransform));o.layer=5;
			var r=(RectTransform)o.transform;r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.anchoredPosition=offset;r.sizeDelta=size;return r;
		}
		private static Image Plate(RectTransform r,Color color,bool raycast=true)
		{
			var im=r.gameObject.AddComponent<Image>();
			string name=r.name;
			string key=name.Contains("header")?"Header":name=="Objective"||name=="Coins"?"Hud":name=="Context window"||name=="Match three"||name=="Reaction"?"Panel":color==Green?"Primary":null;
			var sprite=key!=null?ReferenceSprite(key):null;
			im.sprite=sprite!=null?sprite:rounded;im.type=Image.Type.Sliced;
			im.color=sprite!=null?Color.white:color;im.raycastTarget=raycast;return im;
		}
		private static TMP_Text Label(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offset,Vector2 size,string value,float pixels,Color color)
		{
			var r=Rect(name,parent,min,max,offset,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.color=color;t.fontSize=pixels;
			t.enableAutoSizing=true;t.fontSizeMin=pixels*0.62f;t.fontSizeMax=pixels;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;
			t.margin=new Vector4(12,4,12,4);return t;
		}
		private static Button UiButton(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offset,Vector2 size,string title,out TMP_Text label,Color? tint=null)
		{
			var r=Rect(name,parent,min,max,offset,size);var image=Plate(r,tint??Green);
			var sprite=ReferenceSprite(tint.HasValue?"Header":"Primary");
			if(sprite!=null){image.sprite=sprite;image.color=tint.HasValue?new Color(1,.97f,.92f):new Color(.97f,1,.92f);image.type=Image.Type.Sliced;}
			var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;
			var colors=button.colors;colors.highlightedColor=new Color(1,.97f,.88f);colors.pressedColor=new Color(.83f,.78f,.65f);colors.disabledColor=new Color(.66f,.66f,.66f,.85f);button.colors=colors;
			label=Label("Label",r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,title,26,Cream);label.fontStyle=FontStyles.Bold;return button;
		}
		private static RectTransform Modal(string name,Transform root,Vector2 size)
		{
			var overlay=Rect(name+" overlay",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			var shade=overlay.gameObject.AddComponent<Image>();shade.color=new Color(.11f,.075f,.04f,.48f);
			var r=Rect(name,overlay,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,size);
			Plate(r,new Color32(251,245,230,255));return r;
		}
		private static Sprite RoundedSprite()
		{
			const string dir="Assets/UI";Directory.CreateDirectory(dir);
			const string path=dir+"/ReferencePanelV2.png";
			if(!File.Exists(path))
			{
				var tex=new Texture2D(96,96,TextureFormat.RGBA32,false);
				for(int y=0;y<96;y++)for(int x=0;x<96;x++)
				{
					float dx=Mathf.Max(0,Mathf.Abs(x-47.5f)-29),dy=Mathf.Max(0,Mathf.Abs(y-47.5f)-29);
					float alpha=Mathf.Clamp01(18.5f-Mathf.Sqrt(dx*dx+dy*dy));
					float rim=Mathf.Clamp01((18.5f-Mathf.Sqrt(dx*dx+dy*dy)-1.5f)/2.5f);
					float v=Mathf.Lerp(.54f,1,rim);
					tex.SetPixel(x,y,new Color(v,v*.98f,v*.93f,alpha));
				}
				tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
			}
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			var importer=AssetImporter.GetAtPath(path) as TextureImporter;
			if(importer!=null&&(importer.textureType!=TextureImporterType.Sprite||importer.spriteBorder.x!=20))
			{
				importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
				importer.spriteBorder=new Vector4(20,20,20,20);importer.alphaIsTransparency=true;
				importer.mipmapEnabled=false;importer.SaveAndReimport();
			}
			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}
		private static void BuildHud(GameManager game,Camera camera)
		{
			var original=Object.FindObjectOfType<FarmHUD>(true);
			var canvas=original!=null?original.GetComponent<Canvas>():Object.FindObjectOfType<Canvas>(true);
			if(canvas==null)throw new InvalidOperationException("Missing original Canvas.");
			var scaler=canvas.GetComponent<CanvasScaler>();
			if(scaler!=null){scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;}
			var originalText=canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.font!=null);
			font=EnsureValleyFont(originalText!=null?originalText.font:TMP_Settings.defaultFontAsset);
			rounded=RoundedSprite();
			if(original!=null)original.enabled=false;
			var existing=canvas.transform.Find("Valley HUD");
			if(existing!=null)Object.DestroyImmediate(existing.gameObject);
			foreach(Transform child in canvas.transform)child.gameObject.SetActive(false);
			var root=Rect("Valley HUD",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			var quest=Rect("Objective",root,new Vector2(0,1),new Vector2(0,1),new Vector2(385,-57),new Vector2(730,82));Plate(quest,Cream,false);
			var questLabel=Label("Quest",quest,Vector2.zero,Vector2.one,new Vector2(32,0),new Vector2(-64,0),"Задание",30,Ink);questLabel.fontStyle=FontStyles.Bold;
			ReferenceIcon(quest,"Tasks",new Vector2(0,.5f),new Vector2(35,0),new Vector2(58,58));
			var coins=Rect("Coins",root,new Vector2(1,1),new Vector2(1,1),new Vector2(-220,-55),new Vector2(210,74));Plate(coins,new Color32(114,79,44,255),false);
			var coinLabel=Label("Coins",coins,Vector2.zero,Vector2.one,new Vector2(27,0),new Vector2(-54,0),"150",34,Ink);coinLabel.fontStyle=FontStyles.Bold;
			ReferenceIcon(coins,"Coin",new Vector2(0,.5f),new Vector2(31,0),new Vector2(52,52));
			var pause=GraphicButton("Pause",root,Vector2.one,new Vector2(-58,-53),new Vector2(86,86),"Pause");
			var zoneLabel=Label("Location",root,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-110),new Vector2(500,42),"Горный двор",28,Cream);
			zoneLabel.gameObject.SetActive(false);
			var notice=Rect("Notice",root,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,165),new Vector2(740,50));Plate(notice,new Color32(58,62,43,225),false);
			var noticeLabel=Label("Notice text",notice,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,"",25,Cream);
			Button Nav(string name,int i)
			{
				return UiButton(name,root,new Vector2(1,0),new Vector2(1,0),new Vector2(-94-i*175,54),new Vector2(158,82),name,out _,new Color32(116,83,49,255));
			}
			var map=IconButton(root,"Карта","Map",0);
			var shopButton=IconButton(root,"Лавка","Shop",1);
			var tasks=IconButton(root,"Задания","Tasks",2);
			var orders=NavigationButton(root,"Заказы","Tasks",Vector2.zero,new Vector2(82,91));
			var stock=NavigationButton(root,"Склад","Stock",Vector2.zero,new Vector2(221,91));
			var panel=Modal("Context window",root,new Vector2(1080,760));
			var header=Rect("Dark wood header",panel,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-44),new Vector2(-18,70));Plate(header,new Color32(99,64,43,255),false);
			var title=Label("Title",header,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-100,0),"",36,Cream);title.fontStyle=FontStyles.Bold;
			var body=Label("Body",panel,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-178),new Vector2(-55,194),"",28,Ink);
			var close=GraphicButton("Close",panel,Vector2.one,new Vector2(-44,-43),new Vector2(68,68),"Close");
			var actionButtons=new Object[7];var labels=new Object[7];
			for(int i=0;i<7;i++)
			{
				var b=UiButton("Action "+i,panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(i%2==0?-220:220,300-i/2*72),new Vector2(420,62),"",out TMP_Text l);
				actionButtons[i]=b;labels[i]=l;
			}
			var match=Modal("Match three",root,new Vector2(760,780));
			var miniLabel=Label("Score",match,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-42),new Vector2(-110,64),"Три в ряд",29,Ink);
			var matchClose=GraphicButton("Close",match,Vector2.one,new Vector2(-43,-41),new Vector2(66,66),"Close");
			var matchRetry=UiButton("Retry",match,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,42),new Vector2(330,65),"Попробовать снова",out _);
			var matchCells=new Object[25];var matchLabels=new Object[25];var matchIcons=new Object[25];
			for(int i=0;i<25;i++)
			{
				var b=UiButton("Cell "+i,match,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2((i%5-2)*120,(2-i/5)*120-12),new Vector2(110,110),"",out TMP_Text l);
				matchCells[i]=b;matchLabels[i]=l;
				b.image.sprite=ReferenceSprite("Slot");b.image.type=Image.Type.Sliced;b.image.color=Color.white;
				matchIcons[i]=Illustration(b.transform,"Tile","Carrot",new Vector2(.5f,.5f),Vector2.zero,new Vector2(92,92));
			}
			var reaction=Modal("Reaction",root,new Vector2(850,430));
			var reactionLabel=Label("Score",reaction,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-55),new Vector2(-100,90),"Точный сбор",31,Ink);
			var reactionClose=GraphicButton("Close",reaction,Vector2.one,new Vector2(-43,-41),new Vector2(66,66),"Close");
			var track=Rect("Track",reaction,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(700,58));Plate(track,new Color32(118,91,67,255),false);
			var target=Rect("Success zone",track,new Vector2(.39f,0),new Vector2(.61f,1),Vector2.zero,Vector2.zero);Plate(target,Green,false);
			var marker=Rect("Marker",track,new Vector2(0,0),new Vector2(0,1),Vector2.zero,new Vector2(12,10));Plate(marker,Color.white,false);
			var stop=UiButton("Stop",reaction,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-155,70),new Vector2(280,70),"Остановить",out _);
			var retry=UiButton("Retry",reaction,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(155,70),new Vector2(280,70),"Повторить",out _);
			var hud=root.gameObject.AddComponent<ValleyHUD>();
			SetRefs(hud,new Dictionary<string,Object>{
				{"game",game},{"worldCamera",camera},{"safeArea",root},{"questLabel",questLabel},{"coinLabel",coinLabel},{"zoneLabel",zoneLabel},{"noticeLabel",noticeLabel},
				{"tasksButton",tasks},{"shopButton",shopButton},{"mapButton",map},{"ordersButton",orders},{"stockButton",stock},{"pauseButton",pause},{"panel",panel.parent.gameObject},
				{"panelTitle",title},{"panelBody",body},{"closeButton",close},{"matchPanel",match.parent.gameObject},{"reactionPanel",reaction.parent.gameObject},{"miniLabel",miniLabel},{"reactionLabel",reactionLabel},
				{"matchRetry",matchRetry},{"matchClose",matchClose},{"reactionStop",stop},{"reactionRetry",retry},{"reactionClose",reactionClose},
				{"reactionTrack",track},{"reactionTarget",target},{"reactionMarker",marker}});
			var so=new SerializedObject(hud);SetArray(so,"actions",actionButtons);SetArray(so,"actionLabels",labels);SetArray(so,"matchCells",matchCells);so.FindProperty("secondaryActionSprite").objectReferenceValue=rounded;
			SetArray(so,"matchLabels",matchLabels);SetArray(so,"matchIcons",matchIcons);SetArray(so,"matchSprites",new Object[]{ReferenceSprite("Carrot"),ReferenceSprite("Berry"),ReferenceSprite("Wheat"),ReferenceSprite("Leaf")});
			so.FindProperty("cards").objectReferenceValue=BuildCardViews(panel);so.ApplyModifiedPropertiesWithoutUndo();
			BuildExperience(game,camera,hud,root,quest,questLabel,coinLabel,notice,stock,orders,tasks,shopButton,map,panel,match,reaction);
			BuildDeluxePresentation(game,hud,root);
			ApplyCartoonTypography(root,hud);
			panel.parent.gameObject.SetActive(false);match.parent.gameObject.SetActive(false);reaction.parent.gameObject.SetActive(false);
		}
	}
}
