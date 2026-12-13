using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private const string LogoPath="Assets/UI/ValleySkin/Logo_DagestanValley.png";

		// Choose foreground from the actual surface, not from its previous
		// foreground color. Known skin artwork may be light despite a white tint.
		private static bool ResolveTextContrast(TMP_Text text)
		{
			bool oldLight=text.color.grayscale>.60f;
			bool? darkSurface=null;
			if(text.name=="Coins"||text.name=="Caption")darkSurface=false;
			else if(text.name=="Gain"||text.name=="Location"||text.name=="Notice text"||text.name=="Next step")darkSurface=true;

			if(!darkSurface.HasValue)
			{
				for(var parent=text.transform.parent;parent!=null;parent=parent.parent)
				{
					var image=parent.GetComponent<Image>();
					if(image==null||!image.enabled||image.color.a<.5f)continue;
					string key=image.sprite!=null?image.sprite.name:"";
					if(key=="Hud"||key=="Panel"||key=="Slot"||key=="ReferencePanelV2")
					{
						// ReferencePanelV2 is also used on dark tinted surfaces.
						darkSurface=key=="ReferencePanelV2"&&image.color.grayscale<.5f;
						break;
					}
					if(key=="Primary"||key=="Header"){darkSurface=true;break;}
					if(image.sprite==null||image.type==Image.Type.Sliced)
					{
						darkSurface=image.color.grayscale<.50f;
						break;
					}
				}
			}
			bool light=darkSurface??oldLight;
			if(light&&!oldLight)text.color=Cream;
			else if(!light&&oldLight)text.color=Ink;
			if(text.name=="Coins")text.color=new Color32(81,49,26,255);
			return light;
		}

		private static void ApplyMenuLogo(Transform root)
		{
			var panel=root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t=>t.name=="Menu panel");
			if(panel==null)return;
			var sprite=ReferenceSprite("Logo_DagestanValley");
			if(sprite==null)throw new FileNotFoundException("Menu logo sprite missing",LogoPath);

			// Remove the two obsolete visual objects; the save summary remains
			// a normal localized TMP label and retains its controller reference.
			foreach(string key in new[]{"Emblem","Game title"})
			{
				var old=panel.Find(key);
				if(old!=null)Object.DestroyImmediate(old.gameObject);
			}
			var r=panel.Find("Dagestan Valley logo") as RectTransform;
			if(r==null)r=Rect("Dagestan Valley logo",panel,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-151),new Vector2(680,265));
			r.anchorMin=r.anchorMax=new Vector2(.5f,1);
			r.pivot=new Vector2(.5f,.5f);
			r.anchoredPosition=new Vector2(0,-151);
			r.sizeDelta=new Vector2(680,265);
			var image=r.GetComponent<Image>();
			if(image==null)image=r.gameObject.AddComponent<Image>();
			image.sprite=sprite;
			image.type=Image.Type.Simple;
			image.preserveAspect=true;
			image.color=Color.white;
			image.raycastTarget=false;
			r.SetAsFirstSibling();
			report.Add("Menu: original transparent 900x350 logo, replacing TMP title and separate emblem.");
		}

		private static Sprite SliderCapsule(bool rim)
		{
			string path="Assets/UI/ValleySkin/"+(rim?"SliderCapsuleRim":"SliderCapsuleTrack")+".png";
			if(!File.Exists(path))
			{
				const int w=96,h=24;
				var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
				for(int y=0;y<h;y++)for(int x=0;x<w;x++)
				{
					float dx=Mathf.Max(0,Mathf.Abs(x-(w-1)*.5f)-(w-h)*.5f);
					float dy=y-(h-1)*.5f;
					float distance=Mathf.Sqrt(dx*dx+dy*dy);
					float outer=Mathf.Clamp01(12f-distance);
					float inner=Mathf.Clamp01(10.5f-distance);
					Color c=rim?new Color(.49f,.36f,.21f,outer*(1-inner)):new Color(.80f,.71f,.55f,outer);
					tex.SetPixel(x,y,c);
				}
				tex.Apply();
				File.WriteAllBytes(path,tex.EncodeToPNG());
				Object.DestroyImmediate(tex);
			}
			AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
			var importer=AssetImporter.GetAtPath(path) as TextureImporter;
			if(importer==null)throw new IOException("Unable to import "+path);
			if(importer.textureType!=TextureImporterType.Sprite||importer.spriteBorder.x!=12||importer.mipmapEnabled)
			{
				var settings=new TextureImporterSettings();
				importer.ReadTextureSettings(settings);
				settings.spriteMeshType=SpriteMeshType.FullRect;
				importer.SetTextureSettings(settings);
				importer.textureType=TextureImporterType.Sprite;
				importer.spriteImportMode=SpriteImportMode.Single;
				importer.spriteBorder=new Vector4(12,0,12,0);
				importer.spritePixelsPerUnit=100;
				importer.alphaIsTransparency=true;
				importer.mipmapEnabled=false;
				importer.wrapMode=TextureWrapMode.Clamp;
				importer.textureCompression=TextureImporterCompression.Uncompressed;
				importer.SaveAndReimport();
			}
			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}

		private static void PolishSlider(Slider slider)
		{
			if(slider.transform.Find("Polished track")!=null)return;
			float value=slider.value;
			// Keep the Slider component and its event references. This also
			// migrates the settings sliders in an already authored MainMenu.
			slider.fillRect=null;
			slider.handleRect=null;
			slider.targetGraphic=null;
			foreach(string key in new[]{"Track","Fill area","Handle area"})
			{
				var child=slider.transform.Find(key);
				if(child!=null)Object.DestroyImmediate(child.gameObject);
			}
			var hit=slider.GetComponent<Image>();
			if(hit==null)hit=slider.gameObject.AddComponent<Image>();
			hit.sprite=null;
			hit.color=new Color(1,1,1,0);
			hit.raycastTarget=true;

			// Shared horizontal bounds: 21 px of room for the circular handle
			// at both ends. The fill has no separate padding or rounded cap.
			var track=Rect("Polished track",slider.transform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-42,-36));
			var bg=track.gameObject.AddComponent<Image>();
			bg.sprite=SliderCapsule(false);
			bg.type=Image.Type.Sliced;
			bg.color=Color.white;
			bg.raycastTarget=false;
			var mask=track.gameObject.AddComponent<Mask>();
			mask.showMaskGraphic=true;

			// Slider moves the fill's right anchor. Stencil clipping uses the
			// exact same silhouette as the background, including at 0 and 1.
			var fill=Rect("Fill",track,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
			var fillImage=fill.gameObject.AddComponent<Image>();
			fillImage.type=Image.Type.Simple;
			fillImage.color=new Color32(116,162,72,255);
			fillImage.raycastTarget=false;

			var rim=Rect("Track outline",slider.transform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-42,-36));
			var rimImage=rim.gameObject.AddComponent<Image>();
			rimImage.sprite=SliderCapsule(true);
			rimImage.type=Image.Type.Sliced;
			rimImage.raycastTarget=false;

			var handleArea=Rect("Handle area",slider.transform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-42,0));
			var handle=Rect("Handle",handleArea,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(42,42));
			var handleImage=handle.gameObject.AddComponent<Image>();
			handleImage.sprite=SliderThumb();
			handleImage.preserveAspect=true;
			handleImage.raycastTarget=true;
			slider.direction=Slider.Direction.LeftToRight;
			slider.fillRect=fill;
			slider.handleRect=handle;
			slider.targetGraphic=handleImage;
			slider.SetValueWithoutNotify(value);
			EditorUtility.SetDirty(slider);
		}
	}
}
