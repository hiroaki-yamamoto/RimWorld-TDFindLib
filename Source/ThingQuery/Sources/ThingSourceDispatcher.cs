using System;

namespace TD_Find_Lib
{
	/// <summary>
	/// Coordinates the execution of registered <see cref="IThingSourceProvider"/> strategies.
	/// Delegates thread-safe provider registration and dispatch to <see cref="SourceDispatcherCore{TProvider, TMap, TThing}"/>.
	/// </summary>
	public class ThingSourceDispatcher : SourceDispatcherCore<IThingSourceProvider, Verse.Map, Verse.Thing>
	{
		private static readonly Lazy<ThingSourceDispatcher> s_instance = new(CreateDefault);

		/// <summary>
		/// Gets the thread-safe singleton instance of <see cref="ThingSourceDispatcher"/>.
		/// </summary>
		public static ThingSourceDispatcher Instance => s_instance.Value;

		/// <summary>
		/// Creates the default dispatcher configured with all standard providers.
		/// </summary>
		private static ThingSourceDispatcher CreateDefault()
		{
			ThingSourceDispatcher dispatcher = new();
			dispatcher.RegisterProvider(new AllThingsSourceProvider());
			dispatcher.RegisterProvider(new PawnSourceProvider());
			dispatcher.RegisterProvider(new BuildingSourceProvider());
			dispatcher.RegisterProvider(new PlantSourceProvider());
			dispatcher.RegisterProvider(new ItemJunkSourceProvider());
			dispatcher.RegisterProvider(new NaturalSourceProvider());
			dispatcher.RegisterProvider(new InventorySourceProvider());
			dispatcher.RegisterProvider(new SpecialListSourceProvider());
			return dispatcher;
		}
	}
}
