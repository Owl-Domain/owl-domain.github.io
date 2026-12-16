using OwlDomain.Website.Builder.Blog;

namespace OwlDomain.Website.Builder;

class Program
{
	#region Functions
	public static void Main(string[] args)
	{
		string root = GetRootDirectory();
		string input = GetInputDirectory(root);
		string output = GetOutputDirectory(root);

		Console.WriteLine($"Root: {root}");
		Console.WriteLine($"Input: {input}");
		Console.WriteLine($"Output: {output}");
		Console.WriteLine();

		if (Directory.Exists(input) is false)
		{
			Console.Error.WriteLine("The input directory does not exist.");
			ThrowHelper.ThrowInvalidOperationException($"The input directory ({input}) does not exist.");
		}

		if (Directory.Exists(output))
			Directory.Delete(output, true);

		Directory.CreateDirectory(output);

		SetupFileTranslations(input);
		CopyGeneralAssets(input, output);

		BuildHomepage(input, output);
		BuildAbout(input, output);
		BuildPeople(input, output);
		BuildRoadmap(input, output);
		BuildContact(input, output);
		BuildBlog(input, output);
	}
	private static void SetupFileTranslations(string input)
	{
		Dictionary<string, string> relative = new()
		{
			{ "about/about.md", "/about" },
			{ "about/people/people.md", "/about/people" },
			{ "contact/contact.md", "/contact" },
			{ "roadmap/roadmap.md", "/roadmap" },
		};

		foreach (KeyValuePair<string, string> pair in relative)
		{
			string full = Path.Combine(input, pair.Key);
			HtmlBuilder.AddTranslation(full, pair.Value);
		}
	}
	private static void CopyGeneralAssets(string input, string output)
	{
		void Copy(string relativeInput, string? relativeOutput = null)
		{
			relativeOutput ??= relativeInput;

			string fullInput = Path.Combine(input, relativeInput);
			string fullOutput = Path.Combine(output, relativeOutput);

			string? directory = Path.GetDirectoryName(fullOutput);
			if (directory is not null)
				Directory.CreateDirectory(directory);

			if (Directory.Exists(fullInput))
			{
				foreach (string asset in GetAllowedAssets(fullInput))
				{
					string relative = Path.GetRelativePath(fullInput, asset);
					string output = Path.Combine(fullOutput, relative);

					string? outputDirectory = Path.GetDirectoryName(output);
					if (outputDirectory is not null)
						Directory.CreateDirectory(outputDirectory);

					File.Copy(asset, output);
				}
			}
			else
				File.Copy(fullInput, fullOutput, overwrite: true);
		}

		Copy("assets/icon.png");
		Copy("assets/logo.svg");
		Copy("assets/ss_soapy_hands.css");
		Copy("assets/ss_soapy_hands");
		Copy("assets/external_link.svg");

		Copy("styles/core.css");
		Copy("index.css");
		Copy("blog/blog.css");
	}
	private static IEnumerable<string> GetAllowedAssets(string directory)
	{
		foreach (string asset in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
		{
			string ext = Path.GetExtension(asset);

			if (ext is ".css" or ".svg" or ".woff" or ".woff2")
				yield return asset;
		}
	}
	#endregion

	#region Page functions
	private static void BuildHomepage(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain",
			description: "An organisation dedicated to improving the world, and our quality of life.",
			stylesheets: ["/index.css"]))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				using (builder.Span("p", endLine: true))
					builder.Text.Write("more to come.");
			}
			builder.DefaultFooter();
		}
	}
	private static void BuildAbout(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "about/index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain - About",
			description: "Learn more about the OwlDomain organisation."))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				builder.FromMarkdownFile(input, "about/about.md");
			}
			builder.DefaultFooter();
		}
	}
	private static void BuildPeople(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "about/people/index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain - People",
			description: "Learn more about the people involved in the OwlDomain organisation."))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				builder.FromMarkdownFile(input, "about/people/people.md");
			}
			builder.DefaultFooter();
		}
	}
	private static void BuildRoadmap(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "roadmap/index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain - Roadmap",
			description: "Learn more about the roadmap that the OwlDomain organisation will be following."))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				builder.FromMarkdownFile(input, "roadmap/roadmap.md");
			}
			builder.DefaultFooter();
		}
	}
	private static void BuildContact(string input, string output)
	{
		using (HtmlBuilder builder = new(output, "contact/index.html"))
		using (builder.DefaultPreamble(
			title: "OwlDomain - Contact",
			description: "Learn more about how you can get in touch with the OwlDomain organisation."))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				builder.FromMarkdownFile(input, "contact/contact.md");
			}
			builder.DefaultFooter();
		}
	}
	#endregion

	#region Blog functions
	private static void BuildBlog(string input, string output)
	{
		string blogInput = Path.Combine(input, "blog", "entries");
		string blogOutput = Path.Combine(output, "blog");

		IReadOnlyCollection<IBlogPost> posts = BlogPost.Discover(blogInput);

		BuildBlogIndex(posts, blogOutput);
		BuildBlogYearIndex(posts, blogOutput);

		foreach (IBlogPost post in posts)
			BuildBlog(post, blogOutput);

		BlogAtom.BuildFeeds(posts, blogOutput);
	}
	private static void BuildBlogIndex(IReadOnlyCollection<IBlogPost> posts, string output)
	{
		using (HtmlBuilder builder = new(output, "index.html"))
		using (builder.DefaultPreamble(
			title: $"OwlDomain blog",
			description: "Visit the OwlDomain blog to read more about our thoughts, and to keep updated on OwlDomain events.",
			stylesheets: ["/blog/blog.css"]))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				BuildBlogBreadcrumbs(builder);

				using (builder.Block("p"))
					builder.Text.WriteLine("Welcome to the OwlDomain blog, here we will be writing down our thoughts about various things, along with posting about major updates that happen to the OwlDomain organisation, or to our products.");

				using (builder.Block("p"))
				{
					builder.Text.Write("We also have an ");
					using (builder.Span("a", href: "/blog/atom.xml", title: "A link to the atom feed for the blog."))
						builder.Text.Write("atom feed");

					builder.Text.Write(" and an ");
					using (builder.Span("a", href: "/blog/rss.xml", title: "A link to the rss feed for the blog."))
						builder.Text.Write("rss feed");

					builder.Text.WriteLine(" available, if you'd like to use those. The atom one is preferable as it's capable of being more optimised.");
				}

				using (builder.Section("recent-posts", "Recent posts"))
				{
					IBlogPost[] recent = posts.OrderByDescending(p => p.Date).Take(3).ToArray();

					foreach (IBlogPost post in recent)
						BuildBlogPostSummary(builder, post);
				}

				builder.Rule();

				using (builder.Section("posts-directory", "Posts directory"))
				{
					using (builder.Block("ol"))
					{
						foreach (IGrouping<int, IBlogPost> byYear in posts.GroupBy(p => p.Date.Year).OrderByDescending(g => g.Key))
						{
							using (builder.Block("li"))
							{
								using (builder.Span("h3", endLine: true))
								using (builder.Span("a", href: $"/blog/{byYear.Key}", title: $"Link to the posts made in {byYear.Key}."))
								using (builder.Span("time", datetime: $"{byYear.Key}"))
									builder.Text.Write($"In {byYear.Key}");

								using (builder.Block("ol"))
								{
									IReadOnlyList<string> months = DateTime.Months;
									for (int i = 0; i < months.Count; i++)
									{
										bool hasMonth = byYear.Any(p => p.Date.Month == i + 1);

										using (builder.Span("li", endLine: true, title: hasMonth ? null : "No posts made in this month."))
										{
											string datetime = $"{byYear.Key}-{(i + 1).ToString().PadLeft(2, '0')}";
											if (hasMonth)
											{
												using (builder.Span("a", href: $"/blog/{byYear.Key}/{i + 1}", title: $"Link to the posts made in {months[i]} of {byYear.Key}."))
												using (builder.Span("time", datetime: datetime))
													builder.Text.Write(months[i]);
											}
											else
											{
												using (builder.Span("time", datetime: datetime))
													builder.Text.Write(months[i]);
											}
										}
									}
								}
							}
						}
					}
				}
			}
			builder.DefaultFooter();
		}
	}
	private static void BuildBlogYearIndex(IReadOnlyCollection<IBlogPost> posts, string output)
	{
		foreach (IGrouping<int, IBlogPost> byYear in posts.GroupBy(p => p.Date.Year))
		{
			int year = byYear.Key;
			BuildBlogMonthIndex(byYear, Path.Combine(output, $"{year}"));

			using (HtmlBuilder builder = new(output, $"{year}/index.html"))
			using (builder.DefaultPreamble(
				title: $"OwlDomain blog - {year}",
				description: $"A full lists of the OwlDomain blog posts made in {year}.",
				stylesheets: ["/blog/blog.css"]))
			{
				builder.DefaultHeader();

				using (builder.Main())
				{
					BuildBlogBreadcrumbs(builder, year);

					using (builder.Article("start", $"Posts in {year}"))
					{
						using (builder.Block("ol", id: "month-list"))
						{
							foreach (IGrouping<int, IBlogPost> byMonth in byYear.GroupBy(p => p.Date.Month).OrderByDescending(g => g.Key))
							{
								int month = byMonth.Key;
								string monthName = DateTime.Months[month - 1];

								using (builder.Block("li"))
								{
									using (builder.Span("h3", endLine: true))
									using (builder.Span("a", href: $"/blog/{year}/{month}", title: $"A link to the blog posts made in {monthName} {year}."))
										builder.Text.Write($"In {monthName}");

									using (builder.Block("ol", classes: ["month"]))
									{
										foreach (IBlogPost post in byMonth.OrderByDescending(g => g.Date))
										{
											using (builder.Block("li"))
												BuildBlogPostSummary(builder, post);
										}
									}
								}
							}
						}
					}
				}

				builder.DefaultFooter();
			}
		}
	}
	private static void BuildBlogBreadcrumbs(HtmlBuilder builder, int? year = null, int? month = null, int? day = null)
	{
		using (builder.Block("span", id: "breadcrumbs"))
		{
			builder.Text.Write("/");
			using (builder.Span("a", href: "/blog", title: "A link to the main blog overview."))
				builder.Text.Write("blog");

			if (year is not null)
			{
				builder.Text.Write("/");
				using (builder.Span("a", href: $"/blog/{year}", title: $"A link to the blog posts made in {year}."))
					builder.Text.Write($"{year}");
			}

			if (month is not null)
			{
				string monthName = DateTime.Months[month.Value - 1];

				builder.Text.Write("/");
				using (builder.Span("a", href: $"/blog/{year}/{month}", title: $"A link to the blog posts made in {monthName} {year}."))
					builder.Text.Write(month);
			}

			if (day is not null)
			{
				Debug.Assert(year is not null);
				Debug.Assert(month is not null);

				DateTime date = new(year.Value, month.Value, day.Value);
				string monthName = DateTime.Months[month.Value - 1];

				builder.Text.Write("/");
				using (builder.Span("a", href: $"/blog/{year}/{month}/{day}", title: $"A link to the blog posts made on {date.ToPrettyDate()}."))
					builder.Text.Write(day);
			}
		}
	}
	private static void BuildBlogMonthIndex(IGrouping<int, IBlogPost> byYear, string output)
	{
		foreach (IGrouping<int, IBlogPost> byMonth in byYear.GroupBy(p => p.Date.Month))
		{
			int year = byYear.Key;
			int month = byMonth.Key;
			string monthName = DateTime.Months[month - 1];

			BuildBlogDayIndex(year, byMonth, Path.Combine(output, $"{month}"));

			using (HtmlBuilder builder = new(output, $"{month}/index.html"))
			using (builder.DefaultPreamble(
				title: $"OwlDomain blog - {monthName} {year}",
				description: $"A full lists of the OwlDomain blog posts made in {monthName} {year}.",
				stylesheets: ["/blog/blog.css"]))
			{
				builder.DefaultHeader();

				using (builder.Main())
				{
					BuildBlogBreadcrumbs(builder, year, month);

					using (builder.Article("start", $"Posts in {monthName} {year}"))
					{
						foreach (IBlogPost post in byMonth.OrderByDescending(p => p.Date))
							BuildBlogPostSummary(builder, post);
					}
				}

				builder.DefaultFooter();
			}
		}
	}
	private static void BuildBlogDayIndex(int year, IGrouping<int, IBlogPost> byMonth, string output)
	{
		foreach (IGrouping<int, IBlogPost> byDay in byMonth.GroupBy(p => p.Date.Day))
		{
			int month = byMonth.Key;
			string monthName = DateTime.Months[month - 1];
			int day = byDay.Key;

			DateTime date = new(year, month, day);

			using (HtmlBuilder builder = new(output, $"{day}/index.html"))
			using (builder.DefaultPreamble(
				title: $"OwlDomain blog - {date.ToPrettyDate()}",
				description: $"A full lists of the OwlDomain blog posts made on {date.ToPrettyDate()}.",
				stylesheets: ["/blog/blog.css"]))
			{
				builder.DefaultHeader();

				using (builder.Main())
				{
					BuildBlogBreadcrumbs(builder, year, month, day);

					using (builder.Article("start", $"Posts on {date.ToPrettyDate()}"))
					{
						foreach (IBlogPost post in byMonth.OrderByDescending(p => p.Date))
							BuildBlogPostSummary(builder, post);
					}
				}

				builder.DefaultFooter();
			}
		}
	}
	static void BuildBlogPostSummary(HtmlBuilder builder, IBlogPost post)
	{
		using (builder.Block("article", classes: ["blog-summary"]))
		{
			using (builder.Span("h3", endLine: true))
			using (builder.Span("a", href: post.Link))
				builder.Text.Write(post.Title);

			using (builder.Span("time", datetime: $"{post.Date:u}", endLine: true))
				builder.Text.Write($"{post.Date.ToPrettyDate()}");

			builder.Rule();

			using (builder.Span("p", endLine: true))
				builder.Text.Write(post.Summary);
		}
	}
	private static void BuildBlog(IBlogPost post, string output)
	{
		string dateDirectory = Path.Combine(output, $"{post.Date.Year}", $"{post.Date.Month}", $"{post.Date.Day}");
		string postDirectory = Path.Combine(dateDirectory, $"{post.PostOfTheDay}");

		using (HtmlBuilder builder = new(postDirectory, "index.html"))
		using (builder.DefaultPreamble(
			title: $"OwlDomain blog - {post.Title}",
			description: post.PlainSummary))
		{
			builder.DefaultHeader();
			using (builder.Main())
			{
				BuildBlogBreadcrumbs(builder, post.Date.Year, post.Date.Month, post.Date.Day);

				builder.FromBlogMarkdownFile(post.MarkdownPath);
			}
			builder.DefaultFooter();
		}
	}
	#endregion

	#region Helpers
	static bool IsRootDirectory(string directory) => Directory.EnumerateFiles(directory, "*.slnx").Any();
	private static string GetRootDirectory()
	{
		string? directory = Environment.CurrentDirectory;
		while (directory is not null)
		{
			if (IsRootDirectory(directory))
				return directory;

			directory = Path.GetDirectoryName(directory);
		}

		return ThrowHelper.ThrowInvalidOperationException<string>($"Somehow the .slnx file could not be found.");
	}
	private static string GetInputDirectory(string root) => Path.GetFullPath(Path.Combine(root, "../site"));
	private static string GetOutputDirectory(string root) => Path.GetFullPath(Path.Combine(root, "../output"));
	#endregion
}
