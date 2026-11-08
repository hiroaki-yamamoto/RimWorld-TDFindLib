using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Assembly-level test initializer configuring runtime assembly resolution and headless
	/// GUI factory overrides for RimWorld and mod dependencies.
	/// </summary>
	[TestClass]
	public static class TestAssemblyInitializer
	{
		private static string s_rimworldDir;
		private static string s_publicizedDir;

		/// <summary>
		/// Initializes assembly resolution hooks and headless UI factory overrides prior to running any unit tests.
		/// </summary>
		/// <param name="context">The MSTest test context.</param>
		[AssemblyInitialize]
		public static void Initialize(TestContext context)
		{
			string baseDir = AppDomain.CurrentDomain.BaseDirectory;
			s_rimworldDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\.."));
			string sourceObjDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\Source\obj"));
			if (Directory.Exists(sourceObjDir))
			{
				try
				{
					string[] candidates = Directory.GetFiles(sourceObjDir, "Assembly-CSharp.dll", SearchOption.AllDirectories);
					if (candidates.Length > 0)
					{
						s_publicizedDir = Path.GetDirectoryName(candidates[0]);
					}
				}
				catch
				{
					// Fallback to static path if search fails
				}
			}
			if (string.IsNullOrEmpty(s_publicizedDir))
			{
				s_publicizedDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\Source\obj\Debug\PublicizedAssemblies\Assembly-CSharp.8B7360B9DA5CA4474E62083DE8B1ABAD"));
			}

			AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;

			// Configure headless OptionFactory using RuntimeHelpers.GetUninitializedObject (modern .NET API)
			var labelField = typeof(FloatMenuOption).GetField("labelInt", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			SearchTransferMenuBuilder.OptionFactory = (label, action) =>
			{
				var opt = (FloatMenuOption)RuntimeHelpers.GetUninitializedObject(typeof(FloatMenuOption));
				opt.action = action;
				labelField?.SetValue(opt, label);
				return opt;
			};
		}

		private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
		{
			string simpleName = new AssemblyName(args.Name).Name;

			// Ignore standard .NET runtime assemblies so they are loaded from the active framework
			if (simpleName.StartsWith("System.", StringComparison.Ordinal) ||
				simpleName.StartsWith("Microsoft.", StringComparison.Ordinal))
			{
				return null;
			}

			// Check publicized assemblies first for Assembly-CSharp
			if (simpleName == "Assembly-CSharp" && Directory.Exists(s_publicizedDir))
			{
				string publicizedPath = Path.Combine(s_publicizedDir, "Assembly-CSharp.dll");
				if (File.Exists(publicizedPath))
				{
					return Assembly.LoadFrom(publicizedPath);
				}
			}

			// Check RimWorld root directory for engine assemblies (Brutal.*, Waylith.*, UnityStubs, etc.)
			if (!string.IsNullOrEmpty(s_rimworldDir) && Directory.Exists(s_rimworldDir))
			{
				string candidate = Path.Combine(s_rimworldDir, simpleName + ".dll");
				if (File.Exists(candidate))
				{
					return Assembly.LoadFrom(candidate);
				}
			}

			return null;
		}
	}
}
