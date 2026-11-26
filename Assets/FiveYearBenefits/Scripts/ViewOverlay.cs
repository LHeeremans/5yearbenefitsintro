using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace FiveYearBenefits
{
    /// <summary>
    /// Een binnenstebuiten-bol rond het hoofd van de speler, in één effen kleur.
    /// - "Fader": kleine bol die altijd bovenop alles tekent (fade van/naar zwart).
    /// - "Dimmer": grote bol die alleen de achtergrond (passthrough) donkerder maakt;
    ///   tekst en het kader dat dichterbij staat blijven helder.
    /// </summary>
    public class ViewOverlay : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int ZTestId = Shader.PropertyToID("_ZTest");
        static readonly int CullId = Shader.PropertyToID("_Cull");

        Transform _target;
        Material _material;
        Color _color;
        Coroutine _fade;

        public float Alpha => _color.a;

        /// <param name="radius">Straal in meters.</param>
        /// <param name="alwaysOnTop">True: tekent over alles heen (fader). False: alleen achter objecten die dichterbij staan (dimmer).</param>
        public static ViewOverlay Create(string name, Transform followTarget, float radius, bool alwaysOnTop, Color color, int renderQueue)
        {
            var shader = Resources.Load<Shader>("IntroOverlay");
            if (shader == null)
            {
                Debug.LogError("[Intro] Shader 'IntroOverlay' niet gevonden in een Resources-map.");
                return null;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var overlay = go.AddComponent<ViewOverlay>();
            overlay._target = followTarget;
            overlay._material = new Material(shader) { renderQueue = renderQueue };
            overlay._material.SetFloat(ZTestId, (float)(alwaysOnTop ? CompareFunction.Always : CompareFunction.LessEqual));
            overlay._material.SetFloat(CullId, (float)CullMode.Front); // binnenkant van de bol tekenen
            renderer.sharedMaterial = overlay._material;

            go.transform.localScale = Vector3.one * (radius * 2f);
            overlay.SetColor(color);
            overlay.LateUpdate();
            return overlay;
        }

        public void SetColor(Color color)
        {
            _color = color;
            _material.SetColor(ColorId, _color);
            // Helemaal transparant = niet tekenen (scheelt performance op de Quest).
            GetComponent<MeshRenderer>().enabled = _color.a > 0.001f;
        }

        public void SetAlpha(float alpha)
        {
            var c = _color;
            c.a = Mathf.Clamp01(alpha);
            SetColor(c);
        }

        public Coroutine FadeTo(float alpha, float duration)
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeRoutine(alpha, duration));
            return _fade;
        }

        IEnumerator FadeRoutine(float to, float duration)
        {
            float from = _color.a;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
                yield return null;
            }
            SetAlpha(to);
            _fade = null;
        }

        void LateUpdate()
        {
            if (_target != null) transform.position = _target.position;
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
