using System;
using System.Collections.Generic;

namespace DagestanValley.UI
{
	/// <summary>Five by five board; only valid adjacent swaps consume a move.</summary>
	public sealed class MatchBoard
	{
		public const int Size=5;
		public const int Types=4;
		private readonly Random random=new Random();
		private readonly int[] cells=new int[Size*Size];
		public int Moves { get; private set; }
		public int Carrots { get; private set; }
		public bool Won => Carrots>=8;
		public bool Lost => Moves<=0 && !Won;
		public int this[int index] => cells[index];

		public void Reset()
		{
			Moves=16; Carrots=0; Shuffle();
		}
		private void Shuffle()
		{
			for(int attempt=0;attempt<100;attempt++)
			{
				for(int i=0;i<cells.Length;i++)
				{
					int type;
					do { type=random.Next(Types); }
					while((i%Size>=2 && cells[i-1]==type && cells[i-2]==type) ||
						(i/Size>=2 && cells[i-Size]==type && cells[i-2*Size]==type));
					cells[i]=type;
				}
				if(HasMove()) return;
			}
		}
		public bool Swap(int a,int b)
		{
			if(Won||Lost||a<0||b<0||a>=cells.Length||b>=cells.Length) return false;
			if(Math.Abs(a%Size-b%Size)+Math.Abs(a/Size-b/Size)!=1) return false;
			Exchange(a,b);
			var matched=Matches();
			if(matched.Count==0) { Exchange(a,b); return false; }
			Moves--;
			while(matched.Count>0)
			{
				foreach(int i in matched) { if(cells[i]==0) Carrots++; cells[i]=-1; }
				for(int x=0;x<Size;x++)
				{
					int write=Size-1;
					for(int y=Size-1;y>=0;y--) if(cells[y*Size+x]>=0) cells[write--*Size+x]=cells[y*Size+x];
					while(write>=0) cells[write--*Size+x]=random.Next(Types);
				}
				matched=Matches();
			}
			if(!Won&&!Lost&&!HasMove()) Shuffle();
			return true;
		}
		private void Exchange(int a,int b) { int value=cells[a];cells[a]=cells[b];cells[b]=value; }
		private HashSet<int> Matches()
		{
			var set=new HashSet<int>();
			for(int y=0;y<Size;y++) for(int x=0;x<Size;x++)
			{
				int i=y*Size+x;
				if(x<=Size-3 && cells[i]==cells[i+1] && cells[i]==cells[i+2])
				{ set.Add(i);set.Add(i+1);set.Add(i+2); }
				if(y<=Size-3 && cells[i]==cells[i+Size] && cells[i]==cells[i+Size*2])
				{ set.Add(i);set.Add(i+Size);set.Add(i+Size*2); }
			}
			return set;
		}
		private bool HasMove()
		{
			for(int i=0;i<cells.Length;i++)
			{
				if(i%Size<Size-1 && Test(i,i+1)) return true;
				if(i/Size<Size-1 && Test(i,i+Size)) return true;
			}
			return false;
		}
		private bool Test(int a,int b)
		{
			Exchange(a,b);bool valid=Matches().Count>0;Exchange(a,b);return valid;
		}
	}
}
