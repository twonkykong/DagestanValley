using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DagestanValley.EditorTools
{
	/// <summary>Authored editor-only mesh construction. Meshes are serialized as assets.</summary>
	internal sealed class DagestanLandscapeMesh
	{
		private readonly List<Vector3> vertices = new List<Vector3>();
		private readonly List<Vector2> uv = new List<Vector2>();
		private readonly List<int>[] triangles;
		private readonly System.Random random;

		public DagestanLandscapeMesh(int materialCount, int seed)
		{
			triangles = new List<int>[materialCount];
			for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();
			random = new System.Random(seed);
		}

		public float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

		public void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
		{
			int offset = vertices.Count;
			vertices.Add(a); vertices.Add(b); vertices.Add(c);
			uv.Add(new Vector2(a.x + a.z * 0.3f, a.y + a.z));
			uv.Add(new Vector2(b.x + b.z * 0.3f, b.y + b.z));
			uv.Add(new Vector2(c.x + c.z * 0.3f, c.y + c.z));
			triangles[material].Add(offset); triangles[material].Add(offset + 1); triangles[material].Add(offset + 2);
		}

		private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
		{
			Triangle(a, b, c, material);
			Triangle(a, c, d, material);
		}

		// Irregular, chamfered masonry stones; one mesh per wall, not cube GameObjects.
		public void Stone(Vector3 center, Vector3 size, float yaw, int material, float bevel = 0.08f)
		{
			float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
			float e = Mathf.Min(bevel, Mathf.Min(x, z) * 0.35f);
			Vector2[] ring = {
				new Vector2(-x + e, -z), new Vector2(x - e, -z),
				new Vector2(x, -z + e), new Vector2(x, z - e),
				new Vector2(x - e, z), new Vector2(-x + e, z),
				new Vector2(-x, z - e), new Vector2(-x, -z + e)
			};
			var lower = new Vector3[8]; var upper = new Vector3[8];
			Quaternion rotation = Quaternion.Euler(0, yaw, 0);
			for (int i = 0; i < 8; i++)
			{
				float jitter = Range(-0.02f, 0.02f) * Mathf.Min(1f, size.y);
				lower[i] = center + rotation * new Vector3(ring[i].x, -y, ring[i].y);
				upper[i] = center + rotation * new Vector3(ring[i].x * 0.96f, y + jitter, ring[i].y * 0.96f);
			}
			for (int i = 0; i < 8; i++)
			{
				int j = (i + 1) % 8;
				Quad(lower[i], upper[i], upper[j], lower[j], material);
				Triangle(center + Vector3.up * y, upper[j], upper[i], material);
				Triangle(center - Vector3.up * y, lower[i], lower[j], material);
			}
		}

		public void Wall(Vector3 from, Vector3 to, float baseY, float height, float thickness, int firstMaterial, int variants = 4)
		{
			Vector3 delta = to - from;
			float length = new Vector2(delta.x, delta.z).magnitude;
			if (length < 0.05f || height < 0.05f) return;
			int rows = Mathf.Max(1, Mathf.RoundToInt(height / 0.32f));
			int columns = Mathf.Max(1, Mathf.RoundToInt(length / 0.65f));
			float rowHeight = height / rows;
			float cell = length / columns;
			float yaw = -Mathf.Atan2(delta.z, delta.x) * Mathf.Rad2Deg;
			for (int row = 0; row < rows; row++)
			{
				float previous = 0;
				for (int col = 0; col < columns; col++)
				{
					float end = col == columns - 1 ? length : (col + 1) * cell + Range(-cell * 0.17f, cell * 0.17f);
					float width = end - previous;
					Vector3 c = Vector3.Lerp(from, to, (previous + end) / (2 * length));
					c.y = baseY + (row + 0.5f) * rowHeight;
					Stone(c, new Vector3(Mathf.Max(0.03f, width - 0.012f), rowHeight + 0.006f, thickness + Range(-0.018f, 0.018f)),
						yaw, firstMaterial + random.Next(variants));
					previous = end;
				}
			}
		}

		public void Ground(float minX,float maxX,float minZ,float maxZ,float spacing,
			Func<float,float,float> height,Func<float,float,float,int> material)
		{
			int nx=Mathf.CeilToInt((maxX-minX)/spacing),nz=Mathf.CeilToInt((maxZ-minZ)/spacing);
			int start=vertices.Count;
			for(int z=0;z<=nz;z++)
			for(int x=0;x<=nx;x++)
			{
				float px=Mathf.Lerp(minX,maxX,x/(float)nx),pz=Mathf.Lerp(minZ,maxZ,z/(float)nz);
				if(x>0&&x<nx&&z>0&&z<nz)
				{
					px+=Range(-spacing*.12f,spacing*.12f);
					pz+=Range(-spacing*.12f,spacing*.12f);
				}
				vertices.Add(new Vector3(px,height(px,pz),pz));
				uv.Add(new Vector2(px,pz));
			}
			for(int z=0;z<nz;z++)
			for(int x=0;x<nx;x++)
			{
				int a=start+z*(nx+1)+x,b=a+nx+1,c=b+1,d=a+1;
				var mid=(vertices[a]+vertices[b]+vertices[c]+vertices[d])*.25f;
				var list=triangles[material(mid.x,mid.y,mid.z)];
				list.Add(a);list.Add(b);list.Add(c);list.Add(a);list.Add(c);list.Add(d);
			}
		}

		public void SmoothCrown(Vector3 center,Vector3 scale,int material)
		{
			const int segments=12,rings=6;
			int start=vertices.Count;
			vertices.Add(center+Vector3.up*scale.y);uv.Add(new Vector2(.5f,1));
			for(int j=0;j<rings;j++)for(int i=0;i<segments;i++)
			{
				float phi=Mathf.PI*(j+1)/(rings+1),t=(i+j*.12f)*Mathf.PI*2/segments;
				float jitter=Range(.90f,1.10f);
				vertices.Add(center+Vector3.Scale(scale,new Vector3(Mathf.Sin(phi)*Mathf.Cos(t),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(t)))*jitter);
				uv.Add(new Vector2(i/(float)segments,1-(j+1)/(float)(rings+1)));
			}
			int bottom=vertices.Count;vertices.Add(center-Vector3.up*scale.y);uv.Add(new Vector2(.5f,0));
			var list=triangles[material];
			for(int i=0;i<segments;i++)
			{
				int n=(i+1)%segments;list.Add(start);list.Add(start+1+n);list.Add(start+1+i);
				for(int j=0;j<rings-1;j++)
				{
					int a=start+1+j*segments+i,b=start+1+j*segments+n,c=b+segments,d=a+segments;
					list.Add(a);list.Add(b);list.Add(c);list.Add(a);list.Add(c);list.Add(d);
				}
				list.Add(bottom);list.Add(start+1+(rings-1)*segments+i);list.Add(start+1+(rings-1)*segments+n);
			}
		}

		public GameObject Save(string name, Transform parent, string path, Material[] materials)
		{
			var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
			mesh.SetVertices(vertices);
			mesh.SetUVs(0, uv);
			var used=new System.Collections.Generic.List<int>();
			for(int i=0;i<triangles.Length;i++)if(triangles[i].Count>0)used.Add(i);
			bool compact=name.StartsWith("Leaf canopy",System.StringComparison.Ordinal)||name=="Tree trunks and branches"||name.StartsWith("Decor item ",System.StringComparison.Ordinal)||name.StartsWith("Living landmarks ",System.StringComparison.Ordinal);
			if(!compact){used.Clear();for(int i=0;i<triangles.Length;i++)used.Add(i);}
			mesh.subMeshCount=used.Count;
			for(int i=0;i<used.Count;i++)mesh.SetTriangles(triangles[used[i]],i);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			if (asset == null)
			{
				AssetDatabase.CreateAsset(mesh, path);
				asset = mesh;
			}
			else
			{
				asset.Clear();
				asset.indexFormat=mesh.indexFormat;
				asset.SetVertices(vertices);asset.SetUVs(0,uv);asset.subMeshCount=used.Count;
				for(int i=0;i<used.Count;i++)asset.SetTriangles(triangles[used[i]],i,false);
				asset.RecalculateNormals();asset.RecalculateBounds();EditorUtility.SetDirty(asset);
				UnityEngine.Object.DestroyImmediate(mesh);
			}
			var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
			obj.transform.SetParent(parent, false);
			obj.GetComponent<MeshFilter>().sharedMesh = asset;
			var selected=new Material[used.Count];for(int i=0;i<used.Count;i++)selected[i]=materials[used[i]];
			obj.GetComponent<MeshRenderer>().sharedMaterials=selected;
			return obj;
		}
	}
}
