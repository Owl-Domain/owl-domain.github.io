using System.CodeDom.Compiler;

namespace OwlDomain.Website.Builder;

internal sealed class WriterScope(IndentedTextWriter writer, Action<IndentedTextWriter> callback) : IDisposable
{
	#region Methods
	public void Dispose() => callback.Invoke(writer);
	#endregion
}

public static class IndentedTextWriterExtensions
{
	extension(IndentedTextWriter writer)
	{
		#region Methods
		public IDisposable Indented(Action<IndentedTextWriter>? callback = null)
		{
			writer.Indent++;

			return Defer(writer, writer =>
			{
				writer.Indent--;
				callback?.Invoke(writer);
			});
		}
		public IDisposable Defer(Action<IndentedTextWriter> callback) => new WriterScope(writer, callback);
		#endregion
	}
}
