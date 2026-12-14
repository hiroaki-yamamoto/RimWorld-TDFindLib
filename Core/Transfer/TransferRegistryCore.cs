using System;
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
	/// Maintains copy-on-write snapshot arrays for lock-free concurrent enumeration while preserving list properties for backward compatibility.
	/// </summary>
	public class TransferRegistryCore<TReceiver, TGroupReceiver, TLibraryReceiver, TProvider>
		where TReceiver : class
		where TGroupReceiver : class
		where TLibraryReceiver : class
		where TProvider : class
	{
		private readonly object _lock = new();
		private volatile TReceiver[] _receiversSnapshot = Array.Empty<TReceiver>();
		private volatile TGroupReceiver[] _groupReceiversSnapshot = Array.Empty<TGroupReceiver>();
		private volatile TLibraryReceiver[] _libraryReceiversSnapshot = Array.Empty<TLibraryReceiver>();
		private volatile TProvider[] _providersSnapshot = Array.Empty<TProvider>();

		/// <summary>Gets the registered single-search receivers.</summary>
		public List<TReceiver> Receivers { get; } = new();

		/// <summary>Gets the registered search-group receivers.</summary>
		public List<TGroupReceiver> GroupReceivers { get; } = new();

		/// <summary>Gets the registered search-library receivers.</summary>
		public List<TLibraryReceiver> LibraryReceivers { get; } = new();

		/// <summary>Gets the registered search providers.</summary>
		public List<TProvider> Providers { get; } = new();

		/// <summary>Gets a thread-safe, lock-free snapshot of registered single-search receivers.</summary>
		public IReadOnlyList<TReceiver> GetReceiversSnapshot() => _receiversSnapshot;

		/// <summary>Gets a thread-safe, lock-free snapshot of registered search-group receivers.</summary>
		public IReadOnlyList<TGroupReceiver> GetGroupReceiversSnapshot() => _groupReceiversSnapshot;

		/// <summary>Gets a thread-safe, lock-free snapshot of registered search-library receivers.</summary>
		public IReadOnlyList<TLibraryReceiver> GetLibraryReceiversSnapshot() => _libraryReceiversSnapshot;

		/// <summary>Gets a thread-safe, lock-free snapshot of registered search providers.</summary>
		public IReadOnlyList<TProvider> GetProvidersSnapshot() => _providersSnapshot;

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
				{
					Receivers.Add(receiver);
					_receiversSnapshot = Receivers.ToArray();
				}
				if (obj is TGroupReceiver greceiver && !GroupReceivers.Contains(greceiver))
				{
					GroupReceivers.Add(greceiver);
					_groupReceiversSnapshot = GroupReceivers.ToArray();
				}
				if (obj is TLibraryReceiver lreceiver && !LibraryReceivers.Contains(lreceiver))
				{
					LibraryReceivers.Add(lreceiver);
					_libraryReceiversSnapshot = LibraryReceivers.ToArray();
				}
				if (obj is TProvider provider && !Providers.Contains(provider))
				{
					Providers.Add(provider);
					_providersSnapshot = Providers.ToArray();
				}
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
				if (obj is TReceiver receiver && Receivers.Remove(receiver))
					_receiversSnapshot = Receivers.ToArray();
				if (obj is TGroupReceiver greceiver && GroupReceivers.Remove(greceiver))
					_groupReceiversSnapshot = GroupReceivers.ToArray();
				if (obj is TLibraryReceiver lreceiver && LibraryReceivers.Remove(lreceiver))
					_libraryReceiversSnapshot = LibraryReceivers.ToArray();
				if (obj is TProvider provider && Providers.Remove(provider))
					_providersSnapshot = Providers.ToArray();
			}
		}
	}
}
