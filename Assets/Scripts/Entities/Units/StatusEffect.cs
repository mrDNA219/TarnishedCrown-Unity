public enum StatusEffectKind { BonusActionPoints }

public class StatusEffect
{
    public string effectName;
    public StatusEffectKind kind;
    public int magnitude;
    public int duration;

    public StatusEffect(string effectName, StatusEffectKind kind, int magnitude, int duration)
    {
        this.effectName = effectName;
        this.kind = kind;
        this.magnitude = magnitude;
        this.duration = duration;
    }
}
