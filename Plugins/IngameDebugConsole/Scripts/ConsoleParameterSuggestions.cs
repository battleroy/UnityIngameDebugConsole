using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

// Source of the suggested values of a command parameter: a ConsoleSuggestions attribute, an enum or bool
namespace IngameDebugConsole
{
	public class ConsoleParameterSuggestions
	{
		private readonly IConsoleSuggestion[] values;
		private readonly MethodInfo providerMethod;
		private readonly PropertyInfo providerProperty;

		// The values come from a member of the command's type, so the console doesn't need to parse the parameter's type
		public bool HasProvider { get { return providerMethod != null || providerProperty != null; } }

		private ConsoleParameterSuggestions( IConsoleSuggestion[] values, MethodInfo providerMethod, PropertyInfo providerProperty )
		{
			this.values = values;
			this.providerMethod = providerMethod;
			this.providerProperty = providerProperty;
		}

		// Returns null if the parameter has no suggestions
		internal static ConsoleParameterSuggestions Create( ParameterInfo parameter, MethodInfo method )
		{
			ConsoleSuggestionsAttribute attribute = (ConsoleSuggestionsAttribute) Attribute.GetCustomAttribute( parameter, typeof( ConsoleSuggestionsAttribute ) );
			if( attribute != null )
			{
				if( attribute.memberName == null )
				{
					IConsoleSuggestion[] values = new IConsoleSuggestion[attribute.Values.Count];
					for( int i = 0; i < values.Length; i++ )
						values[i] = new ConsoleSuggestion<string>( attribute.Values[i], attribute.Values[i] );

					return new ConsoleParameterSuggestions( values, null, null );
				}

				const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
				Type ownerType = method.DeclaringType;
				MethodInfo providerMethod = ownerType.GetMethod( attribute.memberName, flags, null, Type.EmptyTypes, null );
				PropertyInfo providerProperty = providerMethod == null ? ownerType.GetProperty( attribute.memberName, flags ) : null;
				Type returnType = providerMethod != null ? providerMethod.ReturnType : ( providerProperty != null && providerProperty.CanRead && providerProperty.GetIndexParameters().Length == 0 ) ? providerProperty.PropertyType : null;
				bool isProviderStatic = providerMethod != null ? providerMethod.IsStatic : ( providerProperty != null && providerProperty.GetGetMethod( true ).IsStatic );

				if( returnType == null || !typeof( IEnumerable ).IsAssignableFrom( returnType ) )
				{
					Debug.LogError( string.Concat( "Suggestions of parameter ", parameter.Name, " of ", ownerType, ".", method.Name, ": ", attribute.memberName, " isn't a parameterless method or a property returning IEnumerable in ", ownerType ) );
					return null;
				}

				if( !isProviderStatic && method.IsStatic )
				{
					Debug.LogError( string.Concat( "Suggestions of parameter ", parameter.Name, " of ", ownerType, ".", method.Name, ": ", attribute.memberName, " must be static since the command is static" ) );
					return null;
				}

				return new ConsoleParameterSuggestions( null, providerMethod, providerProperty );
			}

			Type parameterType = parameter.ParameterType;
			if( parameterType.IsEnum )
			{
				string[] names = Enum.GetNames( parameterType );
				IConsoleSuggestion[] values = new IConsoleSuggestion[names.Length];
				for( int i = 0; i < names.Length; i++ )
					values[i] = new ConsoleSuggestion<object>( names[i], Enum.Parse( parameterType, names[i] ) );

				return new ConsoleParameterSuggestions( values, null, null );
			}

			if( parameterType == typeof( bool ) )
				return new ConsoleParameterSuggestions( new IConsoleSuggestion[] { new ConsoleSuggestion<bool>( "true", true ), new ConsoleSuggestion<bool>( "false", false ) }, null, null );

			return null;
		}

		// Appends the values to output. A provider that throws is logged and adds nothing
		public void GetSuggestions( object instance, List<IConsoleSuggestion> output )
		{
			if( values != null )
			{
				output.AddRange( values );
				return;
			}

			int initialCount = output.Count;
			try
			{
				object providerInstance = ( providerMethod != null ? providerMethod.IsStatic : providerProperty.GetGetMethod( true ).IsStatic ) ? null : instance;
				IEnumerable providedValues = (IEnumerable) ( providerMethod != null ? providerMethod.Invoke( providerInstance, null ) : providerProperty.GetValue( providerInstance, null ) );
				if( providedValues == null )
					return;

				foreach( object providedValue in providedValues )
				{
					if( providedValue is IConsoleSuggestion )
						output.Add( (IConsoleSuggestion) providedValue );
					else if( providedValue is string )
						output.Add( new ConsoleSuggestion<string>( (string) providedValue, (string) providedValue ) );
					else if( providedValue != null )
						output.Add( new ConsoleSuggestion<object>( providedValue.ToString(), providedValue ) );
				}
			}
			catch( Exception e )
			{
				output.RemoveRange( initialCount, output.Count - initialCount );
				Debug.LogException( ( e is TargetInvocationException && e.InnerException != null ) ? e.InnerException : e );
			}
		}
	}
}
