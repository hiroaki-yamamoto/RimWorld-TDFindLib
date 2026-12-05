using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Unit tests for <see cref="RimWorldAssemblyLocator"/> verifying dynamic RimWorld
	/// assembly directory discovery without hardcoded relative paths.
	/// </summary>
	[TestClass]
	public class RimWorldAssemblyLocatorTests
	{
		private string _tempRoot;

		[TestInitialize]
		public void Setup()
		{
			_tempRoot = Path.Combine(Path.GetTempPath(), "TDFindLib_LocatorTests_" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_tempRoot);
		}

		[TestCleanup]
		public void Cleanup()
		{
			if (Directory.Exists(_tempRoot))
			{
				Directory.Delete(_tempRoot, recursive: true);
			}
		}

		[TestMethod]
		public void ParseSteamLibraryPaths_ExtractsAndUnescapesPaths()
		{
			string vdf = """
				"libraryfolders"
				{
					"0"
					{
						"path"		"C:\\Program Files (x86)\\Steam"
						"label"		""
					}
					"1"
					{
						"path"		"D:\\SteamLibrary"
						"label"		"Games"
					}
				}
				""";

			IReadOnlyList<string> result = RimWorldAssemblyLocator.ParseSteamLibraryPaths(vdf);

			Assert.AreEqual(2, result.Count);
			Assert.AreEqual(@"C:\Program Files (x86)\Steam", result[0]);
			Assert.AreEqual(@"D:\SteamLibrary", result[1]);
		}

		[TestMethod]
		public void ParseSteamLibraryPaths_NullOrEmpty_ReturnsEmpty()
		{
			Assert.AreEqual(0, RimWorldAssemblyLocator.ParseSteamLibraryPaths(null).Count);
			Assert.AreEqual(0, RimWorldAssemblyLocator.ParseSteamLibraryPaths(string.Empty).Count);
		}

		[TestMethod]
		public void ResolveInstallDirectory_RejectsRefDirectoryWithoutInstallMarker()
		{
			string fakeRefDir = Path.Combine(_tempRoot, "ref", "net10.0");
			Directory.CreateDirectory(fakeRefDir);
			File.WriteAllBytes(Path.Combine(fakeRefDir, "Assembly-CSharp.dll"), Array.Empty<byte>());

			Assert.IsNull(RimWorldAssemblyLocator.ResolveInstallDirectory(fakeRefDir));
		}

		[TestMethod]
		public void ResolveInstallDirectory_FindsRootAndManagedLayouts()
		{
			// RimWorld 1.7+ root layout
			string rootLayout = Path.Combine(_tempRoot, "RW17");
			Directory.CreateDirectory(Path.Combine(rootLayout, "Data"));
			File.WriteAllBytes(Path.Combine(rootLayout, "Assembly-CSharp.dll"), Array.Empty<byte>());

			Assert.AreEqual(Path.GetFullPath(rootLayout), RimWorldAssemblyLocator.ResolveInstallDirectory(rootLayout));

			// Legacy RimWorldWin64_Data/Managed layout
			string legacyLayout = Path.Combine(_tempRoot, "RW16");
			string managedDir = Path.Combine(legacyLayout, "RimWorldWin64_Data", "Managed");
			Directory.CreateDirectory(managedDir);
			File.WriteAllBytes(Path.Combine(legacyLayout, "RimWorldWin64.exe"), Array.Empty<byte>());
			File.WriteAllBytes(Path.Combine(managedDir, "Assembly-CSharp.dll"), Array.Empty<byte>());

			Assert.AreEqual(Path.GetFullPath(managedDir), RimWorldAssemblyLocator.ResolveInstallDirectory(legacyLayout));
		}

		[TestMethod]
		public void FindInAncestors_DiscoversInstallDirectoryAtArbitraryDepth()
		{
			string installDir = Path.Combine(_tempRoot, "RimWorld");
			Directory.CreateDirectory(Path.Combine(installDir, "Data"));
			File.WriteAllBytes(Path.Combine(installDir, "Assembly-CSharp.dll"), Array.Empty<byte>());

			string deepNestedDir = Path.Combine(installDir, "Mods", "Sub", "Repo", "Tests", "bin", "Debug", "net10.0");
			Directory.CreateDirectory(deepNestedDir);

			string found = RimWorldAssemblyLocator.FindInAncestors(deepNestedDir);

			Assert.AreEqual(Path.GetFullPath(installDir), found);
		}

		[TestMethod]
		public void FindRimWorldAssemblyDirectory_RespectsEnvironmentVariableOverride()
		{
			string customDir = Path.Combine(_tempRoot, "CustomRimWorld");
			Directory.CreateDirectory(customDir);
			File.WriteAllBytes(Path.Combine(customDir, "Assembly-CSharp.dll"), Array.Empty<byte>());

			string previous = Environment.GetEnvironmentVariable(RimWorldAssemblyLocator.RimWorldDirEnvVar);
			try
			{
				Environment.SetEnvironmentVariable(RimWorldAssemblyLocator.RimWorldDirEnvVar, customDir);
				string found = RimWorldAssemblyLocator.FindRimWorldAssemblyDirectory(typeof(RimWorldAssemblyLocatorTests).Assembly);
				Assert.AreEqual(Path.GetFullPath(customDir), found);
			}
			finally
			{
				Environment.SetEnvironmentVariable(RimWorldAssemblyLocator.RimWorldDirEnvVar, previous);
			}
		}
	}
}
