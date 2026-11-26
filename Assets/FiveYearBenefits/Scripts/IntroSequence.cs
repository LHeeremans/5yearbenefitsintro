using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;

namespace FiveYearBenefits
{
    /// <summary>
    /// De intro van "5-year benefits" in vier delen:
    /// 1. Passthrough aan met een donker filter. De namen en de beschrijving verschijnen, daarna het kader.
    /// 2. De video in het kader speelt af (laadscherm, 20 s). Daarna fade naar zwart.
    /// 3. Fade in vanuit zwart in de kamer, dan zoomt het beeld naar de deur.
    /// 4. In de kamer verschijnt de titel.
    /// </summary>
    public class IntroSequence : MonoBehaviour
    {
        [Header("Algemeen")]
        [SerializeField] bool playOnStart = true;
        [Tooltip("De XR-camera (Main Camera in de XR Origin).")]
        [SerializeField] Camera xrCamera;
        [Tooltip("De XR Origin (de rig die je verplaatst bij het inzoomen).")]
        [SerializeField] Transform xrOrigin;
        [SerializeField] PassthroughSwitch passthrough;

        [Header("Scene 1 – Passthrough met donker filter")]
        [Tooltip("Hoe donker het filter over de echte ruimte is (0 = geen filter, 1 = zwart).")]
        [Range(0f, 1f)] [SerializeField] float dimAmount = 0.7f;
        [SerializeField] float dimFadeDuration = 2f;
        [Tooltip("Alles wat bij scene 1 en 2 hoort (teksten, kader). Wordt bij het begin voor de speler gezet.")]
        [SerializeField] Transform passthroughContent;
        [Tooltip("Zet de inhoud bij het begin recht voor de kijkrichting van de speler.")]
        [SerializeField] bool placeContentInFrontOfPlayer = true;
        [SerializeField] float contentDistance = 2.5f;
        [SerializeField] CanvasGroup credits;
        [SerializeField] CanvasGroup description;
        [Tooltip("Het kader in het midden (met de video).")]
        [SerializeField] Transform frame;
        [SerializeField] float delayBeforeCredits = 1.5f;
        [SerializeField] float delayBeforeDescription = 1f;
        [SerializeField] float delayBeforeFrame = 1.5f;
        [SerializeField] float textFadeDuration = 1.5f;
        [SerializeField] float frameAppearDuration = 1.2f;

        [Header("Scene 2 – Video in het kader")]
        [SerializeField] VideoPlayer videoPlayer;
        [Tooltip("Hoe lang het laadscherm duurt. 0 = de lengte van de video.")]
        [SerializeField] float videoDuration = 20f;
        [Tooltip("Optioneel: het label dat aftelt ('20s').")]
        [SerializeField] TMP_Text countdownLabel;
        [SerializeField] float delayBeforeVideo = 1f;
        [SerializeField] float fadeOutDuration = 2f;

        [Header("Scene 3 – Fade in en inzoomen naar de deur")]
        [Tooltip("De kamer. Staat uit tijdens scene 1 en 2.")]
        [SerializeField] GameObject room;
        [Tooltip("Waar de XR Origin staat als scene 3 begint (ver van de deur).")]
        [SerializeField] Transform doorStartPoint;
        [Tooltip("Waar de XR Origin eindigt (door de deur, in de kamer).")]
        [SerializeField] Transform doorEndPoint;
        [SerializeField] float blackHoldDuration = 1f;
        [SerializeField] float fadeInDuration = 2.5f;
        [SerializeField] float delayBeforeZoom = 1.5f;
        [SerializeField] float zoomDuration = 6f;
        [Tooltip("Snelheidsverloop van het inzoomen. Rustig beginnen en eindigen voelt het prettigst in VR.")]
        [SerializeField] AnimationCurve zoomCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Scene 4 – Titel")]
        [SerializeField] CanvasGroup title;
        [SerializeField] float delayBeforeTitle = 1.5f;
        [SerializeField] float titleFadeDuration = 2f;

        [Header("Klaar")]
        public UnityEvent onFinished;

        ViewOverlay _fader;
        ViewOverlay _dimmer;
        Vector3 _frameScale = Vector3.one;

        public bool IsPlaying { get; private set; }

        void Start()
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (IsPlaying) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            IsPlaying = true;
            if (xrCamera == null) xrCamera = Camera.main;
            Setup();

            // ---------- Scene 1 ----------
            if (passthrough != null) passthrough.SetPassthrough(true);
            yield return null; // één frame wachten zodat de camerapositie bekend is
            PlaceContent();

            _fader.FadeTo(0f, 1.5f);
            yield return _dimmer.FadeTo(dimAmount, dimFadeDuration);

            yield return new WaitForSeconds(delayBeforeCredits);
            yield return FadeGroup(credits, 1f, textFadeDuration);

            yield return new WaitForSeconds(delayBeforeDescription);
            yield return FadeGroup(description, 1f, textFadeDuration);

            yield return new WaitForSeconds(delayBeforeFrame);
            yield return AppearFrame();

            // ---------- Scene 2 ----------
            yield return new WaitForSeconds(delayBeforeVideo);
            yield return PlayVideo();
            yield return _fader.FadeTo(1f, fadeOutDuration);

            // ---------- Scene 3 ----------
            if (videoPlayer != null) videoPlayer.Stop();
            if (passthroughContent != null) passthroughContent.gameObject.SetActive(false);
            _dimmer.SetAlpha(0f);
            if (passthrough != null) passthrough.SetPassthrough(false);
            if (room != null) room.SetActive(true);
            MoveOrigin(doorStartPoint, doorStartPoint, 0f);

            yield return new WaitForSeconds(blackHoldDuration);
            yield return _fader.FadeTo(0f, fadeInDuration);

            yield return new WaitForSeconds(delayBeforeZoom);
            yield return ZoomToDoor();

            // ---------- Scene 4 ----------
            yield return new WaitForSeconds(delayBeforeTitle);
            yield return FadeGroup(title, 1f, titleFadeDuration);

            IsPlaying = false;
            onFinished?.Invoke();
        }

        void Setup()
        {
            var follow = xrCamera != null ? xrCamera.transform : transform;
            if (_fader == null) _fader = ViewOverlay.Create("Intro Fader", follow, 0.3f, true, Color.black, 4500);
            if (_dimmer == null) _dimmer = ViewOverlay.Create("Intro Dimmer", follow, 30f, false, new Color(0f, 0f, 0f, 0f), 2900);

            _fader.SetAlpha(1f);
            _dimmer.SetAlpha(0f);

            SetGroup(credits, 0f);
            SetGroup(description, 0f);
            SetGroup(title, 0f);

            if (frame != null)
            {
                _frameScale = frame.localScale;
                frame.gameObject.SetActive(false);
            }
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
            if (passthroughContent != null) passthroughContent.gameObject.SetActive(true);
            if (room != null) room.SetActive(false);

            if (videoPlayer != null)
            {
                videoPlayer.playOnAwake = false;
                videoPlayer.isLooping = false;
                videoPlayer.Prepare();
            }
        }

        void PlaceContent()
        {
            if (!placeContentInFrontOfPlayer || passthroughContent == null || xrCamera == null) return;

            var cam = xrCamera.transform;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            var pos = cam.position + forward * contentDistance;
            pos.y = cam.position.y; // op ooghoogte
            passthroughContent.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
        }

        IEnumerator AppearFrame()
        {
            if (frame == null) yield break;
            frame.gameObject.SetActive(true);
            var group = frame.GetComponent<CanvasGroup>();

            for (float t = 0f; t < frameAppearDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / frameAppearDuration);
                frame.localScale = _frameScale * Mathf.Lerp(0.85f, 1f, k);
                if (group != null) group.alpha = k;
                yield return null;
            }
            frame.localScale = _frameScale;
            if (group != null) group.alpha = 1f;
        }

        IEnumerator PlayVideo()
        {
            float duration = videoDuration;

            if (videoPlayer != null)
            {
                float wait = 0f;
                while (!videoPlayer.isPrepared && wait < 5f)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }
                videoPlayer.Play();
                if (duration <= 0f) duration = (float)videoPlayer.length;
            }
            if (duration <= 0f) duration = 20f;

            if (countdownLabel != null) countdownLabel.gameObject.SetActive(true);

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (countdownLabel != null)
                    countdownLabel.text = Mathf.CeilToInt(duration - t) + "s";
                yield return null;
            }

            if (countdownLabel != null) countdownLabel.text = "0s";
        }

        IEnumerator ZoomToDoor()
        {
            if (xrOrigin == null || doorStartPoint == null || doorEndPoint == null) yield break;

            for (float t = 0f; t < zoomDuration; t += Time.deltaTime)
            {
                MoveOrigin(doorStartPoint, doorEndPoint, zoomCurve.Evaluate(t / zoomDuration));
                yield return null;
            }
            MoveOrigin(doorStartPoint, doorEndPoint, 1f);
        }

        void MoveOrigin(Transform from, Transform to, float k)
        {
            if (xrOrigin == null || from == null || to == null) return;
            xrOrigin.SetPositionAndRotation(
                Vector3.LerpUnclamped(from.position, to.position, k),
                Quaternion.SlerpUnclamped(from.rotation, to.rotation, k));
        }

        static void SetGroup(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.gameObject.SetActive(true);
        }

        static IEnumerator FadeGroup(CanvasGroup group, float to, float duration)
        {
            if (group == null) yield break;
            float from = group.alpha;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
