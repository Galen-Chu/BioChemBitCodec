// UnityEditor is not available as a package, so this declares the part of it that Editor/ uses.
// Add a member here, with Unity's signature, when Editor/ starts using one.
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class MenuItem : Attribute
    {
        public int priority;
        public MenuItem(string itemName) { }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CustomEditor : Attribute
    {
        public CustomEditor(Type inspectedType) { }
    }

    public class Editor : ScriptableObject
    {
        public Object target { get; set; }
        public virtual void OnInspectorGUI() { }
        public bool DrawDefaultInspector() => false;
    }

    public static class EditorUtility
    {
        public static bool DisplayDialog(string title, string message, string ok) => false;
        public static string OpenFilePanel(string title, string directory, string extension) => "";
        public static string SaveFilePanel(string title, string directory, string defaultName, string extension) => "";
        public static void SetDirty(Object target) { }
    }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string assetPath) where T : Object => null;
        public static void CreateAsset(Object asset, string path) { }
        public static string CreateFolder(string parentFolder, string newFolderName) => "";
        public static string GenerateUniqueAssetPath(string path) => path;
        public static bool IsValidFolder(string path) => false;
        public static void SaveAssets() { }
        public static void Refresh() { }
    }

    public static class Selection
    {
        public static GameObject activeGameObject { get; set; }
        public static Object activeObject { get; set; }
    }

    public static class EditorGUIUtility
    {
        public static void PingObject(Object obj) { }
    }

    public static class EditorStyles
    {
        public static GUIStyle boldLabel => null;
    }

    public static class EditorGUILayout
    {
        public static void Space(float width) { }
        public static void LabelField(string label, GUIStyle style, params GUILayoutOption[] options) { }

        public class HorizontalScope : IDisposable
        {
            public HorizontalScope(params GUILayoutOption[] options) { }
            public void Dispose() { }
        }
    }

    public class SerializedObject
    {
        public SerializedObject(Object obj) { }
        public SerializedProperty FindProperty(string propertyPath) => null;
        public bool ApplyModifiedProperties() => false;
    }

    public class SerializedProperty
    {
        public int arraySize { get; set; }
        public Object objectReferenceValue { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int index) => null;
    }
}
