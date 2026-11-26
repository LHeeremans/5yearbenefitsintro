using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR.ARFoundation;

namespace FiveYearBenefits.EditorTools
{
    /// <summary>
    /// Menu: Tools > 5-year benefits > Intro opzetten.
    /// Bouwt alle objecten voor de intro in de open scene en koppelt ze aan IntroSequence.
    /// Daarna hoef je alleen je video, lettertype en kamer erin te slepen.
    /// </summary>
    public static class IntroSetupWizard
    {
        const string Root = "Assets/FiveYearBenefits";
        const float CanvasScale = 0.0015f; // 1 canvas-pixel = 1,5 mm

        [MenuItem("Tools/5-year benefits/Intro opzetten")]
        static void Build()
        {
            if (Object.FindFirstObjectByType<IntroSequence>() != null &&
                !EditorUtility.DisplayDialog("Intro opzetten",
                    "Er staat al een IntroSequence in deze scene. Toch een nieuwe opzet maken?", "Ja", "Annuleren"))
                return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Intro opzetten");
            int undoGroup = Undo.GetCurrentGroup();

            // --- XR-rig & passthrough ---
            var origin = Object.FindFirstObjectByType<XROrigin>();
            var cam = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
            if (origin == null)
                Debug.LogWarning("[Intro] Geen XR Origin gevonden. Voeg er een toe (GameObject > XR > XR Origin (VR)) en koppel hem daarna aan 'Intro Sequence'.");

            ARCameraManager arCam = null;
            if (cam != null)
            {
                arCam = cam.GetComponent<ARCameraManager>();
                if (arCam == null) arCam = Undo.AddComponent<ARCameraManager>(cam.gameObject);
            }

            if (Object.FindFirstObjectByType<ARSession>() == null)
            {
                var session = new GameObject("AR Session");
                Undo.RegisterCreatedObjectUndo(session, "AR Session");
                session.AddComponent<ARSession>();
            }

            // --- Hoofdobject ---
            var introGo = new GameObject("Intro Sequence");
            Undo.RegisterCreatedObjectUndo(introGo, "Intro Sequence");
            var sequence = introGo.AddComponent<IntroSequence>();
            var passthrough = introGo.AddComponent<PassthroughSwitch>();
            var ps = new SerializedObject(passthrough);
            ps.FindProperty("xrCamera").objectReferenceValue = cam;
            ps.FindProperty("arCameraManager").objectReferenceValue = arCam;
            ps.ApplyModifiedPropertiesWithoutUndo();

            // --- Scene 1 & 2: passthrough-inhoud ---
            var content = new GameObject("Passthrough Content");
            content.transform.SetParent(introGo.transform, false);
            content.transform.localPosition = new Vector3(0f, 1.6f, 2.5f);

            var canvas = CreateWorldCanvas("Intro Canvas", content.transform, new Vector2(1600, 1100));

            var credits = CreateText("Credits", canvas, "Walter Breukers\nJan Cleijne\nTamino Onderweegs",
                36, TextAlignmentOptions.Center, new Vector2(0, 470), new Vector2(800, 150));

            // Kader met video
            var frame = new GameObject("Frame", typeof(RectTransform), typeof(CanvasGroup));
            frame.transform.SetParent(canvas, false);
            var frameRt = (RectTransform)frame.transform;
            frameRt.sizeDelta = new Vector2(840, 620);
            frameRt.anchoredPosition = new Vector2(0, 60);

            var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)border.transform, 0f);
            border.GetComponent<Image>().color = Color.white;

            var screen = new GameObject("Video Screen", typeof(RectTransform), typeof(RawImage));
            screen.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)screen.transform, 8f);

            var renderTexture = GetOrCreateRenderTexture();
            screen.GetComponent<RawImage>().texture = renderTexture;

            var video = frame.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = renderTexture;
            video.audioOutputMode = VideoAudioOutputMode.Direct;

            var countdown = CreateText("Countdown", frame.transform, "20s", 26, TextAlignmentOptions.BottomRight,
                Vector2.zero, new Vector2(120, 50));
            var cdRt = (RectTransform)countdown.transform;
            cdRt.anchorMin = cdRt.anchorMax = cdRt.pivot = new Vector2(1, 0);
            cdRt.anchoredPosition = new Vector2(-24, 18);

            var description = CreateText("Description", canvas,
                "<b>5-year benefits</b>\nEen kort verhaal over een kunstschilder die zijn geld\nverdient door mee te doen aan medische experimenten.",
                34, TextAlignmentOptions.TopLeft, new Vector2(0, -400), new Vector2(840, 180));

            // --- Scene 3 & 4: kamer ---
            var room = new GameObject("Room (sleep je kamer hierin)");
            room.transform.SetParent(introGo.transform, false);

            var doorStart = new GameObject("Door Start Point (ver van de deur)");
            doorStart.transform.SetParent(introGo.transform, false);
            doorStart.transform.localPosition = new Vector3(0f, 0f, -6f);

            var doorEnd = new GameObject("Door End Point (in de kamer)");
            doorEnd.transform.SetParent(introGo.transform, false);
            doorEnd.transform.localPosition = Vector3.zero;

            var titleCanvas = CreateWorldCanvas("Title Canvas", room.transform, new Vector2(1200, 300));
            titleCanvas.parent.localPosition = new Vector3(1.2f, 1.7f, 2.5f);
            var title = CreateText("Title", titleCanvas, "5-year benefits", 110, TextAlignmentOptions.Center,
                Vector2.zero, new Vector2(1200, 300));

            // --- Alles koppelen ---
            var so = new SerializedObject(sequence);
            so.FindProperty("xrCamera").objectReferenceValue = cam;
            so.FindProperty("xrOrigin").objectReferenceValue = origin != null ? origin.transform : null;
            so.FindProperty("passthrough").objectReferenceValue = passthrough;
            so.FindProperty("passthroughContent").objectReferenceValue = content.transform;
            so.FindProperty("credits").objectReferenceValue = credits.GetComponent<CanvasGroup>();
            so.FindProperty("description").objectReferenceValue = description.GetComponent<CanvasGroup>();
            so.FindProperty("frame").objectReferenceValue = frame.transform;
            so.FindProperty("videoPlayer").objectReferenceValue = video;
            so.FindProperty("countdownLabel").objectReferenceValue = countdown;
            so.FindProperty("room").objectReferenceValue = room;
            so.FindProperty("doorStartPoint").objectReferenceValue = doorStart.transform;
            so.FindProperty("doorEndPoint").objectReferenceValue = doorEnd.transform;
            so.FindProperty("title").objectReferenceValue = title.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = introGo;
            EditorGUIUtility.PingObject(introGo);

            EditorUtility.DisplayDialog("Intro opgezet",
                "Klaar! Nog te doen:\n\n" +
                "1. Sleep je laadvideo in 'Video Clip' van Frame > Video Player.\n" +
                "2. Sleep je kamer in 'Room'.\n" +
                "3. Zet 'Door Start Point' vóór de deur en 'Door End Point' in de kamer.\n" +
                "4. Optioneel: kies je handschrift-lettertype op de teksten.\n" +
                "5. Zet in Project Settings > XR Plug-in Management > OpenXR (Android) de feature " +
                "'Meta Quest: Camera (Passthrough)' aan.",
                "OK");
        }

        static Transform CreateWorldCanvas(string name, Transform parent, Vector2 size)
        {
            var holder = new GameObject(name + " Holder");
            holder.transform.SetParent(parent, false);

            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(holder.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * CanvasScale;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 10;
            return go.transform;
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
            TextAlignmentOptions align, Vector2 pos, Vector2 boxSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = boxSize;
            rt.anchoredPosition = pos;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        static RenderTexture GetOrCreateRenderTexture()
        {
            const string path = Root + "/IntroVideo.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt != null) return rt;

            rt = new RenderTexture(1920, 1080, 0) { name = "IntroVideo" };
            AssetDatabase.CreateAsset(rt, path);
            AssetDatabase.SaveAssets();
            return rt;
        }
    }
}
