using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private sealed class TerrainGrid
		{
			public float[] x,z;
			public float[,] y;

			private static int Cell(float[] coordinates,float p)
			{
				int index=Array.BinarySearch(coordinates,p);
				if(index<0)index=~index-1;
				return Mathf.Clamp(index,0,coordinates.Length-2);
			}

			public float Sample(float px,float pz)
			{
				int i=Cell(x,px),j=Cell(z,pz);
				float u=Mathf.InverseLerp(x[i],x[i+1],px),v=Mathf.InverseLerp(z[j],z[j+1],pz);
				float a=y[i,j],b=y[i,j+1],c=y[i+1,j+1],d=y[i+1,j];
				// Exact interpolation of the diagonal used by BuildPaintedTerrain.
				return v>=u?a+(b-a)*v+(c-b)*u:a+(d-a)*u+(c-d)*v;
			}
		}

		private static readonly Dictionary<string,TerrainGrid> terrainGrids=new Dictionary<string,TerrainGrid>();

		private static float GroundSample(string key,float x,float z)
		{
			return terrainGrids.TryGetValue(key,out var grid)?grid.Sample(x,z):SurfaceHeight(x,z,key);
		}

		private static float[] Coordinates(float min,float max)
		{
			var values=new List<float>{min};
			float v=min;
			while(v<max)
			{
				float step=v>=-17&&v<17?.55f:v>=-36&&v<42?1.0f:2.1f;
				v=Mathf.Min(max,v+step);values.Add(v);
			}
			return values.ToArray();
		}

		private static void BuildPaintedTerrain(Transform parent,string key)
		{
			var grid=new TerrainGrid{x=Coordinates(-105,105),z=Coordinates(-65,132)};
			grid.y=new float[grid.x.Length,grid.z.Length];
			int nx=grid.x.Length,nz=grid.z.Length;
			var vertices=new Vector3[nx*nz];var uv=new Vector2[vertices.Length];
			for(int j=0;j<nz;j++)for(int i=0;i<nx;i++)
			{
				float x=grid.x[i],z=grid.z[j],y=SurfaceHeight(x,z,key);
				grid.y[i,j]=y;int index=j*nx+i;vertices[index]=new Vector3(x,y,z);
				uv[index]=new Vector2(Mathf.InverseLerp(-105,105,x),Mathf.InverseLerp(-65,132,z));
			}
			terrainGrids[key]=grid;
			var indices=new int[(nx-1)*(nz-1)*6];int t=0;
			for(int j=0;j<nz-1;j++)for(int i=0;i<nx-1;i++)
			{
				int a=j*nx+i,b=a+nx,c=b+1,d=a+1;
				indices[t++]=a;indices[t++]=b;indices[t++]=c;
				indices[t++]=a;indices[t++]=c;indices[t++]=d;
			}
			string path=ArtRoot+"/"+key+"PaintedTerrain.asset";
			var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if(mesh==null){mesh=new Mesh{name=key+" painted terrain"};AssetDatabase.CreateAsset(mesh,path);}
			else mesh.Clear();
			mesh.indexFormat=vertices.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16;
			mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
			mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);

			string texPath=MatRoot+"/"+key+"GroundColor.png";
			const int size=1024;
			var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
			var pixels=new Color32[size*size];
			for(int j=0;j<size;j++)for(int i=0;i<size;i++)
			{
				float x=Mathf.Lerp(-105,105,i/(float)(size-1)),z=Mathf.Lerp(-65,132,j/(float)(size-1));
				pixels[j*size+i]=GroundColor(key,x,z);
			}
			tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(texPath,tex.EncodeToPNG());Object.DestroyImmediate(tex);
			AssetDatabase.ImportAsset(texPath,ImportAssetOptions.ForceSynchronousImport);
			var importer=AssetImporter.GetAtPath(texPath) as TextureImporter;
			if(importer!=null)
			{
				importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;
				importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;
				importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;
				importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.CompressedHQ;
				importer.SaveAndReimport();
			}
			string materialPath=MatRoot+"/"+key+"PaintedGround.mat";
			var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
			if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,materialPath);}
			mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",.05f);
			mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));mat.SetTextureScale("_BaseMap",Vector2.one);
			EditorUtility.SetDirty(mat);
			var obj=new GameObject(key+" continuous painted ground",typeof(MeshFilter),typeof(MeshRenderer));
			obj.transform.SetParent(parent,false);obj.GetComponent<MeshFilter>().sharedMesh=mesh;
			var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;
			renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
			report.Add(key+" ground: "+vertices.Length+" vertices, "+indices.Length/3+" triangles, 1 submesh, painted albedo.");
		}

		private static Color32 GroundColor(string key,float x,float z)
		{
			float coarse=Noise(x,z,.13f),fine=Noise(x,z,1.8f,4),detail=Noise(x,z,4.8f,7);
			Color grass=key=="Grove"?Color.Lerp(new Color(.23f,.43f,.23f),new Color(.52f,.66f,.32f),coarse):key=="Terraces"?Color.Lerp(new Color(.42f,.57f,.23f),new Color(.72f,.73f,.39f),coarse):Color.Lerp(new Color(.35f,.53f,.20f),new Color(.64f,.70f,.33f),coarse);
			grass*=.94f+.09f*fine+.06f*detail;grass.a=1;
			// The entire playable area is green, independent of elevation,
			// material index, old mesh cache or adjacent zones.
			if(z<17.0f)return grass;
			float slope=Mathf.Max(Mathf.Abs(SurfaceHeight(x+.45f,z,key)-SurfaceHeight(x-.45f,z,key)),
				Mathf.Abs(SurfaceHeight(x,z+.45f,key)-SurfaceHeight(x,z-.45f,key)));
			float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1.55f,slope));
			Color limestone=Color.Lerp(new Color(.46f,.46f,.37f),new Color(.72f,.67f,.54f),Noise(x,z,.28f));
			Color terrain=Color.Lerp(grass,limestone,rock*Mathf.SmoothStep(0,1,Mathf.InverseLerp(17,25,z)));
			float distance=Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,105,z));
			Color blue=Color.Lerp(new Color(.28f,.42f,.59f),new Color(.54f,.64f,.74f),coarse);
			terrain=Color.Lerp(terrain,blue,distance*.93f);
			float projected=SurfaceHeight(x,z,key)+.72f*z;
			float snow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(17.2f,20.2f,projected+fine*.9f))
				*Mathf.SmoothStep(0,1,Mathf.InverseLerp(61,85,z));
			terrain=Color.Lerp(terrain,new Color(.87f,.90f,.91f),snow*.86f);terrain.a=1;
			return terrain;
		}

		private static void ConfigureValleySky()
		{
			string path=MatRoot+"/DaylightSky.mat";
			var shader=Shader.Find("Skybox/Procedural");
			if(shader==null)return;
			var sky=AssetDatabase.LoadAssetAtPath<Material>(path);
			if(sky==null){sky=new Material(shader);AssetDatabase.CreateAsset(sky,path);}
			sky.SetColor("_SkyTint",new Color(.61f,.75f,.91f));sky.SetColor("_GroundColor",new Color(.59f,.69f,.70f));
			sky.SetFloat("_AtmosphereThickness",.85f);sky.SetFloat("_Exposure",1.15f);sky.SetFloat("_SunSize",.025f);
			EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
			if(Camera.main!=null)Camera.main.clearFlags=CameraClearFlags.Skybox;
		}

		private static TMP_FontAsset EnsureValleyFont(TMP_FontAsset current)
		{
			const string chars="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzАБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789 ×·–—%:!?«»/.,+";
			var preferred=TryRoundedFont();
			string path=preferred!=null?"Assets/Settings/ValleyNunito.asset":"Assets/Settings/ValleyCyrillic.asset";
			var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
			if(existing!=null)return existing;
			Font source=preferred!=null?preferred:current!=null?current.sourceFontFile:null;
			if(source==null||!source.HasCharacter('ё')||!source.HasCharacter('Я'))
				source=AssetDatabase.FindAssets("t:Font").Select(g=>AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(g)))
					.FirstOrDefault(x=>x!=null&&x.HasCharacter('ё')&&x.HasCharacter('Я')&&x.HasCharacter('A'));
			if(source==null)
			{
				Debug.LogWarning("No local Cyrillic source font; retained existing TMP font.");return current;
			}
			var asset=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
			if(asset==null){Debug.LogWarning("TMP font creation failed; retained previous font.");return current;}
			asset.name=preferred!=null?"Valley Nunito":"Valley Cyrillic";
			AssetDatabase.CreateAsset(asset,path);
			if(asset.material!=null&&!AssetDatabase.Contains(asset.material))AssetDatabase.AddObjectToAsset(asset.material,asset);
			foreach(var texture in asset.atlasTextures)
				if(texture!=null&&!AssetDatabase.Contains(texture))AssetDatabase.AddObjectToAsset(texture,asset);
			asset.TryAddCharacters(chars,out string missing);
			EditorUtility.SetDirty(asset);
			if(!string.IsNullOrEmpty(missing))Debug.LogWarning("Valley font missing: "+missing);
			return asset;
		}

		private static void CaptureArtPreview(Camera camera)
		{
			RenderTexture buffer=null,previous=camera.targetTexture,active=RenderTexture.active;
			Texture2D preview=null;
			try
			{
				buffer=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);
				camera.targetTexture=buffer;camera.Render();RenderTexture.active=buffer;
				preview=new Texture2D(1600,900,TextureFormat.RGB24,false);
				preview.ReadPixels(new Rect(0,0,1600,900),0,0);preview.Apply();
				Directory.CreateDirectory("Documentation");
				File.WriteAllBytes("Documentation/ArtPreviewV5.png",preview.EncodeToPNG());
				report.Add("Actual editor camera capture: Documentation/ArtPreviewV5.png (without overlay Canvas).");
			}
			catch(Exception ex){report.Add("Camera capture unavailable: "+ex.Message);}
			finally
			{
				camera.targetTexture=previous;RenderTexture.active=active;
				if(preview!=null)Object.DestroyImmediate(preview);
				if(buffer!=null)RenderTexture.ReleaseTemporary(buffer);
			}
		}

		private static void ValidateReferenceWorld(Transform art,Camera camera)
		{
			foreach(string key in new[]{"Yard","Grove","Terraces"})
			{
				if(!terrainGrids.TryGetValue(key,out var grid))throw new InvalidOperationException(key+" terrain missing.");
				for(int i=0;i<grid.x.Length;i++)for(int j=0;j<grid.z.Length;j++)
					if(float.IsNaN(grid.y[i,j])||float.IsInfinity(grid.y[i,j]))throw new InvalidOperationException("Non-finite terrain vertex.");
			}
			for(int x=-18;x<=18;x++)for(int z=-15;z<=15;z++)
				if(Mathf.Abs(GroundSample("Yard",x,z)+.055f)>.02f)throw new InvalidOperationException("Playable yard height changed.");
			var surface=art.Find("Yard continuous painted ground");
			if(surface==null||surface.GetComponent<MeshFilter>().sharedMesh.subMeshCount!=1)throw new InvalidOperationException("Yard surface missing or has multiple material slots.");
			var collider=surface.gameObject.AddComponent<MeshCollider>();
			try
			{
				collider.sharedMesh=surface.GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();
				int hits=0;
				for(int x=-18;x<=18;x+=2)for(int z=-14;z<=14;z+=2)
				{
					Vector3 p=surface.TransformPoint(new Vector3(x,20,z));
					if(!collider.Raycast(new Ray(p,Vector3.down),out var hit,40))
						throw new InvalidOperationException("Rendered yard mesh has a gap at "+x+","+z);
					if(Mathf.Abs(surface.InverseTransformPoint(hit.point).y+.055f)>.025f)
						throw new InvalidOperationException("Rendered yard surface has incorrect height.");
					hits++;
				}
				int background=0;
				for(int row=0;row<3;row++)for(int col=0;col<5;col++)
				{
					var ray=camera.ViewportPointToRay(new Vector3(.10f+col*.20f,.68f+row*.12f,0));
					if(collider.Raycast(ray,out var hit,camera.farClipPlane)&&surface.InverseTransformPoint(hit.point).z>17)background++;
				}
				report.Add("Ground geometry: "+hits+" physical triangle raycast hits, 0 playable holes. Mountain viewport probes: "+background+"/15.");
				if(background<4)Debug.LogWarning("Mountain coverage below target: "+background+"/15 probes. Review ArtPreviewV5.");
			}
			finally{Object.DestroyImmediate(collider);}
			report.Add("Validated: three finite ground grids; 1147 level playable yard samples; one ground material; foundations use exact triangle height.");
			report.Add("Camera: "+camera.orthographicSize+" ortho, "+camera.transform.eulerAngles+", far clip "+camera.farClipPlane+".");
		}
	}
}
