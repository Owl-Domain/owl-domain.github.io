using Markdig;

namespace OwlDomain.Website.Builder.Blog;

public static class BlogMarkdownExtensions
{
	extension(HtmlBuilder builder)
	{
		#region Methods
		public HtmlBuilder FromBlogMarkdownFile(string root, string relativePath)
		{
			string path = Path.Combine(root, relativePath);
			return builder.FromBlogMarkdownFile(path);
		}
		public HtmlBuilder FromBlogMarkdownFile(string path)
		{
			string markdown = File.ReadAllText(path);
			return builder.FromBlogMarkdown(markdown, path);
		}
		public HtmlBuilder FromBlogMarkdown(string markdown, string? file = null)
		{
			MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
				.UseYamlFrontMatter()
				.TryUseFileLinks(file)
				.UseGenericAttributes()
				.UseBlogHeadings()
				.Build()
			;

			Markdig.Markdown.ToHtml(markdown, builder.Text, pipeline);
			using (builder.Text.Indented())
				builder.Text.WriteLine("</section>");

			builder.Text.WriteLine("</article>");

			return builder;
		}
		#endregion
	}
}
