using System;
using UnityEngine;

public static class NoiseSystem
{
    // (vị trí tiếng động, bán kính lan truyền, mức độ ồn từ 0 đến 1)
    public static event Action<Vector3, float, float> OnNoiseEmitted;

    public static void EmitNoise(Vector3 position, float radius, float loudness)
    {
        OnNoiseEmitted?.Invoke(position, radius, Mathf.Clamp01(loudness));
    }
}