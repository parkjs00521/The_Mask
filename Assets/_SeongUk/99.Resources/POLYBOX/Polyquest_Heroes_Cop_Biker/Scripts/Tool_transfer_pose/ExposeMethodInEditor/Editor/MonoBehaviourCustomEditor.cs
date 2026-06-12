using UnityEngine;
using UnityEditor;
using System.Reflection;


[CanEditMultipleObjects] 
[CustomEditor(typeof(MonoBehaviour), true)] 
public class MonoBehaviourCustomEditor : UnityEditor.Editor
{

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector(); 

        var type = target.GetType();

        var methods = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);

        for (int i = 0; i < methods.Length; i++)
        {
            if (i % 2 == 0)
            {
                EditorGUILayout.BeginHorizontal();
            }
            var attribute = methods[i].GetCustomAttribute<ExposeMethodInEditorAttribute>(true);
            if (attribute != null)
            {
                if (GUILayout.Button(attribute.ButtonText))
                {
                    methods[i].Invoke(target, null);
                }
            }

            if (i % 2 == 1)
            {
                EditorGUILayout.EndHorizontal();
            }
        }

        if (methods.Length % 2 == 1)
        {
            EditorGUILayout.EndHorizontal();
        }
    }
}
