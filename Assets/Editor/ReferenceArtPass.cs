using System;
using System.Collections.Generic;
using System.IO;
using DagestanValley.Animals;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private static Sprite ReferenceSprite(string key)
		{
			string path="Assets/UI/ValleySkin/"+key+".png";
			var importer=AssetImporter.GetAtPath(path) as TextureImporter;
			if(importer==null)return null;
			var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
			if(importer.textureType!=TextureImporterType.Sprite||importer.spriteImportMode!=SpriteImportMode.Single||importer.mipmapEnabled||importer.wrapMode!=TextureWrapMode.Clamp||settings.spriteMeshType!=SpriteMeshType.FullRect)
			{
				importer.textureType=TextureImporterType.Sprite;
				settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
				importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
				importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
				importer.alphaIsTransparency=true;
				importer.mipmapEnabled=false;
				importer.textureCompression=TextureImporterCompression.Uncompressed;
				importer.SaveAndReimport();
			}
			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}
		private static void ReferenceIcon(Transform parent,string key,Vector2 anchor,Vector2 offset,Vector2 size)
		{
			var r=Rect(key+" illustration",parent,anchor,anchor,offset,size);
			var im=r.gameObject.AddComponent<Image>();
			im.sprite=ReferenceSprite(key);im.preserveAspect=true;im.raycastTarget=false;im.enabled=im.sprite!=null;
		}
		private static Button IconButton(Transform parent,string title,string key,int index)
		{
			return NavigationButton(parent,title,key,new Vector2(1,0),new Vector2(-82-index*139,91));
		}

		private static Button NavigationButton(Transform parent,string title,string key,Vector2 anchor,Vector2 pos)
		{
			var r=Rect(title,parent,anchor,anchor,pos,new Vector2(124,126));
			var backing=r.gameObject.AddComponent<Image>();backing.sprite=ReferenceSprite("Hud")??rounded;
			backing.type=Image.Type.Sliced;backing.color=Color.white;
			ReferenceIcon(r,key,new Vector2(.5f,.5f),new Vector2(0,12),new Vector2(94,94));
			var label=Label("Caption",r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-43),new Vector2(120,34),title,21,Ink);
			label.fontStyle=FontStyles.Bold;
			var b=r.gameObject.AddComponent<Button>();b.targetGraphic=backing;
			var colors=b.colors;colors.highlightedColor=new Color(1,.96f,.82f);colors.pressedColor=new Color(.83f,.76f,.63f);b.colors=colors;
			return b;
		}

		private static void GroundVillage(Transform parent)
		{
			// A small terraced aul, built from lightweight distinct silhouettes,
			// not clones of the foreground house. Every plinth overlaps terrain.
			var village=new DagestanLandscapeMesh(palette.Length,647);
			var sites=new[]{new Vector3(-12.2f,0,18.3f),new Vector3(-17.2f,0,20.9f),
				new Vector3(-9.1f,0,22.0f),new Vector3(-14.6f,0,24.3f),
				new Vector3(-20.4f,0,25.9f),new Vector3(18.5f,0,25.0f),new Vector3(23.2f,0,28.2f)};
			for(int i=0;i<sites.Length;i++)
			{
				Vector3 p=sites[i];p.z+=7f;p.x*=1.17f;float w=2.2f+(i%3)*.52f,d=1.95f+(i%2)*.5f,h=2.0f+(i%3)*.5f;
				float low=float.MaxValue,high=float.MinValue;
				for(int j=0;j<=4;j++)for(int k=0;k<=4;k++)
				{
					float y=GroundSample("Yard",p.x+(j/4f-.5f)*(w+.65f),p.z+(k/4f-.5f)*(d+.65f));
					low=Mathf.Min(low,y);high=Mathf.Max(high,y);
				}
				float top=high+.09f,bottom=low-.65f,baseY=top-.09f;
				village.Stone(new Vector3(p.x,(bottom+top)*.5f,p.z),new Vector3(w+.66f,top-bottom,d+.66f),0,2,.07f);
				float l=p.x-w*.5f,r=p.x+w*.5f,front=p.z-d*.5f,back=p.z+d*.5f;
				village.Wall(new Vector3(l,0,front),new Vector3(l,0,back),baseY,h,.22f,0);
				village.Wall(new Vector3(r,0,front),new Vector3(r,0,back),baseY,h,.22f,0);
				village.Wall(new Vector3(l,0,back),new Vector3(r,0,back),baseY,h,.22f,0);
				village.Wall(new Vector3(l,0,front),new Vector3(p.x-.33f,0,front),baseY,h,.22f,0);
				village.Wall(new Vector3(p.x+.33f,0,front),new Vector3(r,0,front),baseY,h,.22f,0);
				village.Wall(new Vector3(p.x-.33f,0,front),new Vector3(p.x+.33f,0,front),baseY+1.0f,h-1.0f,.22f,0);
				village.Stone(new Vector3(p.x,baseY+.49f,front+.055f),new Vector3(.63f,.99f,.09f),0,12,.015f);
				foreach(float x in new[]{p.x-w*.27f,p.x+w*.27f})
					village.Stone(new Vector3(x,baseY+h*.72f,front-.115f),new Vector3(.35f,.48f,.045f),0,14,.01f);
				village.Stone(new Vector3(p.x,baseY+h,p.z),new Vector3(w+.31f,.18f,d+.31f),0,3,.035f);
				village.Wall(new Vector3(l,0,front),new Vector3(r,0,front),baseY+h,.25f,.15f,0);
				if(i%3==0)village.Stone(new Vector3(p.x-w*.27f,baseY+h+.35f,p.z+.25f),new Vector3(.45f,.68f,.45f),0,1,.04f);
			}
			village.Save("Grounded terraced aul",parent,ArtRoot+"/TerracedAul.asset",palette);
			report.Add("Aul: seven distinct houses, foundations from interpolated rendered terrain grid.");
		}

		private static void ReferenceDetails(Transform art)
		{
			var house=art.Find("Aul stone house");if(house==null)return;
			var wood=new DagestanLandscapeMesh(palette.Length,822);
			foreach(float x in new[]{-2.15f,1.75f})
			{
				wood.Stone(new Vector3(x,1.26f,-3.05f),new Vector3(.20f,2.52f,.21f),0,12,.035f);
				wood.Stone(new Vector3(x,2.50f,-2.35f),new Vector3(.18f,.18f,1.75f),0,13,.025f);
			}
			wood.Stone(new Vector3(-.2f,2.45f,-3.0f),new Vector3(4.18f,.22f,.24f),0,12,.035f);
			for(int i=0;i<11;i++)wood.Stone(new Vector3(-2.10f+i*.36f,2.59f,-2.31f),new Vector3(.26f,.11f,1.72f),0,13,.025f);
			foreach(float x in new[]{-1.98f,-.79f})
			{
				wood.Stone(new Vector3(x,.24f,-2.31f),new Vector3(.15f,.47f,.40f),0,12,.02f);
				wood.Stone(new Vector3(x,.75f,-2.13f),new Vector3(.10f,.92f,.12f),0,12,.02f);
			}
			for(int i=0;i<4;i++)wood.Stone(new Vector3(-1.39f,.48f,-2.53f+i*.12f),new Vector3(1.45f,.12f,.105f),0,13,.018f);
			for(int i=0;i<3;i++)wood.Stone(new Vector3(-1.39f,.68f+i*.15f,-2.11f),new Vector3(1.45f,.12f,.10f),0,13,.018f);
			wood.Save("Porch pergola and bench",house,ArtRoot+"/PorchDetails.asset",palette);
			var vines=new DagestanLandscapeMesh(palette.Length,425);
			for(int i=0;i<42;i++)
			{
				var p=new Vector3(vines.Range(-2.2f,1.9f),2.65f+vines.Range(-.08f,.1f),vines.Range(-3.15f,-1.7f));
				Crown(vines,p,new Vector3(.31f,.16f,.29f),4+i%4);
			}
			for(int i=0;i<12;i++)Crown(vines,new Vector3(1.7f+vines.Range(-.15f,.15f),2.6f-i*.13f,-3.03f),new Vector3(.23f,.22f,.22f),4+i%4);
			vines.Save("Grapevine over porch",house,ArtRoot+"/PorchVines.asset",palette);
			HangCarpet(house,"Wall carpet",new Vector3(-1.9f,1.65f,-1.98f),.88f,1.42f);
			HangCarpet(art,"Courtyard carpet",new Vector3(-10.4f,.55f,-15.38f),.95f,1.12f);
			Place(FindModel("Props","Jug","Vase","Pot"),house,"Clay jug",new Vector3(.95f,0,-2.10f),.52f,15);
			Place(FindModel("Props","Pot","Vase"),house,"Second clay jug",new Vector3(1.48f,0,-2.07f),.43f,-20);
			var flowers=new DagestanLandscapeMesh(palette.Length,665);
			for(int k=0;k<8;k++)for(int j=0;j<3;j++)
			{
				var p=new Vector3(-8.2f+k*.52f+flowers.Range(-.13f,.13f),.02f,-5.5f+flowers.Range(-.45f,.45f));
				Branch(flowers,p,p+Vector3.up*.27f,.009f,.004f,5);
				Crown(flowers,p+Vector3.up*.28f,new Vector3(.065f,.035f,.065f),23);
			}
			flowers.Save("Golden wildflowers",art,ArtRoot+"/Wildflowers.asset",palette);
		}
		private static void WellRoof(DagestanLandscapeMesh mesh)
		{
			for(int i=0;i<10;i++)
			{
				float x=-1.05f+i*.21f,n=x+.20f;
				var a=new Vector3(x,2.01f,-.82f);var b=new Vector3(n,2.01f,-.82f);
				var c=new Vector3(x,2.64f,0);var d=new Vector3(n,2.64f,0);
				var e=new Vector3(x,2.01f,.82f);var f=new Vector3(n,2.01f,.82f);
				int mat=i%3==0?12:13;
				mesh.Triangle(a,c,d,mat);mesh.Triangle(a,d,b,mat);
				mesh.Triangle(c,e,f,mat);mesh.Triangle(c,f,d,mat);
			}
			mesh.Stone(new Vector3(0,2.67f,0),new Vector3(2.16f,.12f,.13f),0,12,.025f);
		}
		private static void HangCarpet(Transform parent,string name,Vector3 position,float width,float height)
		{
			const string texturePath=MatRoot+"/GeometricCarpet.png";
			if(!File.Exists(texturePath))
			{
				var tex=new Texture2D(128,192,TextureFormat.RGBA32,false);
				Color32 red=new Color32(121,46,34,255),navy=new Color32(43,54,49,255);
				Color32 ochre=new Color32(199,151,72,255),ivory=new Color32(224,195,139,255);
				for(int y=0;y<192;y++)for(int x=0;x<128;x++)
				{
					int edge=Mathf.Min(Mathf.Min(x,127-x),Mathf.Min(y,191-y));
					float d=Mathf.Abs((x-63.5f)/40f)+Mathf.Abs(((y%64)-31.5f)/22f);
					Color32 c=edge<4?ochre:edge<9?navy:edge<16?(((x+y)/5)%2==0?ochre:ivory):edge<20?navy:d<.34f?ochre:d<.48f?navy:d<.77f?ivory:d<.91f?navy:red;
					float shade=.94f+.06f*Mathf.Sin(x*1.7f+y*.9f);
					tex.SetPixel(x,y,new Color(c.r/255f*shade,c.g/255f*shade,c.b/255f*shade,1));
				}
				tex.Apply();File.WriteAllBytes(texturePath,tex.EncodeToPNG());Object.DestroyImmediate(tex);
				AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
			}
			string path=MatRoot+"/WovenCarpet.mat";
			var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
			if(mat==null)
			{
				mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
				mat.SetFloat("_Cull",0);mat.SetFloat("_Smoothness",.03f);AssetDatabase.CreateAsset(mat,path);
			}
			var mesh=new Mesh{name="Woven cloth"};var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
			for(int y=0;y<=14;y++)for(int x=0;x<=12;x++)
			{
				float u=x/12f,t=y/14f;v.Add(new Vector3((u-.5f)*width,(t-.5f)*height,-.035f*Mathf.Cos(u*20)-.025f*Mathf.Sin(t*5+u*12)));
				uv.Add(new Vector2(u,t));
				if(x<12&&y<14){int a=y*13+x,b=a+1,c=a+13,d=c+1;tris.AddRange(new[]{a,c,b,b,c,d});}
			}
			mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
			string meshPath=ArtRoot+"/"+name.Replace(" ","")+".asset";
			var asset=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
			if(asset==null){AssetDatabase.CreateAsset(mesh,meshPath);asset=mesh;}else{asset.Clear();asset.SetVertices(v);asset.SetUVs(0,uv);asset.SetTriangles(tris,0);asset.RecalculateNormals();asset.RecalculateBounds();EditorUtility.SetDirty(asset);Object.DestroyImmediate(mesh);}
			var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
			obj.GetComponent<MeshFilter>().sharedMesh=asset;obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
		}

		// Closed anatomical profile rings, not Unity primitive geometry.
		private static void Profile(DagestanLandscapeMesh m,Vector3[] centers,Vector2[] radii,int material,int sides=12)
		{
			var rings=new Vector3[centers.Length,sides];
			for(int j=0;j<centers.Length;j++)
			{
				Vector3 axis=(centers[Mathf.Min(j+1,centers.Length-1)]-centers[Mathf.Max(j-1,0)]).normalized;
				Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Vector3.right:Vector3.up).normalized;
				Vector3 v=Vector3.Cross(axis,u);
				for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides;rings[j,i]=centers[j]+u*Mathf.Cos(a)*radii[j].x+v*Mathf.Sin(a)*radii[j].y;}
			}
			for(int i=0;i<sides;i++)
			{
				int k=(i+1)%sides;
				m.Triangle(centers[0],rings[0,k],rings[0,i],material);
				m.Triangle(centers[centers.Length-1],rings[centers.Length-1,i],rings[centers.Length-1,k],material);
				for(int j=0;j<centers.Length-1;j++)
				{
					m.Triangle(rings[j,i],rings[j,k],rings[j+1,k],material);
					m.Triangle(rings[j,i],rings[j+1,k],rings[j+1,i],material);
				}
			}
		}
		private static void BuildHen(GameObject visual,AnimalWander wander)
		{
			var previous=visual.transform.Find("Authored hen");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
			foreach(Transform child in visual.transform)child.gameObject.SetActive(false);
			var hen=new GameObject("Authored hen").transform;hen.SetParent(visual.transform,false);hen.localScale=Vector3.one*.81f;
			var body=new DagestanLandscapeMesh(palette.Length,749);
			Profile(body,new[]{new Vector3(0,.36f,-.34f),new Vector3(0,.32f,-.22f),new Vector3(0,.33f,.02f),new Vector3(0,.38f,.19f),new Vector3(0,.48f,.25f)},
				new[]{new Vector2(.045f,.055f),new Vector2(.18f,.16f),new Vector2(.205f,.215f),new Vector2(.145f,.16f),new Vector2(.085f,.085f)},18,16);
			for(int i=0;i<5;i++)
			{
				float x=(i-2)*.048f;
				Profile(body,new[]{new Vector3(x,.43f,-.22f),new Vector3(x*1.35f,.54f,-.39f),new Vector3(x*1.6f,.63f-Mathf.Abs(i-2)*.025f,-.53f)},
					new[]{new Vector2(.065f,.037f),new Vector2(.07f,.035f),new Vector2(.006f,.009f)},i%2==0?18:19,8);
			}
			foreach(float side in new[]{-1f,1f})
			{
				Profile(body,new[]{new Vector3(side*.16f,.37f,.14f),new Vector3(side*.205f,.37f,-.02f),new Vector3(side*.165f,.37f,-.30f)},
					new[]{new Vector2(.045f,.08f),new Vector2(.065f,.135f),new Vector2(.012f,.02f)},19,12);
				for(int i=0;i<5;i++)
				{
					float y=.29f+i*.034f;
					Profile(body,new[]{new Vector3(side*.204f,y,.03f),new Vector3(side*.23f,y-.01f,-.13f),new Vector3(side*.175f,y-.025f,-.32f+i*.019f)},
						new[]{new Vector2(.019f,.04f),new Vector2(.022f,.041f),new Vector2(.008f,.009f)},18,8);
				}
			}
			body.Save("Hen feathered body",hen,ArtRoot+"/HenBody.asset",palette);
			var neck=new GameObject("Head").transform;neck.SetParent(hen,false);neck.localPosition=new Vector3(0,.43f,.19f);
			var head=new DagestanLandscapeMesh(palette.Length,331);
			Profile(head,new[]{new Vector3(0,0,0),new Vector3(0,.13f,.025f),new Vector3(0,.24f,.045f),new Vector3(0,.29f,.07f),new Vector3(0,.29f,.14f)},
				new[]{new Vector2(.10f,.10f),new Vector2(.079f,.08f),new Vector2(.095f,.095f),new Vector2(.073f,.073f),new Vector2(.025f,.03f)},18,14);
			Profile(head,new[]{new Vector3(0,.225f,.12f),new Vector3(0,.21f,.235f)},new[]{new Vector2(.052f,.036f),new Vector2(.003f,.006f)},21,10);
			for(int i=0;i<4;i++)
			{
				float z=.015f+i*.038f;
				Profile(head,new[]{new Vector3(0,.32f,z),new Vector3(0,.395f+i%2*.022f,z+.015f)},new[]{new Vector2(.028f,.036f),new Vector2(.004f,.007f)},20,8);
			}
			foreach(float side in new[]{-1f,1f})
			{
				Profile(head,new[]{new Vector3(side*.037f,.205f,.135f),new Vector3(side*.028f,.145f,.139f)},new[]{new Vector2(.035f,.022f),new Vector2(.008f,.012f)},20,8);
				Profile(head,new[]{new Vector3(side*.079f,.26f,.10f),new Vector3(side*.088f,.26f,.10f)},new[]{new Vector2(.018f,.018f),new Vector2(.014f,.014f)},22,10);
			}
			head.Save("Hen neck beak comb eyes",neck,ArtRoot+"/HenHead.asset",palette);
			foreach(float side in new[]{-1f,1f})
			{
				string key=side<0?"LegL":"LegR";
				var pivot=new GameObject(key).transform;pivot.SetParent(hen,false);pivot.localPosition=new Vector3(side*.092f,.25f,0);
				var leg=new DagestanLandscapeMesh(palette.Length,side<0?903:904);
				Branch(leg,Vector3.zero,new Vector3(0,-.12f,-.028f),.024f,.018f,21);
				Branch(leg,new Vector3(0,-.12f,-.028f),new Vector3(0,-.228f,.015f),.018f,.014f,21);
				for(int j=0;j<3;j++)Branch(leg,new Vector3(0,-.226f,.012f),new Vector3((j-1)*.045f,-.238f,.089f-Mathf.Abs(j-1)*.012f),.012f,.004f,21);
				leg.Save(key+" toes",pivot,ArtRoot+"/Hen"+key+".asset",palette);
			}
			string path="Assets/Animations/AuthoredHen.controller";
			var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
			if(controller==null)
			{
				controller=AnimatorController.CreateAnimatorControllerAtPath(path);
				foreach(string param in new[]{"Walk","Eating","Ready"})controller.AddParameter(param,AnimatorControllerParameterType.Bool);
				var m=controller.layers[0].stateMachine;
				var i=m.AddState("Idle");i.motion=HenClip("Idle",1.3f,0,5);m.defaultState=i;
				var w=m.AddState("Walk");w.motion=HenClip("Walk",.58f,28,8);
				var e=m.AddState("Eating");e.motion=HenClip("Eating",.68f,0,48);
				Transition(i,w,"Walk",true,"Eating",false);Transition(w,i,"Walk",false);
				Transition(i,e,"Eating",true);Transition(w,e,"Eating",true);Transition(e,i,"Eating",false);
			}
			var animator=hen.gameObject.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
			if(wander!=null){var so=new SerializedObject(wander);so.FindProperty("animator").objectReferenceValue=animator;so.ApplyModifiedPropertiesWithoutUndo();wander.enabled=true;}
			report.Add("Chicken: authored feather/profile mesh with articulated legs and head. Old primitive disabled; CC0 import still preferred.");
		}
		private static AnimationClip HenClip(string key,float seconds,float stride,float peck)
		{
			string path="Assets/Animations/Hen"+key+".anim";
			var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip!=null)return clip;
			clip=new AnimationClip{name="Hen "+key,frameRate=30};
			clip.SetCurve("LegL",typeof(Transform),"localEulerAnglesRaw.x",new AnimationCurve(new Keyframe(0,-stride),new Keyframe(seconds*.5f,stride),new Keyframe(seconds,-stride)));
			clip.SetCurve("LegR",typeof(Transform),"localEulerAnglesRaw.x",new AnimationCurve(new Keyframe(0,stride),new Keyframe(seconds*.5f,-stride),new Keyframe(seconds,stride)));
			clip.SetCurve("Head",typeof(Transform),"localEulerAnglesRaw.x",new AnimationCurve(new Keyframe(0,0),new Keyframe(seconds*.5f,peck),new Keyframe(seconds,0)));
			var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
			AssetDatabase.CreateAsset(clip,path);return clip;
		}
	}
}
