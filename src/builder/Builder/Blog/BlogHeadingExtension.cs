using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace OwlDomain.Website.Builder.Blog;

internal sealed class BlogHeadingExtension : IMarkdownExtension
{
	#region Nested types
	private sealed class Renderer : HeadingRenderer
	{
		#region Fields
		private bool _hadArticle = false;
		private bool _hadSection = false;
		#endregion

		#region Methods
		protected override void Write(HtmlRenderer renderer, HeadingBlock obj)
		{
			HtmlAttributes attributes = obj.GetAttributes();
			obj.Level++;

			if (obj.Level is 2)
			{
				attributes.Id ??= "start";
				_hadArticle = true;
				_hadSection = false;

				WriteSection(renderer, obj, attributes.Id, isArticle: true);
				attributes.Id = null;

				return;
			}

			if (obj.Level is 3)
			{
				if (_hadArticle && _hadSection)
				{
					renderer.PopIndent();
					renderer.WriteLine("</section>");
				}

				_hadSection = true;
				WriteSection(renderer, obj, attributes.Id);
				attributes.Id = null;

				return;
			}

			base.Write(renderer, obj);
		}

		private void WriteSection(HtmlRenderer renderer, HeadingBlock obj, string? id, bool isArticle = false)
		{
			string tag = isArticle ? "article" : "section";
			if (id is null)
			{
				renderer.WriteLine($"<{tag}>");
				renderer.PushIndent("\t");

				base.Write(renderer, obj);

				return;
			}

			string title = isArticle ? "Link to the start of the post." : "Link to this section of the post.";

			renderer.WriteLine($"<{tag} id=\"{id}\">");
			renderer.PushIndent("\t");

			renderer.WriteLine($"<a href=\"#{id}\" title=\"{title}\">");
			renderer.PushIndent("\t");
			base.Write(renderer, obj);
			renderer.PopIndent();
			renderer.WriteLine("</a>");
		}
		#endregion
	}
	#endregion

	#region Methods
	public void Setup(MarkdownPipelineBuilder pipeline) { }
	public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
	{
		if (renderer is HtmlRenderer html)
		{
			html.ObjectRenderers.TryRemove<HeadingRenderer>();
			html.ObjectRenderers.Add(new Renderer());
		}
	}
	#endregion
}

public static class HeadingExtensions
{
	extension(MarkdownPipelineBuilder pipeline)
	{
		#region Methods
		public MarkdownPipelineBuilder UseBlogHeadings()
		{
			pipeline.Extensions.AddIfNotAlready<BlogHeadingExtension>();
			return pipeline;
		}
		#endregion
	}
}
