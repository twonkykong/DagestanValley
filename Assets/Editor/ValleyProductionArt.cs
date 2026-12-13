using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DagestanValley.Animals;
using DagestanValley.Farming;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DagestanValley.EditorTools
{
	public static partial class MountainYardArt
	{
		private static readonly Vector2[][] YardRoads=
		{
			new[]{new Vector2(0,-15),new Vector2(0,-10),new Vector2(0,-7),new Vector2(0,-.8f),new Vector2(-1,5.3f)},
			new[]{new Vector2(-14,-9),new Vector2(-8,-9),new Vector2(0,-7),new Vector2(8,-9),new Vector2(13,-9)},
			new[]{new Vector2(-12,2.4f),new Vector2(-8,0),new Vector2(0,-.8f),new Vector2(8,.1f),new Vector2(11,2)},
			new[]{new Vector2(-1,5.3f),new Vector2(-4,8),new Vector2(-7,10.4f)},
			new[]{new Vector2(11,2),new Vector2(13,7),new Vector2(12,10)},
			new[]{new Vector2(-8,0),new Vector2(-9.5f,-1.2f)}
		};

		private static void ArrangeHeroYard(Transform world,CropPlot[] plots,AnimalPen pen)
		{
			plots[0].transform.localPosition=new Vector3(-3.6f,0,-4.2f);
			plots[1].transform.localPosition=new Vector3(3.6f,0,-4.2f);
			foreach(var plot in plots)plot.transform.localScale=new Vector3(1.28f,1,1.28f);
			pen.transform.localPosition=new Vector3(11,0,3.8f);
			var well=world.Find("Well - purchased");
			if(well!=null)well.localPosition=new Vector3(-1,0,7);
		}

		private static bool YardGrassAllowed(float x,float z)
		{
			if(Mathf.Abs(x+12.2f)<4.0f&&Mathf.Abs(z-5.9f)<3.6f)return false;
			foreach(float px in new[]{-3.6f,3.6f})
				if(Mathf.Abs(x-px)<2.05f&&Mathf.Abs(z+4.2f)<1.9f)return false;
			if(Mathf.Abs(x-11)<2.4f&&z>1.5f&&z<7.5f)return false;
			foreach(var p in new[]{new Vector2(-1,7),new Vector2(12,-10.5f),new Vector2(-12,-10.5f),new Vector2(-10,-2.5f)})
				if(Mathf.Abs(x-p.x)<2.65f&&Mathf.Abs(z-p.y)<2.8f)return false;
			foreach(var path in YardRoads)for(int i=0;i<path.Length-1;i++)
			{
				var a=path[i];var d=path[i+1]-a;
				var point=new Vector2(x,z);float u=Mathf.Clamp01(Vector2.Dot(point-a,d)/d.sqrMagnitude);
				if((point-a-d*u).sqrMagnitude<1.15f*1.15f)return false;
			}
			return true;
		}

		private static void Pave(DagestanLandscapeMesh mesh,Vector2[] points,float width)
		{
			for(int segment=0;segment<points.Length-1;segment++)
			{
				var a=points[segment];var b=points[segment+1];var d=b-a;
				var n=new Vector2(-d.y,d.x).normalized;
				int rows=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/.62f));
				int columns=Mathf.Max(2,Mathf.RoundToInt(width/.55f));
				for(int j=0;j<rows;j++)for(int i=0;i<columns;i++)
				{
					Vector2 p=Vector2.Lerp(a,b,(j+.5f)/rows)+n*((i+.5f)/columns-.5f)*width;
					p+=n*mesh.Range(-.045f,.045f);
					mesh.Stone(new Vector3(p.x,.011f,p.y),
						new Vector3(mesh.Range(.49f,.65f),.10f,mesh.Range(.48f,.64f)),
						mesh.Range(-28,28),(i+j)%5==0?29:(i+j)%4,.12f);
				}
			}
		}

		private static void DressHeroYard(Transform art)
		{
			var mesh=new DagestanLandscapeMesh(palette.Length,701);
			// Distinct fixed purchase sites; never pretend the player already owns buildings.
			foreach(var p in new[]{new Vector3(-1,0,7),new Vector3(12,0,-10.5f),new Vector3(-12,0,-10.5f)})
			{
				float w=p.z>0?1.45f:2.1f;
				for(int i=0;i<9;i++)
				{
					float t=(i/8f*2-1)*w;
					mesh.Stone(p+new Vector3(t,.018f,-w),new Vector3(.36f,.11f,.38f),i*9,2,.07f);
					mesh.Stone(p+new Vector3(t,.018f,w),new Vector3(.36f,.11f,.38f),i*9,1,.07f);
					if(i>0&&i<8)
					{
						mesh.Stone(p+new Vector3(-w,.018f,t),new Vector3(.38f,.11f,.36f),i*9,0,.07f);
						mesh.Stone(p+new Vector3(w,.018f,t),new Vector3(.38f,.11f,.36f),i*9,3,.07f);
					}
				}
			}
			// A permanent recreational table near the house. The board itself is a
			// decorative mesh; availability and interaction are driven by the quest.
			var table=new Vector3(-10,0,-2.5f);
			foreach(float x in new[]{-.72f,.72f})foreach(float z in new[]{-.50f,.50f})
				mesh.Stone(table+new Vector3(x,.43f,z),new Vector3(.16f,.86f,.16f),0,12,.025f);
			mesh.Stone(table+new Vector3(0,.86f,0),new Vector3(1.95f,.16f,1.45f),0,13,.035f);
			mesh.Stone(table+new Vector3(0,.955f,0),new Vector3(1.05f,.05f,1.05f),0,30,.015f);
			for(int row=0;row<3;row++)for(int col=0;col<3;col++)
			{
				int mat=new[]{27,5,23,17}[(row*2+col)%4];
				mesh.Stone(table+new Vector3((col-1)*.31f,.995f,(row-1)*.31f),new Vector3(.25f,.055f,.25f),0,mat,.045f);
			}
			foreach(float x in new[]{-1.36f,1.36f})
			{
				mesh.Stone(table+new Vector3(x,.28f,0),new Vector3(.47f,.12f,.62f),0,13,.025f);
				foreach(float z in new[]{-.18f,.18f})
					mesh.Stone(table+new Vector3(x,.12f,z),new Vector3(.18f,.26f,.13f),0,12,.02f);
			}
			// Order board with slanted roof, frame and paper slips.
			var board=new Vector3(-7,0,10.4f);
			foreach(float x in new[]{-.68f,.68f})
				mesh.Stone(board+new Vector3(x,.94f,0),new Vector3(.15f,1.88f,.16f),0,12,.025f);
			for(int i=0;i<6;i++)mesh.Stone(board+new Vector3(0,.75f+i*.17f,0),new Vector3(1.46f,.16f,.12f),0,13,.025f);
			mesh.Stone(board+new Vector3(0,1.80f,-.09f),new Vector3(1.74f,.17f,.43f),0,12,.025f);
			for(int i=0;i<3;i++)mesh.Stone(board+new Vector3(-.43f+i*.43f,1.18f+i%2*.18f,-.077f),new Vector3(.33f,.39f,.014f),0,30,.01f);
			// Hay, crates and stone-potted plants are small foreground storytelling details.
			foreach(var p in new[]{new Vector3(14.45f,.23f,5.6f),new Vector3(14.5f,.23f,6.25f),new Vector3(14.5f,.65f,5.9f)})
			{
				mesh.Stone(p,new Vector3(.92f,.46f,.58f),8,27,.10f);
				foreach(float dx in new[]{-.26f,.26f})
					mesh.Stone(p+new Vector3(dx,0,0),new Vector3(.035f,.47f,.59f),8,12,.01f);
			}
			foreach(var p in new[]{new Vector3(-14.6f,0,2.4f),new Vector3(-10,0,2.4f),new Vector3(-16.5f,0,-13.6f),new Vector3(2.6f,0,11.5f)})
			{
				Pottery(mesh,p,.40f);
				for(int k=0;k<6;k++)
				{
					float a=k*Mathf.PI/3;
					var tip=p+new Vector3(Mathf.Cos(a)*.16f,.72f,Mathf.Sin(a)*.16f);
					Branch(mesh,p+Vector3.up*.37f,tip,.012f,.004f,25);
					Crown(mesh,tip,new Vector3(.095f,.07f,.095f),k%2==0?28:23);
					Crown(mesh,Vector3.Lerp(p+Vector3.up*.45f,tip,.65f),new Vector3(.12f,.055f,.10f),5);
				}
			}
			for(int i=0;i<16;i++)
			{
				var p=new Vector3(mesh.Range(-17.4f,17.4f),.055f,mesh.Range(-14.5f,-13.6f));
				if(Mathf.Abs(p.x)<1.8f)continue;
				for(int k=0;k<4;k++)
				{
					float a=k*Mathf.PI*.5f;
					var tip=p+new Vector3(Mathf.Cos(a)*.16f,.25f+mesh.Range(0,.12f),Mathf.Sin(a)*.16f);
					Branch(mesh,p,tip,.007f,.003f,5);
					Crown(mesh,tip,new Vector3(.055f,.025f,.055f),i%3==0?28:23);
				}
			}
			mesh.Save("Order board, purchase sites, hay, pottery and flower borders",art,ArtRoot+"/HeroDressing.asset",palette);
		}

		private static void Pottery(DagestanLandscapeMesh mesh,Vector3 p,float height)
		{
			// Revolved profile with distinct lip and dark inset top.
			var centers=new[]{p,p+Vector3.up*height*.13f,p+Vector3.up*height*.44f,p+Vector3.up*height*.81f,p+Vector3.up*height};
			var radii=new[]{new Vector2(.12f,.12f),new Vector2(.16f,.16f),new Vector2(.25f,.25f),new Vector2(.19f,.19f),new Vector2(.18f,.18f)};
			Profile(mesh,centers,radii,26,16);
			Profile(mesh,new[]{p+Vector3.up*height,p+Vector3.up*(height+.035f)},new[]{new Vector2(.19f,.19f),new Vector2(.19f,.19f)},26,16);
			Profile(mesh,new[]{p+Vector3.up*(height+.036f),p+Vector3.up*(height+.037f)},new[]{new Vector2(.15f,.15f),new Vector2(.15f,.15f)},15,16);
		}

		private static void DressValleySlopes(Transform root)
		{
			var landscape=new DagestanLandscapeMesh(palette.Length,912);
			// A river traces the ravine, below the near and middle mountain shoulders.
			for(int i=0;i<86;i++)
			{
				float z=25+i*.9f,z2=z+.9f;
				float x=ValleyChannel(z);
				float x2=ValleyChannel(z2);
				float w=1.05f+.3f*Mathf.Sin(z*.17f);
				var a=new Vector3(x-w,GroundSample("Yard",x-w,z)+.09f,z);
				var b=new Vector3(x+w,GroundSample("Yard",x+w,z)+.09f,z);
				var c=new Vector3(x2+w,GroundSample("Yard",x2+w,z2)+.09f,z2);
				var d=new Vector3(x2-w,GroundSample("Yard",x2-w,z2)+.09f,z2);
				landscape.Triangle(a,d,c,16);landscape.Triangle(a,c,b,16);
			}
			// Local ridges carry broken rocks and clusters of deciduous trees.
			for(int i=0;i<46;i++)
			{
				float z=landscape.Range(20,43),x=landscape.Range(-32,32);
				float center=ValleyChannel(z);
				if(Mathf.Abs(x-center)<4||Mathf.Abs(x+14)<6&&z>18&&z<28)continue;
				float y=GroundSample("Yard",x,z);
				float h=landscape.Range(.65f,1.8f);
				var p=new Vector3(x,y-.05f,z);
				Branch(landscape,p,p+Vector3.up*h,.075f,.024f,12);
				for(int j=0;j<4;j++)
				{
					float a=j*Mathf.PI*.5f;
					var tip=p+new Vector3(Mathf.Cos(a)*h*.26f,h,Mathf.Sin(a)*h*.26f);
					Crown(landscape,tip,new Vector3(h*.36f,h*.34f,h*.33f),j==0?25:4+j%4);
				}
			}
			landscape.Save("Ravine stream and slope woodland",root,ArtRoot+"/ValleyRavineDressing.asset",palette);
		}

		private static void BuildDistinctAnimalShelter(AnimalPen pen,bool cow)
		{
			var root=pen.transform;var old=root.Find("Detailed coop and enclosure");
			if(old!=null)old.gameObject.SetActive(false);
			var mesh=new DagestanLandscapeMesh(palette.Length,cow?551:552);
			float half=cow?1.9f:1.55f,depth=cow?1.65f:1.4f;
			foreach(float side in new[]{-1f,1f})
			{
				mesh.Wall(new Vector3(side*half,0,-depth),new Vector3(side*half,0,depth+1.8f),-.05f,.48f,.38f,0);
				for(int i=0;i<5;i++)
					mesh.Stone(new Vector3(side*half,.77f,-depth+i*(2*depth+1.8f)/4),new Vector3(.17f,1.53f,.17f),0,12,.03f);
				foreach(float y in new[]{.72f,1.17f})
					mesh.Stone(new Vector3(side*half,y,.90f),new Vector3(.12f,.12f,2*depth+1.8f),0,13,.02f);
			}
			mesh.Wall(new Vector3(-half,0,-depth),new Vector3(half,0,-depth),-.05f,.48f,.38f,0);
			for(int i=0;i<5;i++)mesh.Stone(new Vector3(-half+i*half/2,.77f,-depth),new Vector3(.17f,1.53f,.17f),0,12,.03f);
			foreach(float y in new[]{.72f,1.17f})mesh.Stone(new Vector3(0,y,-depth),new Vector3(2*half,.12f,.12f),0,13,.02f);
			float back=depth+2.0f,front=depth-.1f,eave=cow?2.45f:1.85f,ridge=eave+.85f;
			mesh.Wall(new Vector3(-half,0,back),new Vector3(half,0,back),0,eave,.40f,0);
			foreach(float s in new[]{-1f,1f})
			{
				mesh.Wall(new Vector3(s*half,0,front),new Vector3(s*half,0,back),0,eave,.37f,0);
				mesh.Stone(new Vector3(s*half,eave*.5f,front),new Vector3(.21f,eave,.21f),0,12,.035f);
			}
			for(int i=0;i<12;i++)
			{
				float x=-half-.23f+i*(2*half+.46f)/12,n=x+(2*half+.46f)/12-.012f;
				var a=new Vector3(x,eave,front-.32f);var b=new Vector3(n,eave,front-.32f);
				var c=new Vector3(x,ridge,(front+back)*.5f);var d=new Vector3(n,ridge,(front+back)*.5f);
				var e=new Vector3(x,eave,back+.3f);var g=new Vector3(n,eave,back+.3f);
				int mat=i%3==0?12:13;mesh.Triangle(a,c,d,mat);mesh.Triangle(a,d,b,mat);mesh.Triangle(c,e,g,mat);mesh.Triangle(c,g,d,mat);
			}
			mesh.Stone(new Vector3(0,eave-.07f,front),new Vector3(2*half+.13f,.18f,.21f),0,12,.025f);
			mesh.Stone(new Vector3(-half+.55f,.31f,back-.55f),new Vector3(.86f,.62f,.72f),0,27,.10f);
			mesh.Save(cow?"Stone cattle shelter":"Sheep pasture shelter",root,ArtRoot+(cow?"/CowShelter.asset":"/SheepShelter.asset"),palette);
		}

		private static string FindAnimalModelAnywhere(string name)
		{
			string key=Compact(name);
			return models.Where(p=>p.IndexOf("/Animals/",StringComparison.OrdinalIgnoreCase)>=0||p.IndexOf("/Chicken/",StringComparison.OrdinalIgnoreCase)>=0)
				.FirstOrDefault(p=>Compact(Path.GetFileNameWithoutExtension(p)).Contains(key));
		}

	}
}
