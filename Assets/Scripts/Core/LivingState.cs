using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DagestanValley.Core
{
	[Serializable]
	public sealed class DecorPlacement
	{
		public int zone,slot,kind,rotation;
	}

	// Stored in the existing save envelope as one namespaced metadata record.
	// GameManager strips that record before restoring the economy's delivery set.
	[Serializable]
	public sealed class LivingState
	{
		public List<DecorPlacement> decorations=new List<DecorPlacement>();
		public List<string> wateredPlots=new List<string>();
		public List<int> caredAnimals=new List<int>();
		public int mergeBest,fishingBest,fishMask,plantMask;
		public int mergeRuns,fishRuns;
		public float mergeRewardAt,fishRewardAt;
		public float[] forageAt=new float[3];
		public bool ForageReady(ZoneId zone,float now)=>now>=forageAt[(int)zone];
		public string Encode()=>Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(this)));
		public static LivingState Decode(string[] records,string prefix)
		{
			var value=new LivingState();
			try
			{
				string encoded=records?.FirstOrDefault(x=>x!=null&&x.StartsWith(prefix,StringComparison.Ordinal));
				if(encoded!=null)value=JsonUtility.FromJson<LivingState>(Encoding.UTF8.GetString(Convert.FromBase64String(encoded.Substring(prefix.Length))))??value;
			}
			catch(Exception ex){Debug.LogWarning("Living Valley save metadata: "+ex.Message);}
			if(value.decorations==null)value.decorations=new List<DecorPlacement>();
			if(value.wateredPlots==null)value.wateredPlots=new List<string>();
			if(value.caredAnimals==null)value.caredAnimals=new List<int>();
			value.decorations=value.decorations.Where(x=>x!=null&&x.zone>=0&&x.zone<3&&x.slot>=0&&x.slot<6&&x.kind>=0&&x.kind<20).GroupBy(x=>x.zone*6+x.slot).Select(g=>g.First()).ToList();
			if(value.forageAt==null||value.forageAt.Length!=3)value.forageAt=new float[3];
			return value;
		}
	}
}
