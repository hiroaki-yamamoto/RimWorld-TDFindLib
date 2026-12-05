using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TD_Find_Lib;
using Verse;

namespace TD_Find_Lib.Tests
{
	/// <summary>
	/// Registers runtime assembly resolution prior to JIT compilation of RimWorld types.
	/// </summary>
	/// <remarks>
	/// Kept separate from <see cref="TestAssemblyInitializer"/> so the CLR does not attempt to load
	/// RimWorld assemblies before <see cref="Register"/> executes.
	/// </remarks>
	internal static class TestModuleInitializer
	{
		private static string s_rimworldAssemblyDir;
		private static bool s_initialized;

		/// <summary>
		/// Runs automatically when the test assembly loads, registering dynamic RimWorld assembly resolution.
		/// </summary>
		[ModuleInitializer]
		internal static void Register()
		{
			if (s_initialized)
			{
				return;
			}

			s_initialized = true;
			s_rimworldAssemblyDir = RimWorldAssemblyLocator.FindRimWorldAssemblyDirectory(typeof(TestModuleInitializer).Assembly);

			AssemblyLoadContext.Default.Resolving += OnAssemblyLoadContextResolving;
			AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
		}

		internal static string RimWorldAssemblyDirectory => s_rimworldAssemblyDir;

		private static Assembly OnAssemblyLoadContextResolving(AssemblyLoadContext context, AssemblyName assemblyName)
		{
			return ResolveFromRimWorldDirectory(assemblyName, context.LoadFromAssemblyPath);
		}

		private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
		{
			AssemblyName requested = new(args.Name);
			string simpleName = requested.Name;
			if (string.IsNullOrEmpty(simpleName))
			{
				return null;
			}

			// Return already-loaded assembly from the default ALC to preserve runtime type identity.
			Assembly loaded = AssemblyLoadContext.Default.Assemblies
				.FirstOrDefault(a => string.Equals(a.GetName().Name, simpleName, StringComparison.OrdinalIgnoreCase));
			if (loaded != null)
			{
				return loaded;
			}

			return ResolveFromRimWorldDirectory(requested, AssemblyLoadContext.Default.LoadFromAssemblyPath);
		}

		private static Assembly ResolveFromRimWorldDirectory(AssemblyName assemblyName, Func<string, Assembly> loader)
		{
			string simpleName = assemblyName?.Name;
			if (string.IsNullOrEmpty(simpleName))
			{
				return null;
			}

			// Skip satellite resource assemblies; .NET shared framework and app-local assemblies already resolve before Resolving fires.
			if (simpleName.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}

			if (!string.IsNullOrEmpty(s_rimworldAssemblyDir) && Directory.Exists(s_rimworldAssemblyDir))
			{
				string candidate = Path.Combine(s_rimworldAssemblyDir, simpleName + ".dll");
				if (File.Exists(candidate))
				{
					return loader(candidate);
				}
			}

			return null;
		}
	}

	/// <summary>
	/// Assembly-level test initializer configuring headless GUI factory overrides for RimWorld and mod dependencies.
	/// </summary>
	[TestClass]
	public static class TestAssemblyInitializer
	{
		/// <summary>
		/// Initializes headless UI factory overrides prior to running any unit tests.
		/// </summary>
		/// <param name="context">The MSTest test context.</param>
		[AssemblyInitialize]
		public static void Initialize(TestContext context)
		{
			if (string.IsNullOrEmpty(TestModuleInitializer.RimWorldAssemblyDirectory))
			{
				throw new InvalidOperationException(
					$"Could not locate RimWorld's runtime assembly directory (Assembly-CSharp.dll). " +
					$"Set the '{RimWorldAssemblyLocator.RimWorldDirEnvVar}' environment variable or build with '-p:RimWorldDir=<path>'.");
			}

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
	}
}
