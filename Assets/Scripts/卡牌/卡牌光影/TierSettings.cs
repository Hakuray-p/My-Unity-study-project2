using System;
using UnityEngine;

// 单档的光影参数
[Serializable]
public struct TierSettings
{
    [Range(0f, 1.5f)] public float frameIntensity; // 卡框反光强度
    [Range(0f, 1.5f)] public float surfaceIntensity; // 卡面纹理强度
    [Range(0f, 0.75f)] public float artIntensity; // 卡图反光强度
    [Range(0f, 1f)] public float textureStrength; // 纹理强度
    [Range(4f, 80f)] public float textureScale; // 纹理密度
    [Range(0.05f, 0.65f)] public float bandWidth; // 光带宽度
    [Range(0.25f, 3f)] public float spectrumFrequency; // 彩谱频率
    [Range(0.5f, 6f)] public float reflectionSharpness; // 反光锐度
    [Range(0f, 0.75f)] public float idleStrength; // 静止时的光影强度
    public Color pearlTint; // 珍珠色
    public Color rainbowTint; // 虹彩色
    [Range(0f, 1f)] public float textIntensity; // 名称与效果文字变色强度
    public Color textTint; // 名称与效果文字颜色

    // 按顺序接收一档的全部参数
    public TierSettings(
        float frame,
        float surface,
        float artwork,
        float texture,
        float textureTiling,
        float width,
        float frequency,
        float sharpness,
        float idle,
        Color pearl,
        Color rainbow,
        float text,
        Color textColor)
    {
        frameIntensity = frame;
        surfaceIntensity = surface;
        artIntensity = artwork;
        textureStrength = texture;
        textureScale = textureTiling;
        bandWidth = width;
        spectrumFrequency = frequency;
        reflectionSharpness = sharpness;
        idleStrength = idle;
        pearlTint = pearl;
        rainbowTint = rainbow;
        textIntensity = text;
        textTint = textColor;
    }
}
