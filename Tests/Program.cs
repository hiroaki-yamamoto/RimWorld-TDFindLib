using System;

namespace TD_Find_Lib.Tests
{
	internal static class Program
	{
		private static int Main()
		{
			Console.WriteLine("Executing TD Find Lib Standalone Unit Tests...");
			try
			{
				UnitTests.RunStandaloneTests();
				Console.WriteLine("SUCCESS: All standalone tests passed!");
				return 0;
			}
			catch (Exception ex)
			{
				Console.ForegroundColor = ConsoleColor.Red;
				Console.WriteLine($"FAILED: {ex.Message}");
				Console.WriteLine(ex.StackTrace);
				Console.ResetColor();
				return 1;
			}
		}
	}
}
