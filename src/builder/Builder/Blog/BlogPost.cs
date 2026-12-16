using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Yaml;
using Markdig.Renderers;
using Markdig.Syntax;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

using IODirectory = System.IO.Directory;

namespace OwlDomain.Website.Builder.Blog;

public interface IBlogPost
{
	#region Properties
	string Directory { get; }
	string MarkdownPath { get; }
	int PostOfTheDay { get; }
	string Link { get; }
	#endregion

	#region Metadata properties
	string Id { get; }
	string Author { get; }
	DateTime Date { get; }
	DateTime ModifiedOn { get; }
	#endregion

	#region Calculated properties
	int WordCount { get; }
	string Title { get; }
	string Summary { get; }
	string PlainSummary { get; }
	#endregion
}

public sealed class BlogPost : IBlogPost
{
	#region Properties
	public required string Directory { get; init; }
	public required string MarkdownPath { get; init; }
	public required int PostOfTheDay { get; init; }
	public string Link => $"/blog/{Date.Year}/{Date.Month}/{Date.Day}/{PostOfTheDay}";
	#endregion

	#region Metadata properties
	public required string Id { get; init; }
	public required string Author { get; init; }
	public required DateTime Date { get; init; }
	public required DateTime ModifiedOn { get; init; }
	#endregion

	#region Calculated properties
	public required int WordCount { get; init; }
	public required string Title { get; init; }
	public required string Summary { get; init; }
	public required string PlainSummary { get; init; }
	#endregion

	#region Functions
	public static IReadOnlyCollection<IBlogPost> Discover(string directory)
	{
		List<IBlogPost> posts = [];

		foreach (string entry in EnumeratePosts(directory))
		{
			IBlogPost post = FromDirectory(entry);
			posts.Add(post);
		}

		return posts;
	}
	public static IBlogPost FromDirectory(string directory)
	{
		string markdownPath = IODirectory.GetFiles(directory, "*.md").Single();
		BlogYaml yaml = GetBlogMetadataFromFile(markdownPath, out BlogMarkdown blogMarkdown);

		string id = yaml.Id;
		string author = yaml.Author;
		DateTime date = yaml.Date;

		return new BlogPost()
		{
			Directory = directory,
			MarkdownPath = markdownPath,
			PostOfTheDay = int.Parse(Path.GetFileName(directory)),

			Id = id,
			Author = author,
			Date = date,
			ModifiedOn = yaml.Modified,

			WordCount = GetWordCount(blogMarkdown.PlainText),
			Title = blogMarkdown.Title,
			Summary = blogMarkdown.Summary,
			PlainSummary = GetPlainSummary(blogMarkdown.Summary)
		};
	}
	#endregion

	#region Helpers
	private static IEnumerable<string> EnumeratePosts(string directory)
	{
		foreach (string year in IODirectory.GetDirectories(directory))
			foreach (string month in IODirectory.GetDirectories(year))
				foreach (string day in IODirectory.GetDirectories(month))
					foreach (string entry in IODirectory.GetDirectories(day))
						yield return entry;
	}
	private static BlogYaml GetBlogMetadataFromFile(string markdownPath, out BlogMarkdown blogMarkdown)
	{
		MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
			.UseYamlFrontMatter()
			.UseGenericAttributes()
			.Build()
		;

		string markdown = File.ReadAllText(markdownPath);

		MarkdownDocument document = Markdig.Markdown.Parse(markdown, pipeline);
		YamlFrontMatterBlock? yamlBlock = document.Descendants<YamlFrontMatterBlock>().FirstOrDefault();

		if (yamlBlock is null)
			ThrowHelper.ThrowInvalidOperationException($"Expected the blog post file '{markdownPath}' to have a YAML front matter block.");

		string yamlText = yamlBlock.Lines.ToString();
		BlogYaml yaml = GetBlogMetadata(yamlText);

		blogMarkdown = new()
		{
			PlainText = GetPlainText(pipeline, document),
			Title = GetTitle(document),
			Summary = GetSummary(document),
		};

		return yaml;
	}
	private static BlogYaml GetBlogMetadata(string yamlText)
	{
		IDeserializer deserializer = new DeserializerBuilder()
					.WithNamingConvention(UnderscoredNamingConvention.Instance)  // see height_in_inches in sample yml
					.Build();

		BlogYaml yaml = deserializer.Deserialize<BlogYaml>(yamlText);
		return yaml;
	}
	private static string GetPlainText(MarkdownPipeline pipeline, MarkdownDocument document)
	{
		using StringWriter writer = new();
		HtmlRenderer renderer = new(writer)
		{
			EnableHtmlForBlock = false,
			EnableHtmlForInline = false,
			EnableHtmlEscape = false,
		};

		pipeline.Setup(renderer);

		renderer.Render(document);
		writer.Flush();

		return writer.ToString();
	}
	private static string GetTitle(MarkdownDocument document)
	{
		string html = document.ToHtml();
		Match match = Regex.Match(html, @">(.+)</h1>");
		string title = match.Groups[1].Value;

		return title;
	}
	private static string GetSummary(MarkdownDocument document)
	{
		string html = document.ToHtml();
		Match match = Regex.Match(html.ReplaceLineEndings(" "), @"<p>(.+?)</p>");
		string title = match.Groups[1].Value;

		return title;
	}
	private static string GetPlainSummary(string summary)
	{
		summary = summary.ReplaceLineEndings(" ");
		summary = Regex.Replace(summary, @"<.*?>", "");
		summary = Regex.Replace(summary, @"\s{2,}", " ");

		return summary;
	}
	private static int GetWordCount(string text)
	{
		// Note(Nightowl): Very naive, improve layer;
		string[] words = text.Split([" ", "\n"], StringSplitOptions.RemoveEmptyEntries);

		return words.Length;
	}
	#endregion
}
