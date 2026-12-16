#!/usr/bin/env -S dotnet --
#:package CommunityToolkit.Diagnostics@8.4.2

using System.CodeDom.Compiler;
using CommunityToolkit.Diagnostics;

DateTime date = DateTime.UtcNow;

string directory = GetNewBlogDirectory(date);

Console.WriteLine($"New blog directory post at: {directory}");
CreateNewBlogPostFile(directory, date);


#region Helpers
static void CreateNewBlogPostFile(string directory, DateTime date)
{
   Directory.CreateDirectory(directory);
   string path = Path.Combine(directory, "post.md");

   using StreamWriter writer = new(path);
   using IndentedTextWriter text = new(writer, "\t");

   text.WriteLine("---");
   text.WriteLine($"id: {Guid.NewGuid():N}");
   text.WriteLine($"author: nightowl");
   text.WriteLine($"date: {date:yyyy-MM-ddTHH:mm:ssZ}");
   text.WriteLine($"modified: {date:yyyy-MM-ddTHH:mm:ssZ}");
   text.WriteLine("---");
   text.WriteLine();
   text.WriteLine("# Post title");
}
static string GetNewBlogDirectory(DateTime date)
{
   static int? Filter(string directory)
   {
      string name = Path.GetFileName(directory);
      if (int.TryParse(name, out int num) is false)
         return null;

      bool hasPost = Directory.EnumerateFiles(directory, "*.md").Any();

      return hasPost ? num : null;
   }

   string group = GetBlogDirectory2(date);

   if (Directory.Exists(group) is false)
      return Path.Combine(group, "0");

   int highest = Directory
      .GetDirectories(group)
      .Select(Filter)
      .Where(v => v is not null)
      .Max()!
      ?? -1;

   return Path.Combine(group, $"{highest + 1}");
}
static string GetBlogDirectory2(DateTime date)
{
   string blog = GetBlogDirectory();
   string year = $"{date.Year}";
   string month = $"{date.Month}";
   string day = $"{date.Day}";

   return Path.Combine(blog, year, month, day);
}
static string GetBlogDirectory()
{
   string root = GetRootDirectory();
   string input = GetInputDirectory(root);
   return Path.Combine(input, "blog", "entries");
}
static bool IsRootDirectory(string directory) => Directory.EnumerateDirectories(directory, "*.git").Any();
static string GetRootDirectory()
{
   string? directory = Environment.CurrentDirectory;
   while (directory is not null)
   {
      if (IsRootDirectory(directory))
         return directory;

      directory = Path.GetDirectoryName(directory);
   }

   return ThrowHelper.ThrowInvalidOperationException<string>($"Somehow the .git directory could not be found.");
}
static string GetInputDirectory(string root) => Path.GetFullPath(Path.Combine(root, "src/site"));
#endregion
