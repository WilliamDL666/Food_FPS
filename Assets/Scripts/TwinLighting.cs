using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace NeonSiege
{
    // 仅覆盖当前场地的全局色调。关闭此场地时还原旧港的日照与雾。
    internal sealed class TwinLighting
    {
        readonly PostProcessProfile profile;
        Quaternion angle;
        float strength,density;
        Color fog;
        public TwinLighting(GameObject host)
        {
            var v=host.AddComponent<PostProcessVolume>();
            v.priority=16;
            v.isGlobal=true;
            profile=v.sharedProfile=ScriptableObject.CreateInstance<PostProcessProfile>();
            var ao=profile.AddSettings<AmbientOcclusion>();
            ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            ao.intensity.Override(1.19f);
            ao.color.Override(new Color(.18f,.055f,.15f));
            ao.ambientOnly.Override(false);
            var bloom=profile.AddSettings<Bloom>();
            bloom.intensity.Override(.78f);
            bloom.threshold.Override(1.15f);
            bloom.softKnee.Override(.6f);
            bloom.diffusion.Override(6.4f);
            var grade=profile.AddSettings<ColorGrading>();
            grade.saturation.Override(10);
            grade.temperature.Override(3);
            grade.postExposure.Override(.34f);
            grade.contrast.Override(6);
            var vig=profile.AddSettings<Vignette>();
            vig.intensity.Override(.126f);
        }
        public void Enable()
        {
            var s=RenderSettings.sun;
            if(s)
            {
                angle=s.transform.rotation;strength=s.shadowStrength;
                s.transform.rotation=Quaternion.Euler(58,116,0);
                s.shadowStrength=.66f;
            }
            density=RenderSettings.fogDensity;
            fog=RenderSettings.fogColor;
            RenderSettings.fogDensity=.0115f;
            RenderSettings.fogColor=new Color(1,.756f,.822f);
            if(profile.TryGetSettings(out AmbientOcclusion ao))ao.enabled.value=GameSettings.Quality>0;
            if(profile.TryGetSettings(out Bloom bloom))bloom.enabled.value=GameSettings.Quality>0;
        }
        public void Restore()
        {
            var s=RenderSettings.sun;
            if(s){s.transform.rotation=angle;s.shadowStrength=strength;}
            RenderSettings.fogColor=fog;RenderSettings.fogDensity=density;
        }
        public void Dispose()
        {
            foreach(var item in profile.settings)if(item)Object.Destroy(item);
            Object.Destroy(profile);
        }
    }
}
