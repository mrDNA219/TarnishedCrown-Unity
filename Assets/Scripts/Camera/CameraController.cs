using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField] Camera cam;

    [Header("References")]
    public MapGrid grid;

    [Header("Settings")]
    public float rotationDuration = 1f;
    public float orbitDistance = 20f;
    [Range(1f, 1.5f)]
    public float viewMargin = 1.05f;
    public Vector3 pivotOffset = Vector3.zero;

    [Header("Shake")]
    public float shakeFrequency = 25f;

    private Vector3 _pivotPoint;
    private float _targetYAngle;
    private float _currentYAngle;
    private float _topDownXAngle = 90f;
    private float _isometricXAngle = 30f;
    private float _currentXAngle;
    private bool topDown = false;

    private float _shakeIntensity;
    private float _shakeDuration;
    private float _shakeElapsed;
    private Vector3 _shakeOffset;

    void Start()
    {
        float centerX = (grid.width  - 1) * grid.tileSize / 2f;
        float centerZ = (grid.depth  - 1) * grid.tileSize / 2f;
        _pivotPoint = new Vector3(centerX, 0f, centerZ) + pivotOffset;

        cam.orthographic = true;
        _targetYAngle = 45f;
        _currentYAngle = 45f;

        cam.orthographicSize = ComputeOrthographicSize();
        PositionCamera();
    }

    void LateUpdate()
    {
        if (Keyboard.current.qKey.wasPressedThisFrame) _targetYAngle -= 90f;
        if (Keyboard.current.eKey.wasPressedThisFrame) _targetYAngle += 90f;
        if (Keyboard.current.tKey.wasPressedThisFrame) topDown = !topDown;

        _currentYAngle = Mathf.LerpAngle(_currentYAngle, _targetYAngle, Time.deltaTime / rotationDuration);
        _currentXAngle = Mathf.LerpAngle(_currentXAngle, topDown ? _topDownXAngle : _isometricXAngle, Time.deltaTime / rotationDuration);
        UpdateShake();
        PositionCamera();
    }
    public void Shake(float intensity, float duration)
    {
        if (_shakeElapsed < _shakeDuration && intensity < _shakeIntensity) return;
        _shakeIntensity = intensity;
        _shakeDuration = duration;
        _shakeElapsed = 0f;
    }

    void UpdateShake()
    {
        if (_shakeElapsed >= _shakeDuration)
        {
            _shakeOffset = Vector3.zero;
            return;
        }

        _shakeElapsed += Time.deltaTime;
        float falloff = 1f - Mathf.Clamp01(_shakeElapsed / _shakeDuration);
        float x = (Mathf.PerlinNoise(Time.time * shakeFrequency, 0f) - 0.5f) * 2f;
        float y = (Mathf.PerlinNoise(0f, Time.time * shakeFrequency) - 0.5f) * 2f;

        _shakeOffset = (cam.transform.right * x + cam.transform.up * y) * _shakeIntensity * falloff;
    }

    void PositionCamera()
    {
        Quaternion rotation = Quaternion.Euler(_currentXAngle, _currentYAngle, 0f);
        cam.transform.position = _pivotPoint - rotation * Vector3.forward * orbitDistance + _shakeOffset ;
        cam.transform.rotation = rotation;
    }

    float ComputeOrthographicSize()
    {
        float gridW = (grid.width  - 1) * grid.tileSize;
        float gridD = (grid.depth  - 1) * grid.tileSize;
        float gridH = grid.maxHeight * grid.heightStep;

        Quaternion rot = Quaternion.Euler(30f, _targetYAngle, 0f);
        Vector3 camUp = rot * Vector3.up;
        Vector3 camRight = rot * Vector3.right;

        float hw = gridW / 2f;
        float hd = gridD / 2f;

        Vector3[] corners =
        {
            new(-hw, 0, -hd), new( hw, 0, -hd),
            new(-hw, 0,  hd), new( hw, 0,  hd),
            new(-hw, gridH, -hd), new( hw, gridH, -hd),
            new(-hw, gridH,  hd), new( hw, gridH,  hd),
        };

        float maxVert = 0f, maxHoriz = 0f;
        foreach (Vector3 c in corners)
        {
            maxVert = Mathf.Max(maxVert,  Mathf.Abs(Vector3.Dot(c, camUp)));
            maxHoriz = Mathf.Max(maxHoriz, Mathf.Abs(Vector3.Dot(c, camRight)));
        }

        return Mathf.Max(maxVert, maxHoriz / cam.aspect) * viewMargin;
    }
}
