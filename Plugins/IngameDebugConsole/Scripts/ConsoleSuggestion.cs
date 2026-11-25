using System.Collections.Generic;

namespace IngameDebugConsole
{
	// A suggested argument value: the text shown and inserted in the command input field, and the value
	// the command receives when that text is typed as the argument
	public interface IConsoleSuggestion
	{
		string GetText();
		object GetValue();
	}

	public readonly struct ConsoleSuggestion<T> : IConsoleSuggestion
	{
		public readonly string text;
		public readonly T value;

		public ConsoleSuggestion( string text, T value )
		{
			this.text = text;
			this.value = value;
		}

		public string GetText() { return text; }
		public object GetValue() { return value; }
	}

	public class ConsoleSuggestionList<T> : List<ConsoleSuggestion<T>>
	{
		public void Add( string text, T value ) { Add( new ConsoleSuggestion<T>( text, value ) ); }
		public void Add( T value ) { Add( new ConsoleSuggestion<T>( value != null ? value.ToString() : "null", value ) ); }
	}
}
