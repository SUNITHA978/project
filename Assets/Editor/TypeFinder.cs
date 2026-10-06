using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;
using System.Linq;

public class TypeFinder
{
    [InitializeOnLoadMethod]
    static void FindType()
    {
        try
        {
            // Search in all loaded assemblies
            var userBuildSettingsType = System.AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.FullName == "UnityEditor.Android.UserBuildSettings");

            if (userBuildSettingsType == null)
            {
                return;
            }

            var debugSymbolsProp = userBuildSettingsType.GetProperty("DebugSymbols", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (debugSymbolsProp == null)
            {
                 return;
            }

            // Since it's static usually:
            var debugSymbolsObj = debugSymbolsProp.GetValue(null);
        }
        catch (Exception)
        {
            // Suppress error if it's just reflection noise
        }
    }
}
