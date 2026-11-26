using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace FiveYearBenefits
{
    /// <summary>
    /// Zet passthrough (de echte ruimte om je heen zien) aan of uit.
    /// Vereist: AR Session in de scene, ARCameraManager op de XR-camera en in
    /// Project Settings > XR Plug-in Management > OpenXR de feature "Meta Quest: Camera (Passthrough)".
    /// </summary>
    public class PassthroughSwitch : MonoBehaviour
    {
        [SerializeField] Camera xrCamera;
        [SerializeField] ARCameraManager arCameraManager;

        [Tooltip("Achtergrond als passthrough uit staat (bijv. zwart voor de donkere kamer).")]
        [SerializeField] Color backgroundWhenOff = Color.black;

        public bool IsOn { get; private set; }

        void Reset()
        {
            xrCamera = Camera.main;
            if (xrCamera != null) arCameraManager = xrCamera.GetComponent<ARCameraManager>();
        }

        public void SetPassthrough(bool on)
        {
            IsOn = on;
            if (xrCamera == null) xrCamera = Camera.main;
            if (arCameraManager == null && xrCamera != null) arCameraManager = xrCamera.GetComponent<ARCameraManager>();

            if (arCameraManager != null) arCameraManager.enabled = on;
            else if (on) Debug.LogWarning("[Intro] Geen ARCameraManager op de camera: passthrough kan niet aan.");

            if (xrCamera != null)
            {
                xrCamera.clearFlags = CameraClearFlags.SolidColor;
                // Alpha 0 = gaten in het beeld waar de passthrough doorheen komt.
                xrCamera.backgroundColor = on ? new Color(0f, 0f, 0f, 0f) : backgroundWhenOff;
            }
        }
    }
}
