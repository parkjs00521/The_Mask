using System;
using System.Runtime.CompilerServices;

[AttributeUsage(AttributeTargets.Method)]
public class ExposeMethodInEditorAttribute : Attribute
{
	public string ButtonText = string.Empty;

	public ExposeMethodInEditorAttribute([CallerMemberName] string buttonText = null)
	{
		ButtonText = buttonText;
	}
}
