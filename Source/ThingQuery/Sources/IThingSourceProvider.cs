using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents an extensible strategy for gathering candidate <see cref="Thing"/>s from a <see cref="Map"/>
	/// matching a specific category in <see cref="SearchListType"/>.
	/// </summary>
	public interface IThingSourceProvider : ISourceProviderCore<Map, Thing>
	{
	}
}
