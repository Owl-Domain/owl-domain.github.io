namespace OwlDomain.Website.Builder;

class Program
{
	#region Functions
	public static void Main(string[] args)
	{
		string root = GetRootDirectory();
		string input = GetInputDirectory(root);
		string output = GetOutputDirectory(root);

		Console.WriteLine($"Root: {root}");
		Console.WriteLine($"Input: {input}");
		Console.WriteLine($"Output: {output}");
		Console.WriteLine();

		if (Directory.Exists(input) is false)
		{
			Console.Error.WriteLine("The input directory does not exist.");
			ThrowHelper.ThrowInvalidOperationException($"The input directory ({input}) does not exist.");
		}

		if (Directory.Exists(output))
			Directory.Delete(output, true);

		Directory.CreateDirectory(output);

		CopyGeneralAssets(input, output);
		BuildHomepage(input, output);
	}
	private static void CopyGeneralAssets(string input, string output)
	{
		void Copy(string relativeInput, string? relativeOutput = null)
		{
			relativeOutput ??= relativeInput;

			string fullInput = Path.Combine(input, "assets", relativeInput);
			string fullOutput = Path.Combine(output, "assets", relativeOutput);

			string? directory = Path.GetDirectoryName(fullOutput);
			if (directory is not null)
				Directory.CreateDirectory(directory);

			File.Copy(fullInput, fullOutput, overwrite: true);
		}

		Copy("icon.png");
	}
	private static void BuildHomepage(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain",
			description: "An organisation dedicated to improving the world, and our quality of life."))
		{

		}
	}
	#endregion

	#region Helpers
	static bool IsRootDirectory(string directory) => Directory.EnumerateFiles(directory, "*.slnx").Any();
	private static string GetRootDirectory()
	{
		string? directory = Environment.CurrentDirectory;
		while (directory is not null)
		{
			if (IsRootDirectory(directory))
				return directory;

			directory = Path.GetDirectoryName(directory);
		}

		return ThrowHelper.ThrowInvalidOperationException<string>($"Someone the .slnx file could not be found.");
	}
	private static string GetInputDirectory(string root) => Path.Combine(root, "../site");
	private static string GetOutputDirectory(string root) => Path.Combine(root, "../output");
	#endregion
}
