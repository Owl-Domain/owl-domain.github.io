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
	public Queue<string> Elements { get; } = [];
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
		if (Elements.Any())
			ThrowHelper.ThrowInvalidOperationException($"The builder was still inside of some elements ({string.Join(">", Elements)}).");

		if (_target is not null)
			WriteTo(_target);

		_stringWriter.Dispose();
		_writer.Dispose();
	}
	#endregion
}

public readonly record struct FooterLink(string Text, string Link, string Title, bool IsExternal = false);

public static class HtmlBuilderExtensions
{
	#region Constants
	private const string AboutDescription = "Learn more about the OwlDomain organisation itself.";
	private const string RoadmapDescription = "Learn more about the roadmap that the OwlDomain organisation will be following.";
	private const string PeopleDescription = "Learn more about the people involved in the OwlDomain organisation.";
	private const string ContactDescription = "Learn more about how you can get in touch with the OwlDomain organisation.";
	private const string BlogDescription = "Visit the OwlDomain blog to read more about our thoughts, and to keep updated on OwlDomain events.";
	private const string GitHubDescription = "The OwlDomain organisation GitHub page.";
	#endregion

	extension(HtmlBuilder builder)
	{
		#region Methods
		public bool IsInHeader() => builder.IsInElement("h1", "h2", "h3", "h4", "h5", "h6");
		public bool IsInElement(params ReadOnlySpan<string> elements)
		{
			foreach (string parent in builder.Elements)
			{
				if (elements.Contains(parent))
					return true;
			}

			return false;
		}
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

		public IDisposable Article(string id, string title, int level = 2) => builder.Section(id, title, level, tag: "article");
		public IDisposable Section(string id, string title, int level = 2, string tag = "section")
		{
			IDisposable section = builder.Block(tag, id: id);

			using (builder.Span($"h{level}", endLine: true))
			using (builder.Span("a", href: $"#{id}", title: "A link to this section of the page."))
				builder.Text.Write(title);

			return section;
		}
		public IDisposable Block(
			string tag,
			string? href = null,
			string? id = null,
			string? title = null,
			ReadOnlySpan<string> classes = default)
		{
			Dictionary<string, string?> attributes = [];

			void TryAdd(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
			{
				Guard.IsNotNull(name);

				if (value.IsWhiteSpace())
					return;

				attributes.Add(name, value);
			}

			TryAdd(id);
			TryAdd(href);
			TryAdd(title);

			if (classes.Length > 0)
				TryAdd(string.Join(' ', classes), "class");

			return builder.Block(tag, attributes);
		}
		public IDisposable Block(string tag, Dictionary<string, string?> attributes) => builder.Element(tag, attributes, isBlock: true);
		public IDisposable Span(
			string tag,
			string? id = null,
			ReadOnlySpan<string> classes = default,
			string? title = null,
			string? href = null,
			string? target = null,
			string? datetime = null,
			bool endLine = false)
		{
			Dictionary<string, string?> attributes = [];

			void TryAdd(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
			{
				Guard.IsNotNull(name);

				if (value.IsWhiteSpace())
					return;

				attributes.Add(name, value);
			}

			TryAdd(id);
			if (classes.Length > 0)
				TryAdd(string.Join(' ', classes), "class");

			TryAdd(title);
			TryAdd(href);
			TryAdd(target);
			TryAdd(datetime);

			return builder.Span(tag, attributes, endLine);
		}
		public IDisposable Span(string tag, Dictionary<string, string?> attributes, bool endLine = false) => builder.Element(tag, attributes, isBlock: false, endLine: endLine);
		public IDisposable Element(string tag, Dictionary<string, string?> attributes, bool isBlock, bool endLine = false)
		{
			if (tag is "a" && attributes.TryGetValue("href", out string? href) && href is not null)
			{
				string classesText = attributes.GetValueOrDefault("class", "") ?? "";
				HashSet<string> classes = classesText.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

				if (href.StartsWith("#") && builder.IsInHeader())
				{
					classes.Add("anchor-link");
					classes.Add("internal-link");
				}

				if (Uri.TryCreate(href, UriKind.Absolute, out Uri? uri))
				{
					if (uri.Host is "" or "owldomain.org")
						classes.Add("internal-link");
					else
						classes.Add("external-link");
				}

				if (classes.Any())
					attributes["class"] = string.Join(' ', classes);
				else
					attributes.Remove("class");
			}

			builder.Text.Write($"<{tag}");

			foreach (KeyValuePair<string, string?> pair in attributes)
			{
				if (pair.Value.IsWhiteSpace())
					continue;

				builder.Text.Write($" {pair.Key}=\"{pair.Value.AttributeEncoded}\"");
			}

			if (isBlock)
				builder.Text.WriteLine(">");
			else
				builder.Text.Write(">");

			builder.Elements.Enqueue(tag);

			return builder.Text.Indented(writer =>
			{
				builder.Elements.Dequeue();
				if (isBlock)
					writer.WriteLine($"</{tag}>");
				else
					writer.Write($"</{tag}>");

				if (endLine)
					writer.WriteLine();
			});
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
		public HtmlBuilder Rule()
		{
			builder.Text.WriteLine("<hr/>");
			return builder;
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
		public HtmlBuilder Styles(params ReadOnlySpan<string> stylesheets)
		{
			builder.Text.WriteLine();
			builder
				.Comment("Stylesheets")
				.Meta(name: "color-scheme", content: "dark")
				.HeadLink(href: "/styles/core.css", rel: "stylesheet")
			;

			foreach (string link in stylesheets)
				builder.HeadLink(href: link, rel: "stylesheet");

			return builder;
		}
		public IDisposable DefaultPreamble(string title, string description, ReadOnlySpan<string> stylesheets = default)
		{
			IDisposable preamble = builder.Preamble();
			using (builder.Head())
			{
				builder
					.AntiFlashBang()
					.Title(title)
					.Description(description)
					.Icon()
					.Styles(stylesheets);
			}

			IDisposable body = builder.Body();

			using (builder.Span("a", href: "#content", id: "skip-link", endLine: true))
				builder.Text.Write("Skip to main content.");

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
		public IDisposable Header() => builder.Block("header");
		public HtmlBuilder DefaultHeader()
		{
			void NavLink(string link, string title, string text)
			{
				using (builder.Span("li", endLine: true))
				using (builder.Span("a", href: link, title: title))
					builder.Text.Write(text);
			}

			IDisposable NavBlock(string link, string title, string text)
			{
				IDisposable item = builder.Block("li");

				using (builder.Span("a", href: link, title: title, endLine: true))
					builder.Text.Write(text);

				IDisposable list = builder.Block("ul");

				return builder.Text.Defer(_ =>
				{
					list.Dispose();
					item.Dispose();
				});
			}

			void MainNavLinks()
			{
				using (NavBlock("/about", AboutDescription, "about"))
				{
					NavLink("/about/people", PeopleDescription, "people");
				}
				NavLink("/roadmap", RoadmapDescription, "roadmap");
				NavLink("/contact", ContactDescription, "contact");
				NavLink("/blog", BlogDescription, "blog");
			}

			using (builder.Header())
			{
				using (builder.Block("section"))
				{
					using (builder.Span("a", href: "/", title: "Go back to the OwlDomain homepage.", endLine: true))
						builder.Text.Write("<img alt=\"The OwlDomain logo image.\" src=\"/assets/logo.svg\"/>");

					using (builder.Block("nav"))
					{
						using (builder.Span("li", endLine: true))
						using (builder.Span("a", href: "/", title: "Go back to the OwlDomain homepage."))
							builder.Text.Write("<h1>OwlDomain</h1>");

						MainNavLinks();
					}
				}
				builder.Rule();
			}

			return builder;
		}
		public IDisposable Footer()
		{
			builder.Text.WriteLine();
			return builder.Block("footer");
		}
		public HtmlBuilder DefaultFooter()
		{
			using IDisposable _ = builder.Footer();

			builder.Rule();
			using (builder.Block("section", id: "footer-links"))
			{
				ReadOnlySpan<FooterLink> links =
				[
					new("about", "/about", AboutDescription),
					new("roadmap", "/roadmap", RoadmapDescription),
					new("people", "/about/people", PeopleDescription),
					new("contact", "/contact", ContactDescription),
					new("blog", "/blog", BlogDescription),
					new("github", "https://github.com/owl-domain", $"{GitHubDescription} (External Link)", IsExternal: true)
				];

				foreach (FooterLink link in links)
				{
					string? target = link.IsExternal ? "_blank" : null;

					using (builder.Span("a", href: link.Link, title: link.Title, target: target, endLine: true))
						builder.Text.Write(link.Text);
				}
			}

			using (builder.Span("p", id: "copyright", endLine: true))
			{
				int year = DateTime.UtcNow.Year;

				if (year is 2026)
					builder.Text.Write("© OwlDomain 2026");
				else
					builder.Text.Write($"© OwlDomain 2026 - {year}");
			}

			return builder;
		}
#pragma warning disable CS0028
		public IDisposable Main()
		{
			builder.Text.WriteLine();
			return builder.Block("main", id: "content");
		}
#pragma warning restore CS0028
		#endregion
	}
}
