using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;
using UnityEngine.Rendering;

namespace AHD2TimeOfDay
{
    [InitializeOnLoad]
    static class TimeOfDayDataCreator
    {
        const string PackagePath = "Packages/com.ahd2.tod-system";

        static TimeOfDayDataCreator()
        {
            TimeOfDayData.LoadDefault = GetDefaultTimeOfDayData;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1812")]
        class CreateTimeOfDayDataAsset : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                var instance = CreateInstance<TimeOfDayData>();
                AssetDatabase.CreateAsset(instance, pathName);
                ResourceReloader.ReloadAllNullIn(instance, PackagePath);
                Selection.activeObject = instance;
            }
        }

        [MenuItem("Assets/Create/AHD2TODSystem/TimeOfDay Data", priority = CoreUtils.Sections.section5 + CoreUtils.Priorities.assetsCreateRenderingMenuPriority)]
        static void CreatePostProcessData()
        {
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(0, ScriptableObject.CreateInstance<CreateTimeOfDayDataAsset>(), "TimeOfDayData.asset", null, null);
        }

        static TimeOfDayData GetDefaultTimeOfDayData()
        {
            var path = System.IO.Path.Combine(PackagePath, "Runtime/Data/TimeOfDayData.asset");
            return AssetDatabase.LoadAssetAtPath<TimeOfDayData>(path);
        }
    }
}
