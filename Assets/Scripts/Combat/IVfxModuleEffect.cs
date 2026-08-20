using System;
using UnityEngine;

public interface IVfxModuleEffect
{
    void Play(Color? tint, float? durationOverride, Action onFinished);
}
