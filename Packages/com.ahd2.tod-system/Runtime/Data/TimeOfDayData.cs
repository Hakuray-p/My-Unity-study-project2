using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AHD2TimeOfDay
{
    [Serializable]
    public class TimeOfDayData : ScriptableObject
    {
#if UNITY_EDITOR
        // Editor 程序集在加载时注册。运行时 asmdef 不能引用 UnityEditor。
        internal static Func<TimeOfDayData> LoadDefault;

        internal static TimeOfDayData GetDefaultTimeOfDayData()
        {
            return LoadDefault != null ? LoadDefault() : null;
        }
#endif

        [Serializable, ReloadGroup]
        public sealed class ShaderResources
        {
            //反射探针
            [Reload("Shaders/ReflectionProbe/SphericalHarmonicsComputeShader.compute")]
            public ComputeShader sphericalHarmonicsCS;
            
            [Reload("Shaders/ReflectionProbe/Relight.compute")]
            public ComputeShader relightCS;
            
            [Reload("Shaders/ReflectionProbe/Mirror.shader")]
            public Shader mirrorPS;
        }

        [Serializable, ReloadGroup]
        public sealed class TextureResources
        {
            
        }
        
        [Serializable, ReloadGroup]
        public sealed class MeshResources
        {
            [Reload("Meshes/ReflectionProbe/skybox.fbx")]
            public Mesh skyboxmesh;
        }

        public ShaderResources shaders;

        public TextureResources textures;

        public MeshResources meshes;
    }
}
