namespace OwlDomain.Website.Builder;

public static class DateExtensions
{
	#region Fields
	private static readonly IReadOnlyList<string> Months =
	[
		"January", "February", "March",
		"April", "May", "June",
		"July", "August", "September",
		"October", "November", "December"
	];
	#endregion

	extension(DateOnly date)
	{
		#region Methods
		public string DaySuffix()
		{
			return date.Day switch
			{
				1 or 21 or 31 => "st",
				2 or 22 => "nd",
				3 or 23 => "rd",

				_ => "th",
			};
		}
		public string ToPrettyDate() => $"{date.DayOfWeek}, {date.Day}{date.DaySuffix()} of {date:MMMM}, {date.Year}";
		#endregion
	}

	extension(DateTime date)
	{
		#region Properties
		public DateOnly DateOnly => new(date.Year, date.Month, date.Day);
		#endregion

		#region Methods
		public string DaySuffix() => date.DateOnly.DaySuffix();
		public string ToPrettyDate() => date.DateOnly.ToPrettyDate();
		#endregion
	}

	extension(DateTime)
	{
		#region Properties
		public static IReadOnlyList<string> Months => Months;
		#endregion
	}
}
