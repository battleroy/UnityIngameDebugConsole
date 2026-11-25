using System;
using System.Collections.Generic;

namespace IngameDebugConsole
{
	// Suggests values for a command parameter in the command input field
	// - ConsoleSuggestions( "MemberName" ): a parameterless method or a property of the command's declaring type (instance or static)
	//   returning an IEnumerable. Its elements can be IConsoleSuggestion (text + the value the command receives), strings or any
	//   other object (shown with ToString()). It's called each time the suggestions are refreshed
	// - ConsoleSuggestions( new string[] { "A", "B" } ): hard-coded values
	// Enum and bool parameters get their values without this attribute
	[AttributeUsage( AttributeTargets.Parameter, Inherited = false, AllowMultiple = false )]
	public class ConsoleSuggestionsAttribute : Attribute
	{
		public readonly string memberName;
		private readonly string[] m_values;

		public IReadOnlyList<string> Values { get { return m_values; } }

		public ConsoleSuggestionsAttribute( string memberName )
		{
			this.memberName = memberName;
			m_values = Array.Empty<string>();
		}

		public ConsoleSuggestionsAttribute( string[] values )
		{
			m_values = values ?? Array.Empty<string>();
		}
	}
}
