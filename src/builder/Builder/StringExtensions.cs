using System.Web;

namespace OwlDomain.Website.Builder;

public static class StringExtensions
{
	extension(string? value)
	{
		#region Properties

		[NotNullIfNotNull(nameof(value))]
		public string? AttributeEncoded
		{
			get
			{
				value = HttpUtility.HtmlAttributeEncode(value);
				value = value?.Replace("&#39;", "'");

				return value;
			}
		}

		[NotNullIfNotNull(nameof(value))]
		public string? HtmlEncoded
		{
			get
			{
				value = HttpUtility.HtmlEncode(value);
				value = value?.Replace("&#39;", "'");

				return value;
			}
		}
		#endregion

		#region Methods
		[return: NotNullIfNotNull(nameof(value))]
		public string? MaxLength(int maxLength)
		{
			Guard.IsGreaterThan(maxLength, 3);

			if (value is null || value.Length <= maxLength)
				return value;

			value = value[..(maxLength - 3)];
			value += "...";

			return value;
		}
		#endregion
	}
}
