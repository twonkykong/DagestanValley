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

		public void Ground(float minX, float maxX, float minZ, float maxZ, float spacing,
			Func<float, float, float> height, Func<float, float, float, int> material)
		{
			int nx = Mathf.CeilToInt((maxX - minX) / spacing);
			int nz = Mathf.CeilToInt((maxZ - minZ) / spacing);
			var points = new Vector3[nx + 1, nz + 1];
			for (int z = 0; z <= nz; z++)
			for (int x = 0; x <= nx; x++)
			{
				float px = Mathf.Lerp(minX, maxX, x / (float)nx);
				float pz = Mathf.Lerp(minZ, maxZ, z / (float)nz);
				if (x > 0 && x < nx && z > 0 && z < nz)
				{
					px += Range(-spacing * 0.18f, spacing * 0.18f);
					pz += Range(-spacing * 0.18f, spacing * 0.18f);
				}
				points[x, z] = new Vector3(px, height(px, pz), pz);
			}
			for (int z = 0; z < nz; z++)
			for (int x = 0; x < nx; x++)
			{
				Vector3 a = points[x, z], b = points[x, z + 1], c = points[x + 1, z + 1], d = points[x + 1, z];
				Vector3 mid = (a + b + c + d) * 0.25f;
				int m = material(mid.x, mid.y, mid.z);
				Triangle(a, b, c, m); Triangle(a, c, d, m);
			}
		}

		public GameObject Save(string name, Transform parent, string path, Material[] materials)
		{
			var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
			mesh.SetVertices(vertices);
			mesh.SetUVs(0, uv);
			mesh.subMeshCount = triangles.Length;
			for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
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
				EditorUtility.CopySerialized(mesh, asset);
				UnityEngine.Object.DestroyImmediate(mesh);
			}
			var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
			obj.transform.SetParent(parent, false);
			obj.GetComponent<MeshFilter>().sharedMesh = asset;
			obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
			return obj;
		}
	}
}
