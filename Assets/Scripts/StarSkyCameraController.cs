// SPDX-License-Identifier: GPL-2.0-or-later

using UnityEngine;

namespace StarSky
{
    public sealed class StarSkyCameraController : MonoBehaviour
    {
        public StarSkyRenderer rendererTarget;
        public StarSkyControlPanel controlPanelV2;
        public float dragDegreesPerPixel = 0.12f;
        public float wheelZoomFactor = 0.88f;
        public float keyboardDegreesPerSecond = 30.0f;

        private void Reset()
        {
            rendererTarget = FindFirstObjectByType<StarSkyRenderer>();
            controlPanelV2 = FindFirstObjectByType<StarSkyControlPanel>();
        }

        private void Update()
        {
            if (rendererTarget == null)
                return;

            bool pointerOverPanel = controlPanelV2 != null && controlPanelV2.IsPointerOverPanel;

            if (!pointerOverPanel && Input.GetMouseButton(0))
            {
                rendererTarget.centerRightAscensionDegrees -= Input.GetAxis("Mouse X") * dragDegreesPerPixel;
                rendererTarget.centerDeclinationDegrees += Input.GetAxis("Mouse Y") * dragDegreesPerPixel;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(horizontal) > 0.001f || Mathf.Abs(vertical) > 0.001f)
            {
                float step = keyboardDegreesPerSecond * Time.deltaTime;
                rendererTarget.centerRightAscensionDegrees += horizontal * step;
                rendererTarget.centerDeclinationDegrees += vertical * step;
            }

            float scroll = pointerOverPanel ? 0.0f : Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float factor = Mathf.Pow(wheelZoomFactor, scroll);
                rendererTarget.fovDegrees = Mathf.Clamp(rendererTarget.fovDegrees * factor, 0.1f, 220.0f);
            }

            rendererTarget.centerRightAscensionDegrees = RepeatDegrees(rendererTarget.centerRightAscensionDegrees);
            rendererTarget.centerDeclinationDegrees = Mathf.Clamp(rendererTarget.centerDeclinationDegrees, -89.9f, 89.9f);
        }

        private static float RepeatDegrees(float degrees)
        {
            degrees %= 360.0f;
            if (degrees < 0.0f)
                degrees += 360.0f;
            return degrees;
        }
    }
}
