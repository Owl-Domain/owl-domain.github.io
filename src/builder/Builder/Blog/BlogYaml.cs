namespace OwlDomain.Website.Builder.Blog;

public sealed class BlogYaml
{
	#region Properties
	public required string Id { get; set; }
	public required string Author { get; set; }
	public required DateTime Date { get; set; }
	public required DateTime Modified { get; set; }
	#endregion
}
