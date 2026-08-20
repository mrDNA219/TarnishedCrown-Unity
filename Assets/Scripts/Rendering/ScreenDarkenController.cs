using UnityEngine;

public class ScreenDarkenController : MonoBehaviour
{
    public static float CurrentAmount { get; private set; }

    float _current;
    float _target;
    float _rate;

    public void BeginDarken(float amount, float fadeInDuration)
    {
        _target = amount;
        _rate = fadeInDuration > 0f ? amount / fadeInDuration : 1000f;
    }

    public void EndDarken(float fadeOutDuration)
    {
        _target = 0f;
        _rate = fadeOutDuration > 0f ? _current / fadeOutDuration : 1000f;
    }

    void Update()
    {
        _current = Mathf.MoveTowards(_current, _target, Mathf.Max(_rate, 0.01f) * Time.deltaTime);
        CurrentAmount = _current;
    }
}
