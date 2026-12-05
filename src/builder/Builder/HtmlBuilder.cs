using System.CodeDom.Compiler;

namespace OwlDomain.Website.Builder;

public sealed class HtmlBuilder : IDisposable
{
	#region Fields
	private readonly StringWriter _stringWriter;
	private readonly IndentedTextWriter _writer;
	private readonly string? _target;
	#endregion

	#region Properties
	public IndentedTextWriter Text => _writer;
	#endregion

	#region Constructors
	public HtmlBuilder(string? target = null)
	{
		_stringWriter = new();
		_writer = new(_stringWriter, "\t") { NewLine = "\n" };
		_target = target;
	}
	public HtmlBuilder(string output, string relative) : this(Path.Combine(output, relative)) { }
	#endregion

	#region Methods
	/// <inheritdoc/>
	public override string ToString()
	{
		_writer.Flush();
		return _stringWriter.ToString();
	}
	public void WriteTo(string path)
	{
		string? directory = Path.GetDirectoryName(path);

		if (directory is not null)
			Directory.CreateDirectory(directory);

		using (StreamWriter file = File.CreateText(path))
		{
			string text = ToString();
			file.Write(text);
		}
	}

	public void Dispose()
	{
		if (_target is not null)
			WriteTo(_target);

		_stringWriter.Dispose();
		_writer.Dispose();
	}
	#endregion
}

public static class HtmlBuilderExtensions
{
	extension(HtmlBuilder builder)
	{
		#region Methods
		public HtmlBuilder Meta(
			string? charset = null,
			string? name = null,
			string? property = null,
			string? itemprop = null,
			string? content = null)
		{
			if (charset is null)
				Guard.IsNotNullOrWhiteSpace(content);

			void TryWrite(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
			{
				Guard.IsNotNullOrWhiteSpace(name);

				if (string.IsNullOrWhiteSpace(value))
					return;

				builder.Text.Write($" {name}=\"{value.AttributeEncoded}\"");
			}

			builder.Text.Write("<meta");
			TryWrite(charset);
			TryWrite(name);
			TryWrite(property);
			TryWrite(itemprop);
			TryWrite(content);
			builder.Text.WriteLine(">");

			return builder;
		}
		public HtmlBuilder HeadLink(
			string? rel = null,
			string? sizes = null,
			string? href = null,
			string? color = null)
		{
			void TryWrite(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
			{
				Guard.IsNotNullOrWhiteSpace(name);

				if (string.IsNullOrWhiteSpace(value))
					return;

				builder.Text.Write($" {name}=\"{value.AttributeEncoded}\"");
			}

			builder.Text.Write("<link");
			TryWrite(rel);
			TryWrite(sizes);
			TryWrite(href);
			TryWrite(color);
			builder.Text.WriteLine(">");

			return builder;
		}
		public HtmlBuilder Comment(string comment)
		{
			builder.Text.WriteLine($"<!-- {comment} -->");
			return builder;
		}
		public IDisposable Block(string tag)
		{
			builder.Text.WriteLine($"<{tag}>");
			return builder.Text.Indented(writer => writer.WriteLine($"</{tag}>"));
		}
		public IDisposable Preamble()
		{
			builder.Text.WriteLine("<!DOCTYPE html>");
			builder.Text.WriteLine();
			builder.Text.WriteLine("<html lang=\"en\">");
			return builder.Text.Indented(writer => writer.WriteLine("</html>"));
		}
		public IDisposable Head()
		{
			IDisposable end = builder.Block("head");

			builder.Comment("General metadata");

			builder
				.Meta(charset: "utf-8")
				.Meta(name: "viewport", content: "width=device-width, initial-scale=1")
				.Meta(property: "og:type", content: "website")
				.Meta(name: "theme-color", content: "#16161d");

			builder.Text.WriteLine();

			return end;
		}
		public IDisposable Style() => builder.Block("style");
		public HtmlBuilder AntiFlashBang()
		{
			builder.Comment("Inline some basic CSS to stop the user from getting flash-banged on slow connections");
			using IDisposable defer = builder.Style();

			builder.Text.WriteLine(
			@"html {
				background: radial-gradient(ellipse at top, #171717, transparent), #16161d;
				color: #eeeeee;
			}");

			return builder;
		}
		public HtmlBuilder Title(string title)
		{
			builder.Text.WriteLine();
			builder.Comment("Page title");

			builder.Text.WriteLine($"<title>{title.HtmlEncoded}</title>");
			builder
				.Meta(name: "twitter:title", content: title)
				.Meta(name: "apple-mobile-web-app-title", content: title)
				.Meta(property: "og:title", content: title)
				.Meta(itemprop: "name", content: title)
			;

			return builder;
		}
		public HtmlBuilder Description(string description)
		{
			builder.Text.WriteLine();
			builder
				.Comment("Page description")
				.Meta(name: "description", content: description)
				.Meta(name: "twitter:description", content: description)
				.Meta(name: "description", itemprop: "description", content: description)
				.Meta(property: "og:description", content: description)
				.Meta(itemprop: "description", content: description.MaxLength(200))
			;

			return builder;
		}
		public HtmlBuilder Icon(string? path = null)
		{
			path ??= "/assets/icon.png";
			Uri host = new("https://owldomain.org");
			Uri uri = new(host, path);

			builder.Text.WriteLine();
			builder
				.Comment("Page icon")
				.HeadLink(rel: "icon", sizes: "128x128", href: path)
				.HeadLink(rel: "apple-touch-icon", href: path)
				.HeadLink(rel: "mask-icon", href: path, color: "#171717")
				.Meta(name: "og:image", content: $"{uri}")
			;

			return builder;
		}
		public IDisposable DefaultPreamble(string title, string description)
		{
			IDisposable preamble = builder.Preamble();
			using (builder.Head())
			{
				builder
					.AntiFlashBang()
					.Title(title)
					.Description(description)
					.Icon();


			}

			IDisposable body = builder.Body();

			return builder.Text.Defer(_ =>
			{
				body.Dispose();
				preamble.Dispose();
			});
		}
		public IDisposable Body()
		{
			builder.Text.WriteLine();
			return builder.Block("body");
		}
		#endregion
	}
}
