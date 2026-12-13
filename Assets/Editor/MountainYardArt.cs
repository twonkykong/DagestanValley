using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DagestanValley.Animals;
using DagestanValley.Farming;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	/// <summary>One-time authoring command. Produces regular scene objects, meshes,
	/// materials, prefab instances and Animator assets. No runtime scene generator.</summary>
	public static partial class MountainYardArt
	{
		private const string ScenePath = "Assets/Scenes/FarmWorld.unity";
		private const string ArtRoot = "Assets/Models/Environment/MountainYardV5";
		private const string MatRoot = "Assets/Materials/MountainYardV5";
		private const string GeneratedName = "Mountain Yard Art";
		private static Material[] palette;
		private static string[] models;
		private static readonly List<string> report = new List<string>();

		[MenuItem("Dagestan Valley/Art/2. Build Mountain Yard from local assets")]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
			if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
			var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
			var plots = Object.FindObjectsOfType<CropPlot>(true).Where(p => p.Zone == DagestanValley.Core.ZoneId.Yard).OrderBy(p=>p.Id).ToArray();
			var pen = Object.FindObjectsOfType<AnimalPen>(true).FirstOrDefault(p => p.Id == DagestanValley.Core.AnimalId.Chicken);
			var camera = Camera.main;
			var world = scene.GetRootGameObjects().FirstOrDefault(o =>
				o.name.StartsWith("Mountain Yard", StringComparison.Ordinal) && o.name != GeneratedName);
			if (world == null || plots.Length != 2 || pen == null || camera == null)
			{
				Debug.LogError("Mountain Yard art command: expected first vertical slice. No scene changes saved.");
				return;
			}

			report.Clear();
			EnsureFolders();
			try
			{
				ConfigureUrp();
				palette = CreatePalette();
				terrainGrids.Clear();
				models = Directory.Exists(ArtAssetInstaller.AssetRoot)
					? Directory.GetFiles(ArtAssetInstaller.AssetRoot, "*", SearchOption.AllDirectories)
						.Select(p => p.Replace('\\', '/')).Where(p => IsModel(p)).OrderBy(p => p).ToArray()
					: Array.Empty<string>();

				Transform old = world.transform.Find(GeneratedName);
				if (old != null) Object.DestroyImmediate(old.gameObject);
				var art = new GameObject(GeneratedName).transform;
				art.SetParent(world.transform, false);

				ArrangeHeroYard(world.transform,plots,pen);
				CreateLandscape(art);
				CreateHouse(art);
				ReferenceDetails(art);
				CreatePathsAndTerraces(art);
				// One curated foliage pass in PolishAndExpand; no overlapping duplicate trees.
				CreateProps(art);
				DressHeroYard(art);

				// Replace only decorative children. Gameplay roots, IDs, colliders and
				// GameManager references remain exactly where they were.
				foreach (string name in new[] { "Grass terrace", "Stone house", "Flat roof", "House door", "Stone path" })
				{
					Transform legacy = world.transform.Find(name);
					if (legacy != null) legacy.gameObject.SetActive(false);
				}

				foreach (var plot in plots) DecoratePlot(plot);
				DecoratePen(pen);
				DecorateChicken(pen);
				DecorateWell(world.transform);
				ConfigureCamera(camera);
				ConfigureLighting(scene.GetRootGameObjects());
				PolishAndExpand(scene, world, art, plots, pen, camera);
				ValidateReferenceWorld(art, camera);

				EditorSceneManager.MarkSceneDirty(scene);
				AssetDatabase.SaveAssets();
				EditorSceneManager.SaveScene(scene);
				CaptureArtPreview(camera);
				report.Add("FarmWorld saved; camera, environment, gameplay links preserved.");
				report.Add("Review Game view and run Q01–Q05 in Play mode; visual/animation acceptance is not automatic.");
				string output = string.Join(Environment.NewLine, report);
				Directory.CreateDirectory("Documentation");
				File.WriteAllText("Documentation/LocalArtBuildReport.txt", output);
				Debug.Log(output);
				Selection.activeGameObject = art.gameObject;
			}
			catch (Exception exception)
			{
				Debug.LogError("Art assembly stopped. Scene not intentionally saved: " + exception);
			}
		}

		private static void EnsureFolders()
		{
			foreach (string path in new[] { ArtRoot, MatRoot, "Assets/Materials/ImportedArt",
				"Assets/Settings", "Assets/Animations", "Assets/Prefabs/Environment", "Assets/Prefabs/Animals" })
				Directory.CreateDirectory(path);
			AssetDatabase.Refresh();
		}

		private static bool IsModel(string path)
		{
			string ext = Path.GetExtension(path).ToLowerInvariant();
			return ext == ".fbx" || ext == ".obj" || ext == ".dae" || ext == ".blend";
		}

		private static void ConfigureUrp()
		{
			const string rendererPath = "Assets/Settings/ValleyRenderer.asset";
			const string pipelinePath = "Assets/Settings/ValleyURP.asset";
			var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
			var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
			if (pipeline == null)
			{
				// Use the package's own editor creation functions, which also load
				// URP's internal shader/texture resources.
				if (renderer != null)
				{
					pipeline = UniversalRenderPipelineAsset.Create(renderer);
				}
				else
				{
					const string builtinPath = "Assets/UniversalRenderer.asset";
					var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(builtinPath);
					if (existing != null)
					{
						pipeline = UniversalRenderPipelineAsset.Create(existing);
					}
					else
					{
						pipeline = UniversalRenderPipelineAsset.Create();
						renderer = pipeline.LoadBuiltinRendererData() as UniversalRendererData;
						if (renderer == null) throw new InvalidOperationException("URP failed to create renderer.");
						string error = AssetDatabase.MoveAsset(builtinPath, rendererPath);
						if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
					}
				}
				AssetDatabase.CreateAsset(pipeline, pipelinePath);
			}
			var settings = new SerializedObject(pipeline);
			SetFloat(settings, "m_ShadowDistance", 85);
			SetFloat(settings,"m_RenderScale",1f);
			SetBool(settings,"m_SupportsHDR",true);
			SetInt(settings, "m_MainLightShadowmapResolution", 4096);
			SetInt(settings, "m_ShadowCascadeCount", 4);
			SetInt(settings, "m_MSAA", 4);
			SetBool(settings, "m_MainLightShadowsSupported", true);
			SetBool(settings, "m_SoftShadowsSupported", true);
			settings.ApplyModifiedPropertiesWithoutUndo();
			GraphicsSettings.defaultRenderPipeline = pipeline;
			int current=QualitySettings.GetQualityLevel();
			for(int q=0;q<QualitySettings.names.Length;q++){QualitySettings.SetQualityLevel(q,false);QualitySettings.renderPipeline=pipeline;}
			QualitySettings.SetQualityLevel(current,true);
			PlayerSettings.colorSpace=ColorSpace.Linear;
			EditorUtility.SetDirty(pipeline);

			// Existing interaction markers and any retained visuals must not become pink.
			foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
			{
				var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
				if (material == null || material.shader == null || material.shader.name != "Dagestan Valley/Preview Color") continue;
				Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
				material.shader = Shader.Find("Universal Render Pipeline/Lit");
				material.SetColor("_BaseColor", color);
				material.SetFloat("_Smoothness", 0.05f);
				EditorUtility.SetDirty(material);
			}
		}

		private static void SetFloat(SerializedObject obj, string name, float value)
		{
			var p = obj.FindProperty(name); if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = value;
		}
		private static void SetInt(SerializedObject obj, string name, int value)
		{
			var p = obj.FindProperty(name); if (p != null && (p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum)) p.intValue = value;
		}
		private static void SetBool(SerializedObject obj, string name, bool value)
		{
			var p = obj.FindProperty(name); if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
		}

		private static Material MaterialAsset(string name, string hex, float smoothness = 0.08f)
		{
			string path = MatRoot + "/" + name + ".mat";
			var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (mat == null)
			{
				mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
				AssetDatabase.CreateAsset(mat, path);
			}
			ColorUtility.TryParseHtmlString("#" + hex, out Color color);
			mat.SetColor("_BaseColor", color);
			mat.SetFloat("_Smoothness", smoothness);
			EditorUtility.SetDirty(mat);
			return mat;
		}

		private static Material[] CreatePalette()
		{
			return new[]
			{
				MaterialAsset("Limestone Warm", "C1A37C"),	// 0–3 masonry
				MaterialAsset("Limestone Honey", "D0B58E"),
				MaterialAsset("Limestone Shadow", "A08D72"),
				MaterialAsset("Limestone Light", "D9C39E"),
				MaterialAsset("Meadow Sage", "708D48"),		// 4–7 foreground
				MaterialAsset("Meadow Olive", "7D9850"),
				MaterialAsset("Meadow Gold", "8AA453"),
				MaterialAsset("Meadow Dark", "557A43"),
				MaterialAsset("Rock Slate", "808D8D"),		// 8–11 landscape
				MaterialAsset("Rock Sand", "A8A18A"),
				MaterialAsset("Distant Ridge", "748FA9"),
				MaterialAsset("Distant Blue", "9DB5C9"),
				MaterialAsset("Walnut", "725037"),			// 12–16 props
				MaterialAsset("Weathered Timber", "A47A4C"),
				MaterialAsset("Window Shadow", "353A34"),
				MaterialAsset("Garden Soil", "67452F"),
				MaterialAsset("Water Turquoise", "568B8E", 0.65f),
				MaterialAsset("Berry Crimson", "9C4148"),
				MaterialAsset("Ivory feathers", "F0E2CB"),
				MaterialAsset("Feather shadow", "C9B89B"),
				MaterialAsset("Comb red", "B83C30"),
				MaterialAsset("Beak and toes", "D39439"),
				MaterialAsset("Dark eye", "332923"),
				MaterialAsset("Wildflowers", "EDC668"),
				MaterialAsset("High ridge snow", "D6E4E7"),
				MaterialAsset("Olive foliage", "4A7035"),
				MaterialAsset("Terracotta pottery", "B46C46"),
				MaterialAsset("Golden straw", "C5A65A"),
				MaterialAsset("Clay red flowers", "B9523D"),
				MaterialAsset("Pale limestone", "E4CDA2"),
				MaterialAsset("Paper", "E6D5AD")
			};
		}

		private static float Noise(float x, float z, float frequency, float shift = 0f)
		{
			return Mathf.PerlinNoise(x * frequency + 35.17f + shift, z * frequency + 21.3f);
		}

		private static float NearHeight(float x,float z)
		{
			float edge=Mathf.Max(Mathf.Abs(x)-12.8f,Mathf.Abs(z)-11.8f);
			float slope=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,12,edge));
			return -.055f-slope*(1.9f+3.1f*Noise(x,z,.095f));
		}

		private static float Bell(float value,float center,float width)
		{
			float d=(value-center)/width;return Mathf.Exp(-d*d);
		}

		private static float ValleyChannel(float z)
		{
			return 5.8f+4.4f*Mathf.Sin(z*.046f)+1.4f*Mathf.Sin(z*.137f);
		}

		private static float MountainHeight(float x,float z)
		{
			// A sculpted V-shaped ravine. Heights are relative to the camera's
			// projected horizon, rather than a stack of arbitrary Perlin hills.
			float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11.8f,19,z));
			float channel=ValleyChannel(z);
			float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,15f,Mathf.Abs(x-channel)));
			float jagged=.65f*Noise(x,z,.072f,8)+.25f*Noise(x,z,.17f,3)+.10f*Noise(x,z,.31f);
			float left=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,9,channel-x));
			float near=Bell(z,25+3*Mathf.Sin(x*.11f),7.5f)*(7+4*jagged+left*2.7f)*bank;
			float mid=Bell(z,49+5*Mathf.Sin(x*.07f+1.6f),12f)*(11+4*jagged)*Mathf.Lerp(.30f,1,bank);
			float far=Bell(z,80+7*Mathf.Sin(x*.066f-.7f),15f)*(14+5*jagged);
			float last=Bell(z,114+5*Mathf.Sin(x*.065f),18f)*(16+4*jagged);
			float ridge=Mathf.Max(Mathf.Max(near,mid),Mathf.Max(far,last));
			float floor=-.72f*(z-10)-5.9f;
			return Mathf.Lerp(NearHeight(x,z),floor+ridge+(Noise(x,z,.22f)-.5f)*.65f*bank,blend);
		}

		private static float SurfaceHeight(float x,float z,string key)
		{
			float h=z>11.8f?MountainHeight(x,z):NearHeight(x,z);
			if(key=="Terraces"&&Mathf.Abs(x)<12.8f)h-=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.9f,1.9f,Mathf.Abs(z-5.3f))))*.42f;
			return h;
		}

		private static void ContinuousTerrain(Transform parent,string key)
		{
			BuildPaintedTerrain(parent,key);
		}

		private static void CreateLandscape(Transform parent)
		{
			ContinuousTerrain(parent,"Yard");

			var terraces = new DagestanLandscapeMesh(palette.Length, 651);
			terraces.Wall(new Vector3(-11,0,-9), new Vector3(11,0,-9), -1.35f, 1.35f, 0.65f, 0);
			terraces.Wall(new Vector3(-11,0,-9), new Vector3(-11,0,9), -1.15f, 1.15f, 0.65f, 0);
			terraces.Wall(new Vector3(11,0,-9), new Vector3(11,0,9), -1.15f, 1.15f, 0.65f, 0);
			terraces.Wall(new Vector3(-15,0,-13), new Vector3(15,0,-13), -2.9f, 0.9f, 0.65f, 0);
			terraces.Save("Dry stone retaining walls", parent, ArtRoot + "/RetainingWalls.asset", palette);
			report.Add("Authored mesh assets: terraced ground, ridged mountain terrain, stone retaining walls.");
		}

		private static void CreateHouse(Transform parent)
		{
			// Wide flat-roofed stone house, recessed openings and individual masonry
			// in combined meshes, rather than a visible cube placeholder.
			var house = new GameObject("Aul stone house").transform;
			house.SetParent(parent, false);
			house.localPosition = new Vector3(-7.0f,0,4.3f);
			house.localScale=new Vector3(1.13f,.82f,1.12f);
			var walls = new DagestanLandscapeMesh(palette.Length, 934);
			Vector3 l = new Vector3(-2.6f,0,-1.7f), r = new Vector3(2.6f,0,-1.7f);
			Vector3 lb = new Vector3(-2.6f,0,1.7f), rb = new Vector3(2.6f,0,1.7f);
			walls.Wall(l, lb, 0, 4.4f, 0.42f, 0);
			walls.Wall(r, rb, 0, 4.4f, 0.42f, 0);
			walls.Wall(lb, rb, 0, 4.4f, 0.42f, 0);
			// Ground floor front with doorway between x=-0.65 and +0.65.
			walls.Wall(l, new Vector3(-0.65f,0,-1.7f), 0, 2.05f, 0.42f, 0);
			walls.Wall(new Vector3(0.65f,0,-1.7f), r, 0, 2.05f, 0.42f, 0);
			walls.Wall(l, r, 2.05f, 0.55f, 0.42f, 0);
			// Upper windows remain recessed in the front elevation.
			walls.Wall(l, r, 2.6f, 0.55f, 0.42f, 0);
			foreach (var range in new[] { new Vector2(-2.6f,-1.9f), new Vector2(-0.95f,0.95f), new Vector2(1.9f,2.6f) })
				walls.Wall(new Vector3(range.x,0,-1.7f), new Vector3(range.y,0,-1.7f), 3.15f, 0.9f, 0.42f, 0);
			walls.Wall(l, r, 4.05f, 0.35f, 0.42f, 0);
			walls.Wall(l, r, 4.4f, 0.45f, 0.35f, 0);
			walls.Wall(lb, rb, 4.4f, 0.45f, 0.35f, 0);
			walls.Wall(l, lb, 4.4f, 0.45f, 0.35f, 0);
			walls.Wall(r, rb, 4.4f, 0.45f, 0.35f, 0);
			walls.Stone(new Vector3(0,4.35f,0), new Vector3(5.5f,0.24f,3.8f),0,1);
			walls.Stone(new Vector3(0,2.03f,-1.93f), new Vector3(1.6f,0.19f,0.26f),0,3);
			walls.Stone(new Vector3(0,0.13f,-2.05f), new Vector3(1.65f,0.26f,0.68f),0,2);
			walls.Wall(new Vector3(-1.85f,0,.7f),new Vector3(-.95f,0,.7f),4.4f,1.10f,.78f,0);
			walls.Stone(new Vector3(-1.40f,5.48f,.7f),new Vector3(1.12f,.18f,1.05f),0,3);
			walls.Stone(new Vector3(0,4.36f,0),new Vector3(5.83f,.18f,4.05f),0,3,.035f);
			walls.Save("Masonry and parapet", house, ArtRoot + "/HouseMasonry.asset", palette);

			var joinery = new DagestanLandscapeMesh(palette.Length, 537);
			for (int i = 0; i < 7; i++)
				joinery.Stone(new Vector3(-0.55f+i*0.18f,1.025f,-1.57f), new Vector3(0.17f,2.05f,0.10f),0, i%2==0?12:13,0.015f);
			joinery.Stone(new Vector3(0,0.35f,-1.65f), new Vector3(1.24f,0.13f,0.12f),0,12,0.02f);
			joinery.Stone(new Vector3(0,1.75f,-1.65f), new Vector3(1.24f,0.13f,0.12f),0,12,0.02f);
			foreach (float x in new[] { -1.43f, 1.43f })
			{
				joinery.Stone(new Vector3(x,3.6f,-1.52f), new Vector3(0.91f,0.92f,0.10f),0,14,0.025f);
				joinery.Stone(new Vector3(x,3.6f,-1.64f), new Vector3(0.09f,0.92f,0.13f),0,12,0.02f);
				joinery.Stone(new Vector3(x,3.60f,-1.64f), new Vector3(0.95f,0.09f,0.13f),0,12,0.02f);
			}
			joinery.Save("Recessed timber door and windows", house, ArtRoot + "/HouseJoinery.asset", palette);
			report.Add("Authored two-floor limestone house with masonry, flat roof, parapet and recessed openings.");
		}

		private static void CreatePathsAndTerraces(Transform parent)
		{
			var paths=new DagestanLandscapeMesh(palette.Length,348);
			Pave(paths,new[]{new Vector2(-1.2f,-10.7f),new Vector2(-2.2f,-7.2f),new Vector2(-3.8f,-3.8f),new Vector2(-5.7f,.5f),new Vector2(-6.9f,1.1f)},1.85f);
			Pave(paths,new[]{new Vector2(-3.8f,-3.8f),new Vector2(.5f,-4.2f),new Vector2(4.5f,-3.8f),new Vector2(4.8f,1.0f)},1.55f);
			Pave(paths,new[]{new Vector2(-5.7f,.5f),new Vector2(-2.5f,2.4f),new Vector2(.1f,3.8f)},1.3f);
			paths.Save("Irregular limestone paving",parent,ArtRoot+"/Paving.asset",palette);
			var walls=new DagestanLandscapeMesh(palette.Length,93);
			walls.Wall(new Vector3(-11,0,-9.6f),new Vector3(-2.3f,0,-9.6f),-.08f,1.00f,.62f,0);
			walls.Wall(new Vector3(.1f,0,-9.6f),new Vector3(11,0,-9.6f),-.08f,1.00f,.62f,0);
			walls.Wall(new Vector3(-11,0,-9.6f),new Vector3(-11,0,9.2f),-.08f,.96f,.62f,0);
			walls.Wall(new Vector3(11,0,-9.6f),new Vector3(11,0,9.2f),-.08f,.96f,.62f,0);
			foreach(float x in new[]{-10.7f,-7.8f,-4.9f,-2.3f,.1f,3.8f,7.3f,10.7f})
				walls.Stone(new Vector3(x,.66f,-9.6f),new Vector3(.42f,1.40f,.48f),0,12,.06f);
			for(int i=0;i<12;i++)
			{
				float x=-10.3f+i*1.86f;
				walls.Stone(new Vector3(x,.52f,9.0f),new Vector3(.19f,1.1f,.19f),0,12,.025f);
				if(i<11)for(int rail=0;rail<2;rail++)
					walls.Stone(new Vector3(x+.93f,.30f+rail*.38f,9.0f),new Vector3(1.86f,.13f,.13f),0,13,.025f);
			}
			walls.Save("Courtyard low walls and timber boundary",parent,ArtRoot+"/CourtyardWalls.asset",palette);
		}

		private static string Compact(string value) => Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]", "");

		private static string FindModel(string pack, params string[] names)
		{
			var candidates = models.Where(p => p.IndexOf("/" + pack + "/", StringComparison.OrdinalIgnoreCase) >= 0);
			foreach (string name in names)
			{
				string key = Compact(name);
				string exact = candidates.FirstOrDefault(p => Compact(Path.GetFileNameWithoutExtension(p)) == key);
				if (exact != null) return exact;
				string partial = candidates.FirstOrDefault(p => Compact(Path.GetFileNameWithoutExtension(p)).Contains(key));
				if (partial != null) return partial;
			}
			return null;
		}

		private static GameObject Place(string path, Transform parent, string name, Vector3 position, float height, float yaw)
		{
			if (string.IsNullOrEmpty(path)) return null;
			var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			if (asset == null) return null;
			var wrapper = new GameObject(name);
			wrapper.transform.SetParent(parent, false);
			wrapper.transform.localPosition = position;
			var instance = PrefabUtility.InstantiatePrefab(asset, wrapper.transform) as GameObject;
			if (instance == null)
			{
				Object.DestroyImmediate(wrapper);
				return null;
			}
			instance.transform.localPosition = Vector3.zero;
			instance.transform.localRotation = Quaternion.identity;
			var renderers = instance.GetComponentsInChildren<Renderer>(true);
			if (renderers.Length == 0)
			{
				Object.DestroyImmediate(wrapper);
				return null;
			}
			Bounds bounds = renderers[0].bounds;
			foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
			float factor = height / Mathf.Max(0.01f, bounds.size.y);
			if (!float.IsNaN(factor) && !float.IsInfinity(factor))
			{
				instance.transform.localScale *= factor;
				bounds = renderers[0].bounds;
				foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
				Vector3 offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
				instance.transform.position += wrapper.transform.position - offset;
			}
			wrapper.transform.localRotation = Quaternion.Euler(0,yaw,0);
			foreach (var renderer in renderers)
				renderer.sharedMaterials = renderer.sharedMaterials.Select(ConvertMaterial).ToArray();
			foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
			return wrapper;
		}

		private static Material ConvertMaterial(Material original)
		{
			if (original == null) return palette[1];
			if (original.shader != null && original.shader.name.StartsWith("Universal Render Pipeline/")) return original;
			if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(original, out string guid, out long id))
				return palette[1];
			string path = "Assets/Materials/ImportedArt/" + guid + "_" + id + ".mat";
			var material = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (material != null) return material;
			material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = original.name };
			Color c = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") :
				original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
			material.SetColor("_BaseColor", c);
			Texture texture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") :
				original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
			if (texture != null) material.SetTexture("_BaseMap",texture);
			if (original.HasProperty("_BumpMap") && original.GetTexture("_BumpMap") != null)
			{
				material.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
				material.EnableKeyword("_NORMALMAP");
			}
			material.SetFloat("_Smoothness",0.08f);
			string n = original.name.ToLowerInvariant();
			if (texture != null && (n.Contains("leaf") || n.Contains("leaves") || n.Contains("grass") || n.Contains("foliage")))
			{
				material.SetFloat("_AlphaClip",1);
				material.SetFloat("_Cutoff",0.45f);
				material.SetFloat("_Cull",0);
				material.EnableKeyword("_ALPHATEST_ON");
				material.renderQueue = (int)RenderQueue.AlphaTest;
			}
			AssetDatabase.CreateAsset(material,path);
			return material;
		}

		private static void PopulateNature(Transform art)
		{
			string a = FindModel("Nature","OakTree","TreeOak","Oak","Tree1","Tree");
			string b = FindModel("Nature","BirchTree","TreeBirch","Birch","Tree2","Tree");
			string c = FindModel("Nature","PineTree","TreePine","Pine","Tree3","Tree");
			string rock = FindModel("Nature","Rock1","Rock","Boulder");
			string bush = FindModel("Nature","Bush1","Bush","Shrub");
			string grass = FindModel("Nature","Grass1","Grass");
			var spots = new[]
			{
				new Vector3(-9.1f,0,4.5f),new Vector3(-8.1f,0,8.4f),
				new Vector3(-1.8f,0,7.7f),new Vector3(5.7f,0,6.3f),
				new Vector3(9.4f,0,8.0f),new Vector3(9.6f,0,3.7f),
				new Vector3(-10.0f,0,-2.9f),new Vector3(10.3f,0,-4.5f),
				new Vector3(2.0f,0,9.1f),new Vector3(-10.5f,0,8.2f)
			};
			int placed = 0;
			for (int i = 0; i < spots.Length; i++)
			{
				string path = i % 3 == 0 ? a : i % 3 == 1 ? b : c;
				if (Place(path, art, "Imported tree " + i, spots[i], 3.0f + i%3*0.65f, i*37) != null) placed++;
			}
			var rng = new System.Random(861);
			for (int i = 0; i < 44; i++)
			{
				float x = (float)rng.NextDouble()*19f-9.5f;
				float z = (float)rng.NextDouble()*16f-7f;
				if (Mathf.Abs(x) < 7.3f && z > -5.8f && z < 5.5f) continue;
				string path = i%5==0 ? rock : i%3==0 ? bush : grass;
				if (Place(path,art,"Imported meadow detail "+i,new Vector3(x,0,z),i%5==0?0.65f:i%3==0?0.75f:0.23f,i*51) != null) placed++;
			}
			report.Add("Imported tree/rock/foliage instances: " + placed + ". " + (placed == 0 ? "Nature archive missing or model names not matched." : "Check texture and scale in Game view."));
		}

		private static void CreateProps(Transform art)
		{
			int count = 0;
			foreach (var item in new[]
			{
				new { key="Barrel", p=new Vector3(-2.7f,0,3.7f),h=0.85f,y=14f },
				new { key="Crate", p=new Vector3(-7.3f,0,2.7f),h=0.65f,y=22f },
				new { key="Pot", p=new Vector3(-3.9f,0,2.8f),h=0.55f,y=12f },
				new { key="Basket", p=new Vector3(-2.8f,0,-0.5f),h=0.40f,y=46f },
				new { key="Bench", p=new Vector3(6.7f,0,4.1f),h=0.8f,y=90f }
			})
				if (Place(FindModel("Props",item.key),art,"Imported "+item.key,item.p,item.h,item.y) != null) count++;
			report.Add("Imported decorative props: " + count + ".");
		}

		private static void DecoratePlot(CropPlot plot)
		{
			Transform root = plot.transform;
			Transform existing = root.Find("Stone plot border");
			if (existing != null) Object.DestroyImmediate(existing.gameObject);
			var border = new DagestanLandscapeMesh(palette.Length, 73);
			border.Wall(new Vector3(-1.16f,0,-1.08f),new Vector3(1.16f,0,-1.08f),0,0.24f,0.18f,0);
			border.Wall(new Vector3(-1.16f,0,1.08f),new Vector3(1.16f,0,1.08f),0,0.24f,0.18f,0);
			border.Wall(new Vector3(-1.16f,0,-1.08f),new Vector3(-1.16f,0,1.08f),0,0.24f,0.18f,0);
			border.Wall(new Vector3(1.16f,0,-1.08f),new Vector3(1.16f,0,1.08f),0,0.24f,0.18f,0);
			border.Save("Stone plot border",root,ArtRoot+"/PlotBorder.asset",palette);
			var soil=root.Find("Soil");
			if(soil!=null&&soil.TryGetComponent<Renderer>(out var soilRenderer))soilRenderer.sharedMaterial=palette[15];
			var furrows=root.Find("Cultivated earth");if(furrows!=null)Object.DestroyImmediate(furrows.gameObject);
			var earth=new DagestanLandscapeMesh(palette.Length,91);
			for(int j=0;j<5;j++)
				earth.Stone(new Vector3(-.84f+j*.42f,.185f,0),new Vector3(.30f,.065f,1.83f),0,15,.10f);
			earth.Save("Cultivated earth",root,ArtRoot+"/PlotFurrows.asset",palette);

			var paths = new[] { FindModel("Crops","Wheat1","Wheat01"),
				FindModel("Crops","Wheat3","Wheat03"), FindModel("Crops","Wheat4","Wheat04","WheatCrop") };
			for (int stage = 0; stage < 3; stage++)
			{
				Transform stageRoot = root.Find("Wheat - Stage " + (stage+1));
				if (stageRoot == null || paths[stage] == null) continue;
				Transform previous = stageRoot.Find("Imported wheat");
				if (previous != null) Object.DestroyImmediate(previous.gameObject);
				var imported = new GameObject("Imported wheat").transform;
				imported.SetParent(stageRoot,false);
				int count = 0;
				for (int i = 0; i < 6; i++)
					if (Place(paths[stage],imported,"Plant "+i,new Vector3(-0.65f+i%3*0.65f,0.24f,-0.42f+i/3*0.84f),
						new[] { 0.18f,0.4f,0.70f }[stage],i*32) != null) count++;
				if (count > 0)
				{
					foreach (Transform child in stageRoot)
						if (child != imported) child.gameObject.SetActive(false);
					report.Add(plot.Id + ": imported wheat stage " + (stage+1) + " from " + Path.GetFileName(paths[stage]));
				}
				else Object.DestroyImmediate(imported.gameObject);
			}
			if (paths.Any(p => p == null)) report.Add(plot.Id + ": one or more wheat stage models not matched; original stage retained.");
		}

		private static void DecoratePen(AnimalPen pen)
		{
			var root = pen.transform;
			var old = root.Find("Detailed coop and enclosure");
			if (old != null) Object.DestroyImmediate(old.gameObject);
			var mesh = new DagestanLandscapeMesh(palette.Length, 411);
			// Picket enclosure, two horizontal rails, vertical posts and a
			// sheltered wooden coop with a pitched roof. Combined mesh.
			for (int side=0; side<4; side++)
			{
				bool alongX = side < 2;
				float fixedAxis = side%2==0 ? -1.5f : 1.5f;
				for (int i=0; i<9; i++)
				{
					float t = -1.55f + i*0.3875f;
					var p = alongX ? new Vector3(t,0.42f,fixedAxis) :
						new Vector3(fixedAxis,0.42f,t);
					mesh.Stone(p,new Vector3(0.13f,0.84f,0.13f),0,i%3==0?13:12,0.025f);
				}
				for (int i=0; i<2; i++)
				{
					var p = alongX ? new Vector3(0,0.26f+i*0.35f,fixedAxis) :
						new Vector3(fixedAxis,0.26f+i*0.35f,0);
					mesh.Stone(p, new Vector3(3.2f,0.10f,0.10f),alongX?0:90,13,0.02f);
				}
			}
			// Coop is behind the walking area, so the existing animal bounds stay clear.
			float cx=0.0f, cz=2.25f;
			mesh.Wall(new Vector3(-1.0f,0,cz-0.65f),new Vector3(1.0f,0,cz-0.65f),0,0.30f,0.26f,0);
			for (int i=0; i<10; i++)
			{
				float x = -0.9f + i*0.2f;
				if (i<3 || i>6)
					mesh.Stone(new Vector3(x,0.79f,cz-0.65f),new Vector3(0.19f,0.98f,0.11f),0,i%2==0?12:13,0.015f);
				mesh.Stone(new Vector3(x,0.79f,cz+0.65f),new Vector3(0.19f,0.98f,0.11f),0,i%2==0?12:13,0.015f);
			}
			foreach (float x in new[]{-1.0f,1.0f})
			for (int i=0;i<7;i++)
				mesh.Stone(new Vector3(x,0.79f,cz-0.6f+i*0.2f),new Vector3(0.11f,0.98f,0.19f),0,i%2==0?12:13,0.015f);
			mesh.Stone(new Vector3(cx,1.22f,cz-0.66f),new Vector3(2.1f,0.15f,0.18f),0,12,0.025f);
			// Each roof strip is an actual sloped quad with visible seams.
			for (int i=0;i<12;i++)
			{
				float x0=-1.24f+i*0.205f, x1=x0+0.195f;
				Vector3 ridgeA=new Vector3(x0,1.93f,cz),ridgeB=new Vector3(x1,1.93f,cz);
				Vector3 frontA=new Vector3(x0,1.34f,cz-0.91f),frontB=new Vector3(x1,1.34f,cz-0.91f);
				Vector3 backA=new Vector3(x0,1.34f,cz+0.91f),backB=new Vector3(x1,1.34f,cz+0.91f);
				int m=i%3==0?12:13;
				mesh.Triangle(frontA,ridgeA,ridgeB,m);mesh.Triangle(frontA,ridgeB,frontB,m);
				mesh.Triangle(ridgeA,backA,backB,m);mesh.Triangle(ridgeA,backB,ridgeB,m);
			}
			mesh.Stone(new Vector3(0,1.96f,cz),new Vector3(2.52f,0.09f,0.15f),0,12,0.02f);
			// A stone skirt and broad roof define a recognisable farm building.
			mesh.Wall(new Vector3(-1.23f,0,cz-.68f),new Vector3(-1.23f,0,cz+.68f),-.05f,.8f,.28f,0);
			mesh.Wall(new Vector3(1.23f,0,cz-.68f),new Vector3(1.23f,0,cz+.68f),-.05f,.8f,.28f,0);
			mesh.Stone(new Vector3(-.68f,.29f,cz-.88f),new Vector3(.44f,.56f,.46f),0,27,.09f);
			mesh.Save("Detailed coop and enclosure",root,ArtRoot+"/ChickenCoop.asset",palette);
			foreach (Transform child in root)
				if (child.name=="Fence") child.gameObject.SetActive(false);
			report.Add("Chicken enclosure and shelter replaced by combined authored timber/masonry mesh.");
		}

		private static void DecorateChicken(AnimalPen pen)
		{
			var serialized = new SerializedObject(pen);
			var visual = serialized.FindProperty("animalVisual").objectReferenceValue as GameObject;
			if (visual == null) return;
			var wander = visual.GetComponent<AnimalWander>();
			string animalName=pen.Id.ToString();
			string path=pen.Id==DagestanValley.Core.AnimalId.Chicken?FindModel("Chicken","Chicken","Hen"):null;
			if(path==null)path=FindModel("Animals",animalName,animalName+"Animated");
			if(path==null)path=FindAnimalModelAnywhere(animalName);
			if (path == null)
			{
				if(pen.Id==DagestanValley.Core.AnimalId.Chicken) BuildHen(visual,wander);
				else
				{
					foreach(Transform child in visual.transform)child.gameObject.SetActive(false);
					if(wander!=null)wander.enabled=false;
					report.Add(animalName+" model unavailable; old chicken placeholder hidden.");
				}
				return;
			}
			var fallback=visual.transform.Find("Authored hen");
			if(fallback!=null)Object.DestroyImmediate(fallback.gameObject);
			var previous = visual.transform.Find("Imported chicken");
			if (previous != null) Object.DestroyImmediate(previous.gameObject);
			var model = Place(path,visual.transform,"Imported chicken",Vector3.zero,pen.Id==DagestanValley.Core.AnimalId.Cow?1.55f:pen.Id==DagestanValley.Core.AnimalId.Sheep?1.0f:0.55f,0f);
			if (model == null)
			{
				report.Add("Animal import could not be instantiated: "+path);
				if(pen.Id==DagestanValley.Core.AnimalId.Chicken)BuildHen(visual,wander);
				return;
			}
			foreach (Transform child in visual.transform)
				if (child != model.transform) child.gameObject.SetActive(false);
			var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
				.Where(clip => !clip.name.StartsWith("__preview__")).ToArray();
			var idle = clips.FirstOrDefault(clip=>Compact(clip.name).Contains("idle"));
			var walk = clips.FirstOrDefault(clip=>Compact(clip.name).Contains("walk"));
			var eat = clips.FirstOrDefault(clip=>Compact(clip.name).Contains("eat") || Compact(clip.name).Contains("peck"));
			var animator = model.GetComponentInChildren<Animator>(true);
			if(animator==null&&idle!=null&&walk!=null&&model.transform.childCount>0)
				animator=model.transform.GetChild(0).gameObject.AddComponent<Animator>();
			if (animator != null && idle != null && walk != null)
			{
				string controllerPath = "Assets/Animations/"+animalName+"Art.controller";
				var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
				if (controller == null)
				{
					controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
					controller.AddParameter("Walk",AnimatorControllerParameterType.Bool);
					controller.AddParameter("Eating",AnimatorControllerParameterType.Bool);
					controller.AddParameter("Ready",AnimatorControllerParameterType.Bool);
					var sm = controller.layers[0].stateMachine;
					var i = sm.AddState("Idle"); i.motion=idle; sm.defaultState=i;
					var w = sm.AddState("Walk"); w.motion=walk;
					var e = sm.AddState("Eating"); e.motion=eat != null ? eat : idle;
					Transition(i,w,"Walk",true,"Eating",false);
					Transition(w,i,"Walk",false);
					Transition(i,e,"Eating",true);
					Transition(w,e,"Eating",true);
					Transition(e,i,"Eating",false);
				}
				animator.runtimeAnimatorController=controller;
				animator.applyRootMotion=false;
				if (wander != null)
				{
					var so = new SerializedObject(wander);
					so.FindProperty("animator").objectReferenceValue=animator;
					so.ApplyModifiedPropertiesWithoutUndo();
					wander.enabled=true;
				}
				report.Add(animalName+" imported with Idle/Walk controller. Eating clip: " + (eat != null ? eat.name : "missing; idle fallback"));
			}
			else
			{
				if (wander != null) wander.enabled=false; // No sliding without a working walk clip.
				report.Add(animalName+" mesh imported; animation binding incomplete. Imported clips: " + string.Join(", ",clips.Select(clip=>clip.name)));
			}
		}

		private static void Transition(AnimatorState from, AnimatorState to, string parameter, bool value,
			string extra = null, bool extraValue = false)
		{
			var t=from.AddTransition(to); t.hasExitTime=false; t.duration=0.12f;
			t.AddCondition(value?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,parameter);
			if (extra!=null) t.AddCondition(extraValue?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,extra);
		}

		private static void DecorateWell(Transform world)
		{
			var well = world.Find("Well - purchased");
			if (well == null) return;
			var old = well.Find("Masonry well");
			if (old != null) Object.DestroyImmediate(old.gameObject);
			var mesh = new DagestanLandscapeMesh(palette.Length, 621);
			for (int row=0; row<3; row++)
			for (int i=0; i<12; i++)
			{
				float angle=(i+row*0.5f)*Mathf.PI*2/12f;
				mesh.Stone(new Vector3(Mathf.Cos(angle)*0.63f,0.16f+row*0.25f,Mathf.Sin(angle)*0.63f),
					new Vector3(0.33f,0.25f,0.28f),-angle*Mathf.Rad2Deg-90,i%4);
			}
			mesh.Stone(new Vector3(0,0.48f,0),new Vector3(0.91f,0.06f,0.91f),0,16);
			foreach (float x in new[]{-0.8f,0.8f})
				mesh.Stone(new Vector3(x,1.04f,0),new Vector3(0.15f,2.02f,0.15f),0,12,0.03f);
			mesh.Stone(new Vector3(0,1.96f,0),new Vector3(1.9f,0.18f,0.17f),0,13,0.03f);
			WellRoof(mesh);
			var replacement=mesh.Save("Masonry well",well,ArtRoot+"/Well.asset",palette);
			foreach (Transform child in well)
				if (child.gameObject!=replacement) child.gameObject.SetActive(false);
		}

		private static void ConfigureCamera(Camera camera)
		{
			camera.orthographic=true;
			camera.orthographicSize=7.8f;
			camera.transform.position=new Vector3(2.2f,16.7f,-19.8f);
			camera.transform.LookAt(new Vector3(0,.8f,2.4f));
			camera.farClipPlane=185;
			camera.clearFlags=CameraClearFlags.SolidColor;
			camera.backgroundColor=new Color(.58f,.76f,.91f);
			ConfigureValleySky();
		}

		private static void ConfigureLighting(GameObject[] roots)
		{
			var light=roots.SelectMany(o=>o.GetComponentsInChildren<Light>(true))
				.FirstOrDefault(l=>l.type==LightType.Directional);
			if (light==null) light=new GameObject("Sun - warm afternoon").AddComponent<Light>();
			light.type=LightType.Directional;
			light.transform.rotation=Quaternion.Euler(48,-42,0);
			light.color=new Color(1f,.96f,.88f);
			light.intensity=1.65f;
			light.shadowBias=.045f;light.shadowNormalBias=.28f;light.shadowNearPlane=.15f;
			light.shadows=LightShadows.Soft;
			light.shadowStrength=.70f;
			RenderSettings.sun=light;
			RenderSettings.ambientMode=AmbientMode.Trilight;
			RenderSettings.ambientIntensity=1f;
			RenderSettings.ambientSkyColor=new Color(.65f,.73f,.80f);
			RenderSettings.ambientEquatorColor=new Color(.54f,.56f,.45f);
			RenderSettings.ambientGroundColor=new Color(.36f,.39f,.30f);
			RenderSettings.fog=true;
			RenderSettings.fogMode=FogMode.Linear;
			RenderSettings.fogColor=new Color(.62f,.76f,.89f);
			RenderSettings.fogStartDistance=37f;
			RenderSettings.fogEndDistance=165f;
		}
	}
}
