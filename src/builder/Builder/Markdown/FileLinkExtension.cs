using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Renderers.Html.Inlines;
using Markdig.Syntax.Inlines;

namespace OwlDomain.Website.Builder.Markdown;

internal sealed class FileLinkOptions
{
	#region Properties
	public required string Directory { get; set; }
	public Dictionary<string, string> Translations { get; set; } = [];
	#endregion
}

internal sealed class FileLinkExtension(FileLinkOptions options) : IMarkdownExtension
{
	#region Nested types
	private sealed class Renderer(FileLinkOptions options) : LinkInlineRenderer
	{
		#region Methods
		protected override void Write(HtmlRenderer renderer, LinkInline link)
		{
			if (link.Url is null)
			{
				base.Write(renderer, link);
				return;
			}

			int anchorIndex = link.Url.IndexOf('#');
			string? anchor = anchorIndex >= 0 ? link.Url[anchorIndex..] : null;
			string url = anchor is null ? link.Url : link.Url[..anchorIndex];

			if (Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out Uri? uri))
			{
				HtmlAttributes attributes = link.GetAttributes();

				if (uri.IsAbsoluteUri is false || uri.Host is "" or "owldomain.org")
					attributes.AddClass("internal-link");
				else
				{
					attributes.AddClass("external-link");
					attributes.AddProperty("target", "_blank");

					if (link.Title is null)
						link.Title = "External Link";
					else
						link.Title += " (External Link)";
				}

				base.Write(renderer, link);

				return;
			}

			url = Path.GetFullPath(url, options.Directory);

			if (options.Translations.TryGetValue(url, out string? replacement))
			{
				link.Url = replacement + anchor;
			}

			base.Write(renderer, link);
		}
		#endregion
	}
	#endregion

	#region Methods
	public void Setup(MarkdownPipelineBuilder pipeline) { }
	public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
	{
		if (renderer is RendererBase html)
			html.ObjectRenderers.ReplaceOrAdd<LinkInlineRenderer>(new Renderer(options));
	}
	#endregion
}

internal static class FileLinkExtensions
{
	#region Fields
	private static readonly Dictionary<string, string> DefaultTranslations = [];
	#endregion

	extension(HtmlBuilder)
	{
		#region Functions
		public static void AddTranslation(string inputDirectory, string relativeInput, string relativeOutput)
		{
			string input = Path.Combine(inputDirectory, relativeInput);
			AddTranslation(input, relativeOutput);
		}
		public static void AddTranslation(string inputFile, string relativeOutput)
		{
			DefaultTranslations.Add(inputFile, relativeOutput);
		}
		#endregion
	}

	extension(MarkdownPipelineBuilder pipeline)
	{
		#region Methods
		public MarkdownPipelineBuilder UseFileLinks(FileLinkOptions options)
		{
			pipeline.Extensions.AddIfNotAlready(new FileLinkExtension(options));
			return pipeline;
		}
		public MarkdownPipelineBuilder TryUseFileLinks(string? markdownPath, Dictionary<string, string>? translations = null)
		{
			string? directory = Path.GetDirectoryName(markdownPath);
			if (directory is null)
				return pipeline;

			translations ??= DefaultTranslations;
			FileLinkOptions options = new() { Directory = directory, Translations = translations };

			pipeline.Extensions.AddIfNotAlready<FileLinkExtension>(new(options));
			return pipeline;
		}
		#endregion
	}
}
