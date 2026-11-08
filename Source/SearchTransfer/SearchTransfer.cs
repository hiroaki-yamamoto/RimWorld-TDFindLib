using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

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
	/// Base interface for all search providers.
	/// </summary>
	public interface ISearchProviderBase : ISearchEndpoint
	{
		/// <summary>
		/// Gets the display name of this provider.
		/// </summary>
		string ProvideName { get; }
	}

	/// <summary>
	/// Represents an endpoint capable of providing a single <see cref="QuerySearch"/>.
	/// Follows the Interface Segregation Principle (ISP).
	/// </summary>
	public interface ISingleSearchProvider : ISearchProviderBase
	{
		/// <summary>
		/// Provides a single query search instance.
		/// </summary>
		/// <returns>A <see cref="QuerySearch"/>, or <c>null</c> if not available.</returns>
		QuerySearch ProvideSingle();
	}

	/// <summary>
	/// Represents an endpoint capable of providing a <see cref="SearchGroup"/>.
	/// Follows the Interface Segregation Principle (ISP).
	/// </summary>
	public interface IGroupSearchProvider : ISearchProviderBase
	{
		/// <summary>
		/// Provides a search group instance.
		/// </summary>
		/// <returns>A <see cref="SearchGroup"/>, or <c>null</c> if not available.</returns>
		SearchGroup ProvideGroup();
	}

	/// <summary>
	/// Represents an endpoint capable of providing a library of <see cref="SearchGroup"/>s.
	/// Follows the Interface Segregation Principle (ISP).
	/// </summary>
	public interface ILibrarySearchProvider : ISearchProviderBase
	{
		/// <summary>
		/// Provides a list of search groups representing a search library.
		/// </summary>
		/// <returns>A list of <see cref="SearchGroup"/>s, or <c>null</c> if not available.</returns>
		List<SearchGroup> ProvideLibrary();
	}

	/// <summary>
	/// Composite search provider interface maintaining full backward compatibility.
	/// Implements <see cref="ISingleSearchProvider"/>, <see cref="IGroupSearchProvider"/>, and <see cref="ILibrarySearchProvider"/>.
	/// </summary>
	public interface ISearchProvider : ISingleSearchProvider, IGroupSearchProvider, ILibrarySearchProvider
	{
		/// <summary>
		/// Enumeration indicating the scope of data provided by this search provider.
		/// </summary>
		public enum Method { None, Single, Group, Library }

		/// <summary>
		/// Determines which method of search provision is currently supported.
		/// </summary>
		/// <returns>The supported <see cref="Method"/>.</returns>
		Method ProvideMethod();
	}

	/// <summary>
	/// Endpoint capable of receiving a single <see cref="QuerySearch"/>.
	/// </summary>
	public interface ISearchReceiver : ISearchEndpoint
	{
		/// <summary>
		/// Gets the display name of this receiver.
		/// </summary>
		string ReceiveName { get; }

		/// <summary>
		/// Gets the clone arguments used when preparing a search for this receiver.
		/// </summary>
		QuerySearch.CloneArgs CloneArgs { get; }

		/// <summary>
		/// Determines whether this receiver is currently valid and ready to receive.
		/// </summary>
		/// <returns><c>true</c> if the receiver can receive; otherwise, <c>false</c>.</returns>
		bool CanReceive();

		/// <summary>
		/// Receives a single search.
		/// </summary>
		/// <param name="search">The search being transferred.</param>
		void Receive(QuerySearch search);
	}

	/// <summary>
	/// Endpoint capable of receiving a <see cref="SearchGroup"/>.
	/// </summary>
	public interface ISearchGroupReceiver : ISearchEndpoint
	{
		/// <summary>
		/// Gets the display name of this receiver.
		/// </summary>
		string ReceiveName { get; }

		/// <summary>
		/// Gets the clone arguments used when preparing a search group for this receiver.
		/// </summary>
		QuerySearch.CloneArgs CloneArgs { get; }

		/// <summary>
		/// Determines whether this receiver is currently valid and ready to receive.
		/// </summary>
		/// <returns><c>true</c> if the receiver can receive; otherwise, <c>false</c>.</returns>
		bool CanReceive();

		/// <summary>
		/// Receives a search group.
		/// </summary>
		/// <param name="search">The search group being transferred.</param>
		void Receive(SearchGroup search);
	}

	/// <summary>
	/// Endpoint capable of receiving an entire search library.
	/// </summary>
	public interface ISearchLibraryReceiver : ISearchEndpoint
	{
		/// <summary>
		/// Gets the display name of this receiver.
		/// </summary>
		string ReceiveName { get; }

		/// <summary>
		/// Gets the clone arguments used when preparing a search library for this receiver.
		/// </summary>
		QuerySearch.CloneArgs CloneArgs { get; }

		/// <summary>
		/// Determines whether this receiver is currently valid and ready to receive.
		/// </summary>
		/// <returns><c>true</c> if the receiver can receive; otherwise, <c>false</c>.</returns>
		bool CanReceive();

		/// <summary>
		/// Receives a library of search groups.
		/// </summary>
		/// <param name="search">The list of search groups being transferred.</param>
		void Receive(List<SearchGroup> search);
	}

	/// <summary>
	/// Extends <see cref="ISearchGroupReceiver"/> to provide custom float menu options when exporting.
	/// </summary>
	public interface ISearchGroupReceiverFloat : ISearchGroupReceiver
	{
		/// <summary>
		/// Generates float menu options for exporting a search group.
		/// </summary>
		/// <param name="search">The search group being exported.</param>
		/// <returns>A list of float menu options.</returns>
		List<FloatMenuOption> ReceiveFloat(SearchGroup search);
	}

	/// <summary>
	/// Extends <see cref="ISearchReceiver"/> to provide custom float menu options when exporting.
	/// </summary>
	public interface ISearchReceiverFloat : ISearchReceiver
	{
		/// <summary>
		/// Generates float menu options for exporting a query search.
		/// </summary>
		/// <param name="search">The query search being exported.</param>
		/// <returns>A list of float menu options.</returns>
		List<FloatMenuOption> ReceiveFloat(QuerySearch search);
	}

	/// <summary>
	/// Registry contract managing the collection of search providers and receivers.
	/// Adheres to Dependency Inversion Principle (DIP).
	/// </summary>
	public interface ISearchTransferRegistry
	{
		/// <summary>Gets the list of registered single-search receivers.</summary>
		List<ISearchReceiver> Receivers { get; }

		/// <summary>Gets the list of registered search-group receivers.</summary>
		List<ISearchGroupReceiver> GroupReceivers { get; }

		/// <summary>Gets the list of registered search-library receivers.</summary>
		List<ISearchLibraryReceiver> LibraryReceivers { get; }

		/// <summary>Gets the list of registered search providers.</summary>
		List<ISearchProvider> Providers { get; }

		/// <summary>
		/// Registers an object that implements any search receiver or provider interfaces.
		/// </summary>
		/// <param name="obj">The receiver or provider instance to register.</param>
		void Register(object obj);

		/// <summary>
		/// Deregisters an object from all receiver and provider lists.
		/// </summary>
		/// <param name="obj">The receiver or provider instance to deregister.</param>
		void Deregister(object obj);
	}

	/// <summary>
	/// Default implementation of <see cref="ISearchTransferRegistry"/>.
	/// </summary>
	public class SearchTransferRegistry : ISearchTransferRegistry
	{
		private static SearchTransferRegistry _instance;
		public static SearchTransferRegistry Instance => _instance ??= new SearchTransferRegistry();

		public List<ISearchReceiver> Receivers { get; } = new();
		public List<ISearchGroupReceiver> GroupReceivers { get; } = new();
		public List<ISearchLibraryReceiver> LibraryReceivers { get; } = new();
		public List<ISearchProvider> Providers { get; } = new();

		public void Register(object obj)
		{
			if (obj is ISearchReceiver receiver && !Receivers.Contains(receiver))
				Receivers.Add(receiver);
			if (obj is ISearchGroupReceiver greceiver && !GroupReceivers.Contains(greceiver))
				GroupReceivers.Add(greceiver);
			if (obj is ISearchLibraryReceiver lreceiver && !LibraryReceivers.Contains(lreceiver))
				LibraryReceivers.Add(lreceiver);
			if (obj is ISearchProvider provider && !Providers.Contains(provider))
				Providers.Add(provider);
		}

		public void Deregister(object obj)
		{
			if (obj is ISearchReceiver receiver)
				Receivers.Remove(receiver);
			if (obj is ISearchGroupReceiver greceiver)
				GroupReceivers.Remove(greceiver);
			if (obj is ISearchLibraryReceiver lreceiver)
				LibraryReceivers.Remove(lreceiver);
			if (obj is ISearchProvider provider)
				Providers.Remove(provider);
		}
	}

	/// <summary>
	/// Static registry facade maintaining full backward compatibility with existing mods and callers.
	/// Delegates to <see cref="SearchTransferRegistry.Instance"/>.
	/// </summary>
	public static class SearchTransfer
	{
		public static List<ISearchReceiver> receivers => SearchTransferRegistry.Instance.Receivers;
		public static List<ISearchGroupReceiver> groupReceivers => SearchTransferRegistry.Instance.GroupReceivers;
		public static List<ISearchLibraryReceiver> libraryReceivers => SearchTransferRegistry.Instance.LibraryReceivers;
		public static List<ISearchProvider> providers => SearchTransferRegistry.Instance.Providers;

		/// <summary>
		/// Registers an endpoint instance across all applicable receiver and provider registries.
		/// </summary>
		/// <param name="obj">The endpoint object to register.</param>
		public static void Register(object obj) => SearchTransferRegistry.Instance.Register(obj);

		/// <summary>
		/// Deregisters an endpoint instance from all applicable receiver and provider registries.
		/// </summary>
		/// <param name="obj">The endpoint object to deregister.</param>
		public static void Deregister(object obj) => SearchTransferRegistry.Instance.Deregister(obj);
	}

	/// <summary>
	/// Handles search transfer via the system clipboard.
	/// Implements multiple segregated interfaces for single, group, and library search transfers.
	/// </summary>
	[StaticConstructorOnStartup]
	public class ClipboardTransfer : ISearchReceiver, ISearchProvider, ISearchGroupReceiver, ISearchLibraryReceiver
	{
		static ClipboardTransfer()
		{
			SearchTransfer.Register(new ClipboardTransfer());
		}

		public string Source => null; // Always applicable across all sources

		public string ReceiveName => "TD.CopyToClipboard".Translate();
		public string ProvideName => "TD.PasteFromClipboard".Translate();

		public QuerySearch.CloneArgs CloneArgs => default;
		public bool CanReceive() => true;

		public void Receive(QueryHolder holder)
		{
			if (holder is QuerySearch search)
				Receive(search);
			else
				Receive(holder.CloneAsSearch());
		}

		public void Receive(QuerySearch search)
		{
			GUIUtility.systemCopyBuffer = ScribeXmlFromString.SaveAsString(search);
		}

		public void Receive(SearchGroup group)
		{
			GUIUtility.systemCopyBuffer = ScribeXmlFromString.SaveAsString(group);
		}

		public void Receive(List<SearchGroup> library)
		{
			GUIUtility.systemCopyBuffer = ScribeXmlFromString.SaveListAsString(library);
		}

		public ISearchProvider.Method ProvideMethod()
		{
			string clipboard = GUIUtility.systemCopyBuffer;
			return ScribeXmlFromString.IsValid<QuerySearch>(clipboard) ? ISearchProvider.Method.Single
				: ScribeXmlFromString.IsValid<SearchGroup>(clipboard) ? ISearchProvider.Method.Group
				: ScribeXmlFromString.IsValidList<SearchGroup>(clipboard) ? ISearchProvider.Method.Library
				: ISearchProvider.Method.None;
		}

		public QuerySearch ProvideSingle()
		{
			string clipboard = GUIUtility.systemCopyBuffer;
			return ScribeXmlFromString.LoadFromString<QuerySearch>(clipboard);
		}

		public SearchGroup ProvideGroup()
		{
			string clipboard = GUIUtility.systemCopyBuffer;
			return ScribeXmlFromString.LoadFromString<SearchGroup>(clipboard, null, null);
		}

		public List<SearchGroup> ProvideLibrary()
		{
			string clipboard = GUIUtility.systemCopyBuffer;
			return ScribeXmlFromString.LoadListFromString<SearchGroup>(clipboard, null, null);
		}
	}

	/// <summary>
	/// Provides sample searches loaded from the mod's About/DefaultSearches.xml file.
	/// Follows the Interface Segregation Principle (ISP) as a library search provider.
	/// </summary>
	[StaticConstructorOnStartup]
	public class DefaultSearches : ISearchProvider, ILibrarySearchProvider
	{
		static DefaultSearches()
		{
			SearchTransfer.Register(new DefaultSearches());
		}

		public string Source => "=" + Settings.StorageTransferTag;

		public string ProvideName => "Sample Searches";

		public ISearchProvider.Method ProvideMethod() => ISearchProvider.Method.Library;
		public QuerySearch ProvideSingle() => null;
		public SearchGroup ProvideGroup() => null;

		private static List<SearchGroup> _library;
		private static List<SearchGroup> Library => _library ??= ScribeXmlFromString.LoadListFromString<SearchGroup>(
			File.ReadAllText(
				GenFile.ResolveCaseInsensitiveFilePath(
					LoadedModManager.GetMod<Mod>().Content.ModMetaData.RootDir.FullName
					+ Path.DirectorySeparatorChar + "About", "DefaultSearches.xml")),
			null, null);

		public static List<SearchGroup> CopyLibrary => Library.Select(g => g.Clone(default)).ToList();

		public List<SearchGroup> ProvideLibrary() => Library;
	}
}
