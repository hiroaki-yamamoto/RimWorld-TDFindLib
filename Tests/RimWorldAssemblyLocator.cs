using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Locates the local RimWorld runtime directory containing implementation assemblies
	/// without relying on hardcoded relative paths.
	/// </summary>
	/// <remarks>
	/// Must not reference any RimWorld, Unity, or mod assembly types so it can run safely
	/// inside a <see cref="System.Runtime.CompilerServices.ModuleInitializerAttribute"/>.
	/// </remarks>
	internal static class RimWorldAssemblyLocator
	{
		internal const string RimWorldDirEnvVar = "RIMWORLD_DIR";
		private const string RimWorldDirMetadataKey = "RimWorldDir";

		private static readonly Regex SteamVdfPathRegex = new(
			"\"path\"\\s+\"([^\"]+)\"",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		/// <summary>
		/// Attempts to resolve the directory containing RimWorld's runtime assemblies (such as <c>Assembly-CSharp.dll</c>).
		/// </summary>
		/// <param name="testAssembly">Optional test assembly inspected for build-time <c>AssemblyMetadata</c> hints.</param>
		/// <returns>The resolved assembly directory path, or <see langword="null"/> if not found.</returns>
		public static string FindRimWorldAssemblyDirectory(Assembly testAssembly = null)
		{
			// 1. Explicit environment variable override
			string envDir = Environment.GetEnvironmentVariable(RimWorldDirEnvVar);
			string resolved = ResolveExplicitDirectory(envDir);
			if (resolved != null)
			{
				return resolved;
			}

			// 2. Build-time MSBuild property (-p:RimWorldDir=...) embedded as AssemblyMetadata
			Assembly asm = testAssembly ?? typeof(RimWorldAssemblyLocator).Assembly;
			string metadataDir = asm
				.GetCustomAttributes<AssemblyMetadataAttribute>()
				.FirstOrDefault(a => string.Equals(a.Key, RimWorldDirMetadataKey, StringComparison.OrdinalIgnoreCase))
				?.Value;
			resolved = ResolveExplicitDirectory(metadataDir);
			if (resolved != null)
			{
				return resolved;
			}

			// 3. Ancestor directory search (works when the repo resides anywhere beneath a RimWorld installation)
			resolved = FindInAncestors(AppContext.BaseDirectory)
				?? FindInAncestors(TryGetCurrentDirectory());
			if (resolved != null)
			{
				return resolved;
			}

			// 4. Steam library discovery (registry / standard Steam roots + libraryfolders.vdf)
			foreach (string candidate in EnumerateSteamRimWorldCandidates())
			{
				resolved = ResolveInstallDirectory(candidate);
				if (resolved != null)
				{
					return resolved;
				}
			}

			// 5. Common non-Steam / fallback locations
			foreach (string candidate in EnumerateFallbackInstallCandidates())
			{
				resolved = ResolveInstallDirectory(candidate);
				if (resolved != null)
				{
					return resolved;
				}
			}

			return null;
		}

		internal static string ResolveExplicitDirectory(string path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				return null;
			}

			string trimmed = path.Trim();
			if (HasAssemblyCSharp(trimmed))
			{
				return Path.GetFullPath(trimmed);
			}

			return ResolveManagedSubdirectory(trimmed);
		}

		internal static string FindInAncestors(string startDirectory)
		{
			return FindInAncestors(startDirectory, ResolveInstallDirectory);
		}

		internal static string FindInAncestors(string startDirectory, Func<string, string> resolver)
		{
			if (string.IsNullOrWhiteSpace(startDirectory) || resolver == null)
			{
				return null;
			}

			try
			{
				DirectoryInfo current = new(Path.GetFullPath(startDirectory));
				while (current != null)
				{
					string match = resolver(current.FullName);
					if (match != null)
					{
						return match;
					}

					current = current.Parent;
				}
			}
			catch
			{
				// Ignore invalid paths or access restrictions during directory traversal
			}

			return null;
		}

		internal static string ResolveInstallDirectory(string rootDir)
		{
			if (string.IsNullOrWhiteSpace(rootDir) || !Directory.Exists(rootDir))
			{
				return null;
			}

			string fullRoot = Path.GetFullPath(rootDir);

			// Guard against matching build output / NuGet ref folders: require a RimWorld install marker alongside the DLL.
			bool hasInstallMarker =
				Directory.Exists(Path.Combine(fullRoot, "Data")) ||
				File.Exists(Path.Combine(fullRoot, "RimWorldWin64.exe")) ||
				File.Exists(Path.Combine(fullRoot, "RimWorldLinux")) ||
				Directory.Exists(Path.Combine(fullRoot, "RimWorldMac.app"));

			if (!hasInstallMarker)
			{
				return null;
			}

			if (HasAssemblyCSharp(fullRoot))
			{
				return fullRoot;
			}

			return ResolveManagedSubdirectory(fullRoot);
		}

		internal static IReadOnlyList<string> ParseSteamLibraryPaths(string vdfContent)
		{
			List<string> paths = new();
			if (string.IsNullOrWhiteSpace(vdfContent))
			{
				return paths;
			}

			foreach (Match match in SteamVdfPathRegex.Matches(vdfContent))
			{
				string raw = match.Groups[1].Value;
				if (!string.IsNullOrWhiteSpace(raw))
				{
					string unescaped = raw.Replace(@"\\", @"\");
					if (!paths.Contains(unescaped, StringComparer.OrdinalIgnoreCase))
					{
						paths.Add(unescaped);
					}
				}
			}

			return paths;
		}

		private static string ResolveManagedSubdirectory(string rootDir)
		{
			string[] managedCandidates =
			{
				Path.Combine(rootDir, "RimWorldWin64_Data", "Managed"),
				Path.Combine(rootDir, "RimWorldLinux_Data", "Managed"),
				Path.Combine(rootDir, "RimWorldMac.app", "Contents", "Resources", "Data", "Managed"),
			};

			foreach (string candidate in managedCandidates)
			{
				if (HasAssemblyCSharp(candidate))
				{
					return Path.GetFullPath(candidate);
				}
			}

			return null;
		}

		private static bool HasAssemblyCSharp(string dir)
		{
			try
			{
				return !string.IsNullOrWhiteSpace(dir) &&
					File.Exists(Path.Combine(dir, "Assembly-CSharp.dll"));
			}
			catch
			{
				return false;
			}
		}

		private static IEnumerable<string> EnumerateSteamRimWorldCandidates()
		{
			HashSet<string> steamRoots = new(StringComparer.OrdinalIgnoreCase);

			if (OperatingSystem.IsWindows())
			{
				TryAddRegistryPath(steamRoots, RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath");
				TryAddRegistryPath(steamRoots, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
				TryAddRegistryPath(steamRoots, RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath");

				string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
				if (!string.IsNullOrEmpty(programFilesX86))
				{
					steamRoots.Add(Path.Combine(programFilesX86, "Steam"));
				}
			}
			else
			{
				string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
				if (!string.IsNullOrEmpty(home))
				{
					steamRoots.Add(Path.Combine(home, ".local", "share", "Steam"));
					steamRoots.Add(Path.Combine(home, ".steam", "steam"));
					steamRoots.Add(Path.Combine(home, "Library", "Application Support", "Steam"));
				}
			}

			HashSet<string> libraryRoots = new(steamRoots, StringComparer.OrdinalIgnoreCase);
			foreach (string steamRoot in steamRoots)
			{
				string vdfPath = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
				if (!File.Exists(vdfPath))
				{
					continue;
				}

				try
				{
					string content = File.ReadAllText(vdfPath);
					foreach (string lib in ParseSteamLibraryPaths(content))
					{
						libraryRoots.Add(lib);
					}
				}
				catch
				{
					// Ignore unreadable VDF files
				}
			}

			foreach (string library in libraryRoots)
			{
				yield return Path.Combine(library, "steamapps", "common", "RimWorld");
			}
		}

		private static IEnumerable<string> EnumerateFallbackInstallCandidates()
		{
			if (OperatingSystem.IsWindows())
			{
				string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
				string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
				if (!string.IsNullOrEmpty(programFiles))
				{
					yield return Path.Combine(programFiles, "GOG Galaxy", "Games", "RimWorld");
					yield return Path.Combine(programFiles, "Epic Games", "RimWorld");
				}
				if (!string.IsNullOrEmpty(programFilesX86))
				{
					yield return Path.Combine(programFilesX86, "GOG Galaxy", "Games", "RimWorld");
				}
			}
		}

		private static void TryAddRegistryPath(ISet<string> roots, RegistryHive hive, string subKey, string valueName)
		{
			if (!OperatingSystem.IsWindows())
			{
				return;
			}

			try
			{
				using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
				using RegistryKey key = baseKey.OpenSubKey(subKey);
				if (key?.GetValue(valueName) is string path && !string.IsNullOrWhiteSpace(path))
				{
					roots.Add(path);
				}
			}
			catch
			{
				// Registry access may be restricted in sandboxed environments
			}
		}

		private static string TryGetCurrentDirectory()
		{
			try
			{
				return Directory.GetCurrentDirectory();
			}
			catch
			{
				return null;
			}
		}
	}
}
