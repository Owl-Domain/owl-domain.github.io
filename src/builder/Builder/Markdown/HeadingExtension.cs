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
		#region Fields
		private static readonly string[] HeadingTexts =
		[
			"h1",
			"h2",
			"h3",
			"h4",
			"h5",
			"h6",
		];
		#endregion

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

				string? id = attributes.Id;
				attributes.Id = null;

				WriteSection(renderer, obj, id);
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

			WriteHeadingStart(renderer, obj);
			renderer.Write($"<a href=\"#{id}\" title=\"Link to this section.\" class=\"internal-link, anchor-link\">");

			renderer.WriteLeafInline(obj);

			renderer.Write("</a>");
			WriteHeadingEnd(renderer, obj);
		}
		#endregion

		#region Helpers
		private void WriteHeadingStart(HtmlRenderer renderer, HeadingBlock obj)
		{
			int index = obj.Level - 1;
			string[] headings = HeadingTexts;

			string headingText = ((uint)index < (uint)headings.Length)
				 ? headings[index]
				 : $"h{obj.Level}";

			if (renderer.EnableHtmlForBlock)
			{
				renderer.Write('<');
				renderer.Writer.Write(headingText);
				renderer.WriteAttributes(obj);
				renderer.Writer.Write('>');
			}
		}
		private void WriteHeadingEnd(HtmlRenderer renderer, HeadingBlock obj)
		{
			int index = obj.Level - 1;
			string[] headings = HeadingTexts;

			string headingText = ((uint)index < (uint)headings.Length)
				 ? headings[index]
				 : $"h{obj.Level}";

			if (renderer.EnableHtmlForBlock)
			{
				renderer.Write("</");
				renderer.Writer.Write(headingText);
				renderer.WriteLine('>');
			}

			renderer.EnsureLine();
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
