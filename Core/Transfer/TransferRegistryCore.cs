using System.Collections.Generic;

namespace TD_Find_Lib
{
	/// <summary>
	/// Base interface representing any search transfer endpoint (provider or receiver)
	/// associated with a source identifier.
	/// </summary>
	public interface ISearchEndpoint
	{
		/// <summary>
		/// Gets the source identifier tag for this transfer endpoint.
		/// </summary>
		string Source { get; }
	}

	/// <summary>
	/// Indicates the scope of data provided by a search provider.
	/// </summary>
	public enum TransferMethod
	{
		/// <summary>No data currently available.</summary>
		None,
		/// <summary>Provides a single search.</summary>
		Single,
		/// <summary>Provides a search group.</summary>
		Group,
		/// <summary>Provides a full search library.</summary>
		Library
	}

	/// <summary>
	/// Thread-safe generic registry managing segregated search transfer endpoints.
	/// </summary>
	public class TransferRegistryCore<TReceiver, TGroupReceiver, TLibraryReceiver, TProvider>
		where TReceiver : class
		where TGroupReceiver : class
		where TLibraryReceiver : class
		where TProvider : class
	{
		private readonly object _lock = new();

		/// <summary>Gets the registered single-search receivers.</summary>
		public List<TReceiver> Receivers { get; } = new();

		/// <summary>Gets the registered search-group receivers.</summary>
		public List<TGroupReceiver> GroupReceivers { get; } = new();

		/// <summary>Gets the registered search-library receivers.</summary>
		public List<TLibraryReceiver> LibraryReceivers { get; } = new();

		/// <summary>Gets the registered search providers.</summary>
		public List<TProvider> Providers { get; } = new();

		/// <summary>
		/// Registers <paramref name="obj"/> into every matching endpoint collection idempotently.
		/// </summary>
		public void Register(object obj)
		{
			if (obj == null)
				return;

			lock (_lock)
			{
				if (obj is TReceiver receiver && !Receivers.Contains(receiver))
					Receivers.Add(receiver);
				if (obj is TGroupReceiver greceiver && !GroupReceivers.Contains(greceiver))
					GroupReceivers.Add(greceiver);
				if (obj is TLibraryReceiver lreceiver && !LibraryReceivers.Contains(lreceiver))
					LibraryReceivers.Add(lreceiver);
				if (obj is TProvider provider && !Providers.Contains(provider))
					Providers.Add(provider);
			}
		}

		/// <summary>
		/// Removes <paramref name="obj"/> from all endpoint collections.
		/// </summary>
		public void Deregister(object obj)
		{
			if (obj == null)
				return;

			lock (_lock)
			{
				if (obj is TReceiver receiver)
					Receivers.Remove(receiver);
				if (obj is TGroupReceiver greceiver)
					GroupReceivers.Remove(greceiver);
				if (obj is TLibraryReceiver lreceiver)
					LibraryReceivers.Remove(lreceiver);
				if (obj is TProvider provider)
					Providers.Remove(provider);
			}
		}
	}
}
