using System;
using System.Collections.Generic;
using Verse;

namespace TD_Find_Lib
{
	/// <summary>
	/// Represents an extensible strategy for gathering candidate <see cref="Thing"/>s from a <see cref="Map"/>
	/// matching a specific category in <see cref="SearchListType"/>.
	/// </summary>
	/// <remarks>
	/// Conforms to the Open/Closed Principle (OCP) and Single Responsibility Principle (SRP) by isolating
	/// the retrieval and visibility filtering logic of specific game object categories from <see cref="QuerySearch"/>.
	/// </remarks>
	public interface IThingSourceProvider
	{
		/// <summary>
		/// Gets the <see cref="SearchListType"/> flags targeted by this provider.
		/// </summary>
		SearchListType TargetType { get; }

		/// <summary>
		/// Determines whether this provider should execute for the specified <see cref="SearchListType"/> flags.
		/// </summary>
		/// <param name="listType">The active search list type.</param>
		/// <returns><c>true</c> if this provider is applicable; otherwise, <c>false</c>.</returns>
		bool IsApplicable(SearchListType listType);

		/// <summary>
		/// Gathers candidate things from the map and appends them to the destination list.
		/// </summary>
		/// <param name="map">The map to search.</param>
		/// <param name="listType">The active search list type.</param>
		/// <param name="outList">Destination list for candidate things.</param>
		/// <param name="isGodMode">Whether god mode is active (ignoring fog/validity constraints).</param>
		/// <remarks>
		/// <para>
		/// Time Complexity: O(K) where K is the number of things in the targeted group on <paramref name="map"/>.
		/// </para>
		/// <para>
		/// Space Complexity: O(1) auxiliary heap allocations; candidates are directly added to <paramref name="outList"/>.
		/// </para>
		/// </remarks>
		void GatherThings(Map map, SearchListType listType, List<Thing> outList, bool isGodMode);
	}
}
