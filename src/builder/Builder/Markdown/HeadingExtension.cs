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
				if (attributes.Id is not null)
				{
					renderer.WriteLine($"<section id=\"{attributes.Id}\">");
					attributes.Id = null;
				}
				else
					renderer.WriteLine("<section>");

				renderer.PushIndent("\t");
			}

			if (obj.Level is 1)
				obj.Level = 2;

			base.Write(renderer, obj);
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
