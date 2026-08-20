using UnityEngine;

public class EnvironmentManager : MonoBehaviour
{
    public MapGrid grid;
    public TileStatusManager tileStatusManager;

    HeatSettings _heatSettings;

    CloudRenderer _cloud;
    HeatDistortionRenderer _heat;
    SnowDriftRenderer _snow;
    DustMoteRenderer _dust;
    FrostBreathRenderer _frost;
    LightShaftRenderer _shafts;
    AshFallRenderer _ash;
    SnowFallRenderer _snowFall;
    RainRenderer _rain;
    GroundFogRenderer _fog;
    Material _skyMat;

    void Awake()
    {
        _skyMat = new Material(Shader.Find("Tactics/Environment/BiomeSky"));
    }

    void OnEnable()
    {
        if (tileStatusManager != null)
            tileStatusManager.OnStatusChanged += HandleStatusChanged;
    }

    void OnDisable()
    {
        if (tileStatusManager != null)
            tileStatusManager.OnStatusChanged -= HandleStatusChanged;
    }

    void HandleStatusChanged(Vector2Int pos) => ApplyHeat(_heatSettings);

    public void Apply(EnvironmentProfile profile)
    {
        if (profile == null) return;
        ApplySky(profile.sky);
        ApplyClouds(profile.clouds);
        ApplySnow(profile.snowDrift);
        ApplyDust(profile.dustMotes);
        ApplyHeat(profile.heat);
        ApplyFrost(profile.frostBreath);
        ApplyShafts(profile.lightShafts);
        ApplyAsh(profile.ashFall);
        ApplySnowFall(profile.snowFall);
        ApplyRain(profile.rain);
        ApplyGroundFog(profile.groundFog);
    }

    GameObject MakeFxObject(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        int layer = LayerMask.NameToLayer("EnvironmentFX");
        if (layer != -1) go.layer = layer;
        return go;
    }

    void ApplySky(SkySettings s)
    {
        _skyMat.SetColor("_ZenithColor", s.zenithColor);
        _skyMat.SetColor("_HorizonColor", s.horizonColor);
        _skyMat.SetColor("_NadirColor", s.nadirColor);
        RenderSettings.skybox = _skyMat;
        DynamicGI.UpdateEnvironment();
    }

    void ApplyClouds(CloudSettings s)
    {
        if (!s.enabled)
        {
            if (_cloud != null) { Destroy(_cloud.gameObject); _cloud = null; }
            return;
        }

        if (_cloud == null)
        {
            var go = MakeFxObject("CloudVolume");
            _cloud = go.AddComponent<CloudRenderer>();
        }

        _cloud.Configure(s, grid);
    }

    void ApplySnow(SnowDriftSettings s)
    {
        if (!s.enabled)
        {
            if (_snow != null) { 
                Destroy(_snow.gameObject); _snow = null; 
            }
            return;
        }
        if (_snow == null)
        {
            var go = MakeFxObject("SnowDrift");
            _snow = go.AddComponent<SnowDriftRenderer>();
        }
        _snow.Configure(s, grid);
    }

    void ApplyDust(DustMoteSettings s)
    {
        if (!s.enabled)
        {
            if (_dust != null) { 
                Destroy(_dust.gameObject); _dust = null; 
            }
            return;
        }
        if (_dust == null)
        {
            var go = MakeFxObject("DustMotes");
            _dust = go.AddComponent<DustMoteRenderer>();
        }
        _dust.Configure(s, grid);
    }

    void ApplyHeat(HeatSettings s)
    {
        _heatSettings = s;

        if (!s.enabled)
        {
            if (_heat != null) {
                Destroy(_heat.gameObject); _heat = null;
            }
            return;
        }

        if (_heat == null)
        {
            var go = MakeFxObject("HeatDistortion");
            _heat = go.AddComponent<HeatDistortionRenderer>();
        }

        _heat.Configure(s, grid);
    }

    void ApplyFrost(FrostBreathSettings s)
    {
        if (!s.enabled)
        {
            if (_frost != null) { 
                Destroy(_frost.gameObject); _frost = null; 
            }
            return;
        }

        if (_frost == null)
        {
            var go = MakeFxObject("FrostBreath");
            _frost = go.AddComponent<FrostBreathRenderer>();
        }

        _frost.Configure(s, grid);
    }

    void ApplyShafts(LightShaftSettings s)
    {
        if (!s.enabled)
        {
            if (_shafts != null) { 
                Destroy(_shafts.gameObject); _shafts = null; 
            }
            return;
        }

        if (_shafts == null)
        {
            var go = MakeFxObject("LightShafts");
            _shafts = go.AddComponent<LightShaftRenderer>();
        }

        _shafts.Configure(s, grid);
    }

    void ApplyAsh(AshFallSettings s)
    {
        if (!s.enabled)
        {
            if (_ash != null) { 
                Destroy(_ash.gameObject); _ash = null; 
            }
            return;
        }

        if (_ash == null)
        {
            var go = MakeFxObject("AshFall");
            _ash = go.AddComponent<AshFallRenderer>();
        }

        _ash.Configure(s, grid);
    }

    void ApplySnowFall(SnowFallSettings s)
    {
        if (!s.enabled)
        {
            if (_snowFall != null) { 
                Destroy(_snowFall.gameObject); _snowFall = null; 
            }
            return;
        }

        if (_snowFall == null)
        {
            var go = MakeFxObject("SnowFall");
            _snowFall = go.AddComponent<SnowFallRenderer>();
        }

        _snowFall.Configure(s, grid);
    }

    void ApplyRain(RainSettings s)
    {
        if (!s.enabled)
        {
            if (_rain != null) { 
                Destroy(_rain.gameObject); _rain = null; 
            }
            return;
        }

        if (_rain == null)
        {
            var go = MakeFxObject("Rain");
            _rain = go.AddComponent<RainRenderer>();
        }

        _rain.Configure(s, grid);
    }

    void ApplyGroundFog(GroundFogSettings s)
    {
        if (!s.enabled)
        {
            if (_fog != null) { 
                Destroy(_fog.gameObject); _fog = null; 
            }
            return;
        }

        if (_fog == null)
        {
            var go = MakeFxObject("GroundFog");
            _fog = go.AddComponent<GroundFogRenderer>();
        }

        _fog.Configure(s, grid);
    }
}
