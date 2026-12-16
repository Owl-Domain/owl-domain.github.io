using System.ServiceModel.Syndication;
using System.Xml;
using Markdig;

namespace OwlDomain.Website.Builder.Blog;

public static class BlogAtom
{
	#region Constructors
	internal const string BlogId = "546dfc140b884c4f96ca6bad374c798a";
	internal const string BlogLink = "https://owldomain.org/blog";
	internal const string AtomLink = "https://owldomain.org/blog/atom.xml";
	internal const string RssLink = "https://owldomain.org/blog/rss.xml";
	#endregion

	#region Functions
	private static SyndicationFeed GetFeed(IReadOnlyCollection<IBlogPost> posts)
	{
		SyndicationFeed feed = new()
		{
			Id = BlogId,
			Title = new("OwlDomain blog"),
			Description = new("A blog for the OwlDomain organisation."),
			LastUpdatedTime = posts.Any() ? new(posts.Max(p => p.ModifiedOn)) : default
		};

		return feed;
	}
	public static void BuildFeeds(IReadOnlyCollection<IBlogPost> posts, string output)
	{
		BuildAtom(posts, output);
		BuildRss(posts, output);
	}
	public static void BuildAtom(IReadOnlyCollection<IBlogPost> posts, string output)
	{
		SyndicationFeed feed = GetFeed(posts);
		feed.PopulateFeed(posts, output, isAtom: true);

		feed.SaveAtom(output);
	}
	public static void BuildRss(IReadOnlyCollection<IBlogPost> posts, string output)
	{
		SyndicationFeed feed = GetFeed(posts);
		feed.PopulateFeed(posts, output, isAtom: false);

		feed.SaveRss(output);
	}
	#endregion
}

public static class AtomMarkdownExtensions
{
	extension(HtmlBuilder builder)
	{
		#region Methods
		public HtmlBuilder FromAtomMarkdownFile(string root, string relativePath)
		{
			string path = Path.Combine(root, relativePath);
			return builder.FromAtomMarkdownFile(path);
		}
		public HtmlBuilder FromAtomMarkdownFile(string path)
		{
			string markdown = File.ReadAllText(path);
			return builder.FromAtomMarkdown(markdown, path);
		}
		public HtmlBuilder FromAtomMarkdown(string markdown, string? file = null)
		{
			MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
				.UseYamlFrontMatter()
				.TryUseFileLinks(file)
				.UseGenericAttributes()
				.UseAtomHeadings()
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

public static class SyndicationFeedExtensions
{
	#region Functions
	private static string SaveFeedContent(IBlogPost post, string output)
	{
		int year = post.Date.Year;
		int month = post.Date.Month;
		int day = post.Date.Day;
		int postOfDay = post.PostOfTheDay;
		string relative = $"feed/{year}/{month}/{day}/{postOfDay}.html";

		using (HtmlBuilder builder = new(output, relative))
		{
			builder.FromAtomMarkdownFile(post.MarkdownPath);

			return "https://owldomain.org/blog/" + relative;
		}
	}
	private static string GetFeedContent(IBlogPost post)
	{
		using (HtmlBuilder builder = new())
		{
			builder.FromAtomMarkdownFile(post.MarkdownPath);
			return builder.ToString();
		}
	}
	private static SyndicationItem GetPost(IBlogPost post, string output, bool isAtom)
	{
		SyndicationItem item = new()
		{
			Id = post.Id,
			Title = new(post.Title),
			Summary = new(post.PlainSummary),
			PublishDate = new(post.Date),
			LastUpdatedTime = new(post.ModifiedOn),
		};

		if (isAtom)
		{
			string contentUri = SaveFeedContent(post, output);
			item.Content = SyndicationContent.CreateUrlContent(new(contentUri), "html");
		}
		else
		{
			string content = GetFeedContent(post);
			item.Content = SyndicationContent.CreateHtmlContent(content);
		}

		item.Links.Add(SyndicationLink.CreateAlternateLink(new("https://owldomain.org" + post.Link), "html"));

		return item;
	}
	#endregion

	extension(SyndicationFeed feed)
	{
		#region Methods
		public SyndicationFeed PopulateFeed(IReadOnlyCollection<IBlogPost> posts, string output, bool isAtom)
		{
			return feed
				.AddCopyright()
				.AddGenerator()
				.AddFeedImage()
				.AddAuthors()
				.AddLanguage()
				.AddBaseUri()
				.AddFeedLinks(isAtom: isAtom)
				.AddPosts(posts, output, isAtom);
			;
		}
		public SyndicationFeed AddPosts(IReadOnlyCollection<IBlogPost> posts, string output, bool isAtom)
		{
			List<SyndicationItem> items = [];
			foreach (IBlogPost post in posts.OrderByDescending(p => p.Date))
			{
				SyndicationItem item = GetPost(post, output, isAtom);
				items.Add(item);
			}

			feed.Items = items;

			return feed;
		}
		public SyndicationFeed AddFeedLinks(bool isAtom)
		{
			feed.Links.Clear();

			feed.Links.Add(SyndicationLink.CreateSelfLink(new(isAtom ? BlogAtom.AtomLink : BlogAtom.RssLink)));
			feed.Links.Add(SyndicationLink.CreateAlternateLink(new(BlogAtom.BlogLink), "html"));

			return feed;
		}
		public SyndicationFeed AddBaseUri()
		{
			feed.BaseUri = new("https://owldomain.org");
			return feed;
		}
		public SyndicationFeed AddLanguage()
		{
			feed.Language = "en";
			return feed;
		}
		public SyndicationFeed AddAuthors()
		{
			feed.Authors.Add(new SyndicationPerson("nightowl286@protonmail.com", "Nightowl", new("https://owldomain.org/about/people#nightowl")));

			return feed;
		}
		public SyndicationFeed AddFeedImage()
		{
			feed.ImageUrl = new("https://owldomain.org/assets/logo.svg");
			return feed;
		}
		public SyndicationFeed AddGenerator()
		{
			feed.Generator = "OwlDomain website builder (https://github.com/Owl-Domain/owl-domain.github.io)";

			return feed;
		}
		public SyndicationFeed AddCopyright()
		{
			int year = DateTime.UtcNow.Year;
			if (year is 2026)
				feed.Copyright = new("© OwlDomain 2026");
			else
				feed.Copyright = new($"© OwlDomain 2026 - {year}");

			return feed;
		}
		public void SaveAtom(string output, string relative = "atom.xml")
		{
			string path = Path.GetFullPath(relative, output);
			string? directory = Path.GetDirectoryName(output);

			if (directory is not null && Directory.Exists(directory) is false)
				Directory.CreateDirectory(directory);

			using (XmlWriter writer = XmlWriter.Create(path))
			{
				Atom10FeedFormatter atom = new(feed);
				atom.WriteTo(writer);
			}
		}
		public void SaveRss(string output, string relative = "rss.xml")
		{
			string path = Path.GetFullPath(relative, output);
			string? directory = Path.GetDirectoryName(output);

			if (directory is not null && Directory.Exists(directory) is false)
				Directory.CreateDirectory(directory);

			using (XmlWriter writer = XmlWriter.Create(path))
			{
				Rss20FeedFormatter rss = new(feed);
				rss.WriteTo(writer);
			}
		}
		#endregion
	}
}
