using UnityEngine;

namespace XingyiStarry.Minimap.Game
{
    internal static class MinimapCamera
    {
        internal static Camera? GetCamera(SS_ANNW_Game game)
        {
            if (game == null)
            {
                return null;
            }

            Camera3D controller = game.cam_control;
            if (controller != null)
            {
                Camera controlledCamera = controller.cam;
                if (controlledCamera != null && controlledCamera.isActiveAndEnabled)
                {
                    return controlledCamera;
                }
            }

            // The debug/free camera can replace Camera3D while the battle is still active.
            return Camera.main;
        }

        internal static void LookAt(SS_ANNW_Game game, Vector3 worldPosition)
        {
            if (game == null || game.cam_control == null)
            {
                return;
            }

            // During AI/autoplay sequences native tracking may otherwise move the camera
            // straight back. This is the same local free-camera flag used by CameraInput.
            if (game.mouse_input != null)
            {
                game.mouse_input.free_mode = true;
            }
            game.cam_control.LookAt(worldPosition, 0f);
        }

        internal static bool TryGetViewportGroundCorners(SS_ANNW_Game game, Vector3[] corners)
        {
            if (corners == null || corners.Length < 4)
            {
                return false;
            }

            Camera? camera = GetCamera(game);
            if (camera == null || camera.pixelWidth <= 0 || camera.pixelHeight <= 0)
            {
                ClearCorners(corners);
                return false;
            }

            Plane ground = new Plane(Vector3.up, 0f);
            for (int i = 0; i < 4; i++)
            {
                // Bottom-left, bottom-right, top-right, top-left.
                float viewportX = i == 1 || i == 2 ? 1f : 0f;
                float viewportY = i >= 2 ? 1f : 0f;
                Vector3 screenPoint = camera.ViewportToScreenPoint(new Vector3(viewportX, viewportY, 0f));
                Ray ray = camera.ScreenPointToRay(screenPoint);
                if (!ground.Raycast(ray, out float distance) || distance < 0f
                    || float.IsNaN(distance) || float.IsInfinity(distance))
                {
                    ClearCorners(corners);
                    return false;
                }

                Vector3 point = ray.GetPoint(distance);
                if (!IsFinite(point))
                {
                    ClearCorners(corners);
                    return false;
                }
                corners[i] = point;
            }
            return true;
        }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x)
                && !float.IsNaN(value.y) && !float.IsInfinity(value.y)
                && !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        }

        private static void ClearCorners(Vector3[] corners)
        {
            for (int i = 0; i < 4; i++)
            {
                corners[i] = Vector3.zero;
            }
        }
    }
}
