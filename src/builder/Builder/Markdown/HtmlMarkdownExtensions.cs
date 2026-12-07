using Markdig;

namespace OwlDomain.Website.Builder.Markdown;

public static class HtmlMarkdownExtensions
{
	extension(HtmlBuilder builder)
	{
		#region Methods
		public HtmlBuilder FromMarkdownFile(string root, string relativePath)
		{
			string path = Path.Combine(root, relativePath);
			return builder.FromMarkdownFile(path);
		}
		public HtmlBuilder FromMarkdownFile(string path)
		{
			string markdown = File.ReadAllText(path);
			return builder.FromMarkdown(markdown, path);
		}
		public HtmlBuilder FromMarkdown(string markdown, string? file = null)
		{
			MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
				.UseYamlFrontMatter()
				.TryUseFileLinks(file)
				.UseGenericAttributes()
				.UseCustomHeadings()
				.Build()
			;

			using (builder.Block("article"))
			{
				Markdig.Markdown.ToHtml(markdown, builder.Text, pipeline);
				builder.Text.WriteLine("</section>");
			}

			return builder;
		}
		#endregion
	}
}
