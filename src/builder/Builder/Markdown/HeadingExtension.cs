using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace OwlDomain.Website.Builder.Markdown;

internal sealed class HeadingExtension : IMarkdownExtension
{
	#region Nested types
	private sealed class Renderer : HeadingRenderer
	{
		#region Methods
		protected override void Write(HtmlRenderer renderer, HeadingBlock obj)
		{
			HtmlAttributes attributes = obj.GetAttributes();
			if (obj.Level is 2)
			{
				renderer.PopIndent();
				renderer.WriteLine("</section>");
			}

			if (obj.Level is 1 or 2)
			{
				if (obj.Level is 1)
					obj.Level = 2;

				WriteSection(renderer, obj, attributes.Id);
				attributes.Id = null;

				return;
			}

			base.Write(renderer, obj);
		}

		private void WriteSection(HtmlRenderer renderer, HeadingBlock obj, string? id)
		{
			if (id is null)
			{
				renderer.WriteLine("<section>");
				renderer.PushIndent("\t");

				base.Write(renderer, obj);

				return;
			}

			renderer.WriteLine($"<section id=\"{id}\">");
			renderer.PushIndent("\t");

			renderer.WriteLine($"<a href=\"#{id}\" title=\"Link to this section.\">");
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
		public MarkdownPipelineBuilder UseCustomHeadings()
		{
			pipeline.Extensions.AddIfNotAlready<HeadingExtension>();
			return pipeline;
		}
		#endregion
	}
}
