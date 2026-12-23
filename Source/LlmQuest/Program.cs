namespace LlmQuest;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		TextWriter? audioLog = null;
		for (var i = 0; i < args.Length; i++)
		{
			if (string.Equals(args[i], "--audio-log", StringComparison.Ordinal) && i + 1 < args.Length)
			{
				var path = args[++i];
				if (!string.IsNullOrWhiteSpace(path))
				{
					var directory = Path.GetDirectoryName(path);
					if (!string.IsNullOrEmpty(directory))
					{
						Directory.CreateDirectory(directory);
					}

					audioLog = new StreamWriter(path, append: true) { AutoFlush = true };
				}
			}
		}

		using var game = new LlmQuestGame(audioLog);
		game.Run();
		audioLog?.Dispose();
	}
}
