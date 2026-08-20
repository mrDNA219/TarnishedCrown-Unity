using UnityEngine;
using TMPro;

public class DamageNumberUI : MonoBehaviour
{
    [Header("Motion")]
    public float duration = 0.8f;
    public float riseDistance = 1.2f;

    [Header("Stamp Reveal")]
    public float stampDuration = 0.15f;

    [Header("Colors")]
    public bool useNormalGradient = true;
    public Color normalColor = Color.white; 
    public Color normalColorTop = Color.white;
    public Color normalColorBottom = new(0.75f, 0.75f, 0.75f);
    public Color critColor = new(1f, 0.55f, 0.1f);
    public bool useHealGradient = true;
    public Color healColor = new(0.3f, 0.9f, 0.3f); 
    public Color healColorTop = new(0.6f, 1f, 0.4f);
    public Color healColorBottom = new(0.15f, 0.7f, 0.2f);

    [Header("Crit")]
    public float critFontSizeBonus = 10f;

    [Header("Outline")]
    public bool enableOutline = true;
    public Color outlineColor = Color.black;
    [Range(0f, 1f)] public float outlineWidth = 0.2f;
    [Range(0f, 1f)] public float outlineSoftness = 0f;

    [SerializeField] TMP_Text label;

    static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
    static readonly int OutlineWidthProp = Shader.PropertyToID("_OutlineWidth");
    static readonly int OutlineSoftnessProp = Shader.PropertyToID("_OutlineSoftness");

    Vector3 _start;
    float _baseFontSize;
    float _elapsed;
    float _revealMinX;
    float _revealMaxX;
    bool _revealComplete;
    Material _instanceMaterial;

    void Awake()
    {
        if (label == null)
            label = GetComponentInChildren<TMP_Text>();
        _baseFontSize = label.fontSize;

        if (enableOutline)
        {
            _instanceMaterial = label.fontMaterial;
            _instanceMaterial.SetColor(OutlineColorProp, outlineColor);
            _instanceMaterial.SetFloat(OutlineWidthProp, outlineWidth);
            _instanceMaterial.SetFloat(OutlineSoftnessProp, outlineSoftness);
        }
    }

    void OnDestroy()
    {
        if (_instanceMaterial != null)
            Destroy(_instanceMaterial);
    }

    public void Play(int amount, bool isCrit = false, bool isHeal = false)
    {
        label.text = isHeal ? "+" + amount : amount.ToString();
        label.fontSize = _baseFontSize + (isCrit ? critFontSizeBonus : 0f);

        if (isHeal && useHealGradient)
        {
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(healColorTop, healColorTop, healColorBottom, healColorBottom);
            label.color = Color.white;
        }
        else if (isHeal)
        {
            label.enableVertexGradient = false;
            Color c = healColor;
            c.a = 1f;
            label.color = c;
        }
        else if (!isCrit && useNormalGradient)
        {
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(normalColorTop, normalColorTop, normalColorBottom, normalColorBottom);
            label.color = Color.white;
        }
        else
        {
            label.enableVertexGradient = false;
            Color c = isCrit ? critColor : normalColor;
            c.a = 1f;
            label.color = c;
        }

        label.ForceMeshUpdate();
        ComputeRevealBounds();
        ApplyReveal(0f);

        _start = transform.position;
        transform.position = _start + Vector3.up * riseDistance; 
        _elapsed = 0f;
        _revealComplete = false;
    }

    void ComputeRevealBounds()
    {
        _revealMinX = float.MaxValue;
        _revealMaxX = float.MinValue;

        TMP_TextInfo textInfo = label.textInfo;
        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo ch = textInfo.characterInfo[i];
            if (!ch.isVisible) continue;
            _revealMinX = Mathf.Min(_revealMinX, ch.bottomLeft.x);
            _revealMaxX = Mathf.Max(_revealMaxX, ch.topRight.x);
        }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;

        _elapsed += Time.deltaTime;

        if (_elapsed < stampDuration)
        {
            ApplyReveal(_elapsed / Mathf.Max(0.001f, stampDuration));
            return;
        }

        if (!_revealComplete)
        {
            ApplyReveal(1f);
            _revealComplete = true;
        }

        float t = Mathf.Clamp01((_elapsed - stampDuration) / duration);
        transform.position = Vector3.Lerp(_start + Vector3.up * riseDistance, _start, t);

        if (t >= 1f)
            Destroy(gameObject);
    }

    void ApplyReveal(float stampT)
    {
        TMP_TextInfo textInfo = label.textInfo;
        float revealX = Mathf.Lerp(_revealMinX, _revealMaxX, stampT);

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo ch = textInfo.characterInfo[i];
            if (!ch.isVisible) continue;

            Color32[] vertexColors = textInfo.meshInfo[ch.materialReferenceIndex].colors32;
            int vertexIndex = ch.vertexIndex;

            float width = Mathf.Max(0.0001f, ch.topRight.x - ch.bottomLeft.x);
            float coverage = Mathf.Clamp01((revealX - ch.bottomLeft.x) / width);
            byte alpha = (byte)(coverage * 255f);

            for (int v = 0; v < 4; v++)
            {
                Color32 vc = vertexColors[vertexIndex + v];
                vc.a = alpha;
                vertexColors[vertexIndex + v] = vc;
            }
        }

        label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }
}
