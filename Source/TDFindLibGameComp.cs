using System.Linq;
using Verse;


namespace TD_Find_Lib
{
	public class TDFindLibGameComp : GameComponent
	{
		private readonly object _refreshersLock = new();

		public TDFindLibGameComp(Game g) : base() { }

		//continuousRefresh
		public RefreshGroup searchRefreshers = new();

		public bool RemoveRefresh(QuerySearch search)
		{
			lock (_refreshersLock)
			{
				return searchRefreshers.RemoveAll(r => r.search == search) > 0;
			}
		}

		public void RegisterRefresh(RefreshQuerySearch refSearch)
		{
			if (refSearch == null)
				return;

			lock (_refreshersLock)
			{
				searchRefreshers.RemoveAll(r => r.search == refSearch.search);
				int insert = searchRefreshers.FindLastIndex(r => r.tag == refSearch.tag);
				if (insert == -1)
					searchRefreshers.Add(refSearch);
				else
					searchRefreshers.Insert(insert + 1, refSearch);
			}
		}

		public bool IsRefreshing(QuerySearch search)
		{
			lock (_refreshersLock)
			{
				return searchRefreshers.Any(r => r.search == search);
			}
		}

		public T GetRefresher<T>(QuerySearch search) where T : RefreshQuerySearch
		{
			lock (_refreshersLock)
			{
				return searchRefreshers.FirstOrDefault(r => r.search == search) as T;
			}
		}


		public override void GameComponentTick()
		{
			RefreshQuerySearch[] snapshot;
			lock (_refreshersLock)
			{
				if (searchRefreshers.Count == 0)
					return;
				snapshot = searchRefreshers.ToArray();
			}

			int ticksGame = Find.TickManager.TicksGame;
			for (int i = 0; i < snapshot.Length; i++)
			{
				RefreshQuerySearch refreshSearch = snapshot[i];
				if (refreshSearch != null && refreshSearch.period > 0 && ticksGame % refreshSearch.period == 0)
				{
					Log.Message($"Refreshing {refreshSearch.search.name}");
					refreshSearch.search.RemakeList();
				}
			}
		}


		public override void ExposeData()
		{
			lock (_refreshersLock)
			{
				if (Scribe.mode == LoadSaveMode.Saving)
				{
					var savedR = searchRefreshers.FindAll(r => r.permanent);
					Scribe_Collections.Look(ref savedR, "refreshers");
				}
				else
				{
					Scribe_Deep.Look(ref searchRefreshers, "refreshers");
					searchRefreshers ??= new RefreshGroup();
				}
			}
		}
	}

	public abstract class RefreshQuerySearch : IQuerySearch
	{
		public QuerySearch search;
		public QuerySearch Search => search;
		public string tag;
		public int period;
		public bool permanent;

		public RefreshQuerySearch(QuerySearch search, string tag, int period = 1, bool permanent = false)
		{
			this.search = search;
			this.tag = tag;
			this.period = period;
			this.permanent = permanent;
		}

		public void ExposeData()
		{
			Scribe_Deep.Look(ref search, "search");
			Scribe_Deep.Look(ref tag, "tag");
			Scribe_Values.Look(ref period, "period");
			permanent = true;//ofcourse.
		}

		public abstract void OpenUI(QuerySearch search);
	}


	public class RefreshGroup : SearchGroupBase<RefreshQuerySearch>
	{
	}
}
