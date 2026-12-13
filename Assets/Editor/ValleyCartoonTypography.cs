using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private const string CartoonFontDir = "Assets/Fonts";
		private const string CartoonAssetPath = "Assets/Settings/ValleyCartoonBold.asset";
		private const string CartoonMaterialsDir = "Assets/Settings/Typography";
		private const string CartoonSourceUrl = "https://raw.githubusercontent.com/google/fonts/main/ofl/balsamiqsans/";
		private const string CartoonChars =
			"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
			"АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" +
			"абвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
			"0123456789 !?.,:;+-−–—…%×·•/\\()[]«»\"'₽→←↑↓№";

		private static Font LoadCartoonSource()
		{
			Directory.CreateDirectory(CartoonFontDir);
			const string source = CartoonFontDir + "/BalsamiqSans-Bold.ttf";
			const string license = CartoonFontDir + "/BalsamiqSans-OFL.txt";
			try
			{
				if(!File.Exists(source))
				{
					var bytes=DownloadFontResource(CartoonSourceUrl+"BalsamiqSans-Bold.ttf");
					var ofl=DownloadFontResource(CartoonSourceUrl+"OFL.txt");
					if(bytes.Length<10000||ofl.Length<500)
						throw new IOException("Unexpected font or license response.");
					File.WriteAllBytes(license,ofl);
					File.WriteAllBytes(source,bytes);
				}
				if(!File.Exists(license))File.WriteAllBytes(license,DownloadFontResource(CartoonSourceUrl+"OFL.txt"));
				AssetDatabase.ImportAsset(source,ImportAssetOptions.ForceSynchronousImport);
				AssetDatabase.ImportAsset(license,ImportAssetOptions.ForceSynchronousImport);
				var result=AssetDatabase.LoadAssetAtPath<Font>(source);
				if(result!=null&&"АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя".All(c=>result.HasCharacter(c)))
					return result;
				throw new InvalidOperationException("The font did not import with the complete Russian alphabet.");
			}
			catch(Exception ex)
			{
				string message="Cartoon font unavailable: "+ex.Message+". Using the previous Cyrillic font with new material styles. Re-run art option 2 or 3 after restoring network access.";
				report.Add(message);
				Debug.LogWarning(message);
				return null;
			}
		}

		private static TMP_FontAsset EnsureCartoonFont(TMP_FontAsset current)
		{
			var source=LoadCartoonSource();
			if(source==null)
			{
				var fallback=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Settings/ValleyNunito.asset")
					?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Settings/ValleyCyrillic.asset") ?? current;
				if(fallback==null)throw new InvalidOperationException("No usable TMP font. Import TMP Essentials and rebuild.");
				if(fallback.atlasPopulationMode==AtlasPopulationMode.Dynamic)fallback.TryAddCharacters(CartoonChars,out _);
				return fallback;
			}

			var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CartoonAssetPath);
			if(asset==null)
			{
				// Fixed Bold TTF instead of a variable-font default weight.
				// Single SDF atlas: every shared style samples the same texture.
				asset=TMP_FontAsset.CreateFontAsset(source,96,12,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,false);
				if(asset==null)throw new InvalidOperationException("TMP could not create the cartoon SDF font.");
				asset.name="Valley Cartoon Bold";
				asset.TryAddCharacters(CartoonChars,out _);
				AssetDatabase.CreateAsset(asset,CartoonAssetPath);
				if(asset.material!=null&&!AssetDatabase.Contains(asset.material))
					AssetDatabase.AddObjectToAsset(asset.material,asset);
				foreach(var texture in asset.atlasTextures)
					if(texture!=null&&!AssetDatabase.Contains(texture))AssetDatabase.AddObjectToAsset(texture,asset);
			}
			asset.TryAddCharacters(CartoonChars,out string missing);
			// Some optional symbols may be absent from the source. Keep a real
			// Cyrillic fallback for those rather than drawing missing-glyph boxes.
			var fallbackFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Settings/ValleyNunito.asset")
				?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Settings/ValleyCyrillic.asset");
			if(fallbackFont!=null&&fallbackFont!=asset)
			{
				if(fallbackFont.atlasPopulationMode==AtlasPopulationMode.Dynamic)fallbackFont.TryAddCharacters(CartoonChars,out _);
				if(asset.fallbackFontAssetTable==null)asset.fallbackFontAssetTable=new List<TMP_FontAsset>();
				if(!asset.fallbackFontAssetTable.Contains(fallbackFont))asset.fallbackFontAssetTable.Add(fallbackFont);
				EditorUtility.SetDirty(fallbackFont);
			}
			const string required="АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789";
			if(required.Any(c=>!asset.HasCharacter(c)))throw new InvalidOperationException("Cartoon atlas is missing a required Russian character or digit.");
			EditorUtility.SetDirty(asset);
			if(asset.atlasTexture!=null)EditorUtility.SetDirty(asset.atlasTexture);
			report.Add("Typography source: "+source.name+"; complete Russian alphabet and digits; SDF 2048, padding 12; optional missing glyphs: "+(string.IsNullOrEmpty(missing)?"none":missing));
			return asset;
		}

		private static Material CartoonPreset(string key,Color outline,float width,float dilate,Color shadow,float offset,float softness)
		{
			if(!AssetDatabase.IsValidFolder(CartoonMaterialsDir))
				AssetDatabase.CreateFolder("Assets/Settings","Typography");
			// Separate cache keys for the real font and any offline fallback:
			// an existing material must never retain an atlas from the old font.
			string fontKey=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(font));
			string path=CartoonMaterialsDir+"/"+key+"_"+fontKey+".mat";
			var material=AssetDatabase.LoadAssetAtPath<Material>(path);
			if(material==null)
			{
				material=new Material(font.material);
				AssetDatabase.CreateAsset(material,path);
			}
			else
			{
				material.shader=font.material.shader;
				material.CopyPropertiesFromMaterial(font.material);
			}
			material.name="Valley "+key;
			if(material.HasProperty("_FaceColor"))material.SetColor("_FaceColor",Color.white);
			if(material.HasProperty("_FaceDilate"))material.SetFloat("_FaceDilate",dilate);
			if(material.HasProperty("_OutlineColor"))material.SetColor("_OutlineColor",outline);
			if(material.HasProperty("_OutlineWidth"))material.SetFloat("_OutlineWidth",width);
			if(width>0)material.EnableKeyword("OUTLINE_ON");else material.DisableKeyword("OUTLINE_ON");
			if(material.HasProperty("_OutlineSoftness"))material.SetFloat("_OutlineSoftness",.025f);
			if(material.HasProperty("_UnderlayColor"))
			{
				material.DisableKeyword("UNDERLAY_INNER");
				material.EnableKeyword("UNDERLAY_ON");
				material.SetColor("_UnderlayColor",shadow);
				material.SetFloat("_UnderlayOffsetX",.035f);
				material.SetFloat("_UnderlayOffsetY",-offset);
				material.SetFloat("_UnderlayDilate",.035f);
				material.SetFloat("_UnderlaySoftness",softness);
			}
			EditorUtility.SetDirty(material);
			return material;
		}

		private static void ApplyCartoonTypography(Transform root,ValleyHUD hud)
		{
			if(font==null||font.material==null)throw new InvalidOperationException("Missing cartoon font material.");
			ApplyMenuLogo(root);
			foreach(var slider in root.GetComponentsInChildren<Slider>(true))PolishSlider(slider);
			var brown=new Color32(91,51,29,255);
			var warmEdge=new Color32(255,236,190,255);
			var shadow=new Color32(63,32,17,150);
			var softShadow=new Color32(107,67,33,65);

			var headingLight=CartoonPreset("Heading_Cream",brown,.16f,.075f,shadow,.19f,.15f);
			var headingDark=CartoonPreset("Heading_Cocoa",warmEdge,.065f,.07f,softShadow,.12f,.18f);
			var buttonLight=CartoonPreset("Button_Cream",brown,.115f,.055f,shadow,.145f,.14f);
			var buttonDark=CartoonPreset("Button_Cocoa",warmEdge,.035f,.055f,softShadow,.075f,.19f);
			var bodyLight=CartoonPreset("Body_Cream",brown,.055f,.025f,shadow,.095f,.19f);
			var bodyDark=CartoonPreset("Body_Cocoa",warmEdge,.0f,.025f,softShadow,.04f,.23f);
			var smallLight=CartoonPreset("Small_Cream",brown,.035f,.02f,shadow,.065f,.20f);
			var smallDark=CartoonPreset("Small_Cocoa",warmEdge,.0f,.025f,new Color(0,0,0,0),0,.20f);

			int count=0;
			bool actualCartoon=AssetDatabase.GetAssetPath(font)==CartoonAssetPath;
			foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))
			{
				string name=text.name;
				bool alreadyStyled=text.fontSharedMaterial!=null&&AssetDatabase.GetAssetPath(text.fontSharedMaterial).StartsWith(CartoonMaterialsDir+"/",StringComparison.Ordinal);
				bool logo=name=="Game title";
				bool heading=logo||name=="Title"||name=="Heading"||name=="Result heading"||name=="Loading status"||name=="Level"||name=="Score";
				bool caption=name=="Caption";
				bool isButton=text.GetComponentInParent<Button>(true)!=null&&!caption&&name=="Label";
				bool counter=name=="Coins"||name=="Quantity"||name=="Gain"||name=="Reward"||name=="Price"||name=="Have / need";
				bool small=name=="Chapter counter"||name=="Quest ID"||name=="Status"||name=="State"||name=="Quest description";
				bool light=ResolveTextContrast(text);

				text.font=font;
				// Avoid artificially doubling the already bold TTF weight.
				if(actualCartoon)text.fontStyle &= ~FontStyles.Bold;
				Material preset=heading||counter?(light?headingLight:headingDark):
					isButton||caption?(light?buttonLight:buttonDark):
					small?(light?smallLight:smallDark):(light?bodyLight:bodyDark);
				text.fontSharedMaterial=preset;

				if(!alreadyStyled)
				{
					float original=text.enableAutoSizing?text.fontSizeMax:text.fontSize;
					float multiplier=heading?1.19f:counter?1.17f:isButton||caption?1.15f:small?1.10f:1.12f;
					float desired=Mathf.Ceil(original*multiplier);
					text.enableAutoSizing=true;
					text.fontSizeMax=desired;
					// Keep autosizing for long quest descriptions and small mobile cards.
					text.fontSizeMin=Mathf.Min(desired,Mathf.Max(12f,original*(small?.60f:.65f)));
					text.fontSize=desired;
					if(caption)text.margin=new Vector4(4,1,4,1);
					else if(isButton)text.margin=new Vector4(8,3,8,3);
					else if(logo)text.margin=new Vector4(8,3,8,3);
					text.characterSpacing=heading?1f:.25f;
					text.lineSpacing=heading?1.5f:2.5f;
					text.extraPadding=true;
				}
				text.UpdateMeshPadding();
				EditorUtility.SetDirty(text);
				count++;
			}
			if(hud!=null)
				SetRefs(hud,new Dictionary<string,Object>{{"cartoonPrimaryAction",buttonLight},{"cartoonSecondaryAction",buttonDark}});
			report.Add("Typography: "+count+" TMP texts styled in "+root.gameObject.scene.name+"; headings, actions, body, counters and compact captions. Font: "+font.name+".");
		}

		private static void RefreshExistingMenuTypography(Scene farm)
		{
			const string menuPath="Assets/Scenes/MainMenu.unity";
			if(!File.Exists(menuPath))return;
			var menu=EditorSceneManager.OpenScene(menuPath,OpenSceneMode.Additive);
			try
			{
				foreach(var obj in menu.GetRootGameObjects())
				{
					if(obj.GetComponentInChildren<Canvas>(true)!=null)ApplyCartoonTypography(obj.transform,null);
				}
				EditorSceneManager.MarkSceneDirty(menu);
				if(!EditorSceneManager.SaveScene(menu))throw new IOException("Unable to save MainMenu typography.");
			}
			finally
			{
				SceneManager.SetActiveScene(farm);
				EditorSceneManager.CloseScene(menu,true);
			}
		}
	}
}
