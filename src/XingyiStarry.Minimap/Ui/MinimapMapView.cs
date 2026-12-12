using System;
using System.Collections.Generic;
using ANNW;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace XingyiStarry.Minimap.Ui
{
    internal sealed class MinimapMapView : MonoBehaviour
    {
        private const float RefreshInterval = 0.2f;
        private const float InvHexWorldDx = 1f / 0.75f;
        private const float HexWorldDy = 0.8660254f;
        private static readonly Color DarkFog = new Color(0f, 0f, 0f, 0.78f);
        private static readonly Color DetectedFog = new Color(0f, 0f, 0f, 0.42f);
        private static readonly Func<FOWMap?> GetDisplayFow = AccessTools.MethodDelegate<Func<FOWMap?>>(
            AccessTools.Method(typeof(GS_Battle), "GetDisplayFOWMap", Type.EmptyTypes));
        private static readonly Func<Inctor2, Vector3> GetHexWorld = AccessTools.MethodDelegate<Func<Inctor2, Vector3>>(
            AccessTools.Method(typeof(SS_ANNW_Game), "GetWP", new[] { typeof(Inctor2) }));

        private readonly MiniMapRenderer _unitRenderer = new MiniMapRenderer();

        private GS_Battle? _battle;
        private RectTransform? _contentRect;
        private RawImage? _terrainImage;
        private RawImage? _fogImage;
        private RawImage? _unitImage;
        private MiniMapGen? _mapGen;
        private Texture2D? _unitTexture;
        private Texture2D? _fogTexture;
        private Color[]? _fogPixels;
        private float[]? _terrainMaskAlpha;
        private bool _mapDirty = true;
        private float _nextRefresh;
        private float _mapPadding;
        private Vector2 _lastContainerSize;
        private Rect _navigationBounds;
        private bool _hasNavigationBounds;

        internal RectTransform ContentRect
        {
            get
            {
                EnsureHierarchy();
                return _contentRect!;
            }
        }

        internal bool Ready
        {
            get
            {
                return _battle != null && _mapGen != null && _terrainImage != null && _terrainImage.texture != null;
            }
        }

        internal void Bind(GS_Battle battle)
        {
            if (battle == null || battle.terrain == null || battle.all_unit == null)
            {
                DisposeLayers();
                return;
            }

            EnsureHierarchy();
            if (!ReferenceEquals(_battle, battle))
            {
                DisposeLayers();
                _battle = battle;
            }

            MarkMapDirty();
            MarkUnitsDirty();
            Tick();
        }

        internal void MarkMapDirty()
        {
            _mapDirty = true;
            _nextRefresh = 0f;
        }

        internal void MarkUnitsDirty()
        {
            _nextRefresh = 0f;
        }

        internal void Tick()
        {
            if (_battle == null || _battle.terrain == null || _battle.all_unit == null)
            {
                return;
            }

            EnsureHierarchy();
            float now = Time.unscaledTime;
            if (now < _nextRefresh)
            {
                return;
            }
            _nextRefresh = now + RefreshInterval;

            if (_mapDirty)
            {
                RebuildMap();
            }
            // Periodic refresh is intentional: movement, unloading and scripted FOW changes
            // do not all raise the same native event. Events only coalesce the next refresh.
            RebuildUnitsAndFog();

            if (Ready && ContentRect.rect.size != _lastContainerSize)
            {
                LayoutLayers();
            }
        }

        internal bool TryScreenToWorld(Vector2 screenPoint, Camera eventCamera, out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (!Ready || !_hasNavigationBounds || !IsFinite(screenPoint)
                || _battle == null || _terrainImage == null || _mapGen == null)
            {
                return false;
            }

            TerrainData terrain = _battle.terrain;
            RectTransform imageRect = _terrainImage.rectTransform;
            if (imageRect.rect.width <= 0f || imageRect.rect.height <= 0f || terrain.size.x <= 0 || terrain.size.y <= 0)
            {
                return false;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    imageRect, screenPoint, eventCamera, out Vector2 imagePoint))
            {
                return false;
            }

            float textureX = (imagePoint.x / imageRect.rect.width + 0.5f) * _terrainImage.texture.width;
            float textureY = (imagePoint.y / imageRect.rect.height + 0.5f) * _terrainImage.texture.height;
            Vector3 origin = GetHexWorld(terrain.pos_min);
            float originY = _mapGen.tile_size * 0.5f
                + (IsStaggered(Inctor2.Zero, terrain.half_size.x % 2 == 0) ? 7f : 0f);
            // Invert the native preview's affine projection directly. Rounding to a
            // hex first makes dragging jump between tile centers.
            worldPosition = new Vector3(
                Mathf.Clamp(origin.x + (textureX - _mapGen.tile_size * 0.5f) / (InvHexWorldDx * 12f),
                    _navigationBounds.xMin, _navigationBounds.xMax),
                0f,
                Mathf.Clamp(origin.z + (textureY - originY) * (HexWorldDy / 14f),
                    _navigationBounds.yMin, _navigationBounds.yMax));
            return IsFinite(worldPosition);
        }

        internal bool TryWorldToLocal(Vector3 worldPosition, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (!Ready || !IsFinite(worldPosition) || _mapGen == null || _terrainImage == null || _terrainImage.texture == null)
            {
                return false;
            }

            RectTransform imageRect = _terrainImage.rectTransform;
            if (imageRect.rect.width <= 0f || imageRect.rect.height <= 0f)
            {
                return false;
            }

            TerrainData terrain = _battle!.terrain;
            Vector3 delta = worldPosition - GetHexWorld(terrain.pos_min);
            int stagger = IsStaggered(Inctor2.Zero, terrain.half_size.x % 2 == 0) ? 7 : 0;
            float textureX = _mapGen.tile_size * 0.5f + delta.x * InvHexWorldDx * 12f;
            float textureY = stagger + _mapGen.tile_size * 0.5f
                + delta.z * (14f / HexWorldDy);
            float u = textureX / _terrainImage.texture.width;
            float v = textureY / _terrainImage.texture.height;
            Vector2 imagePoint = new Vector2(
                (u - 0.5f) * imageRect.rect.width,
                (v - 0.5f) * imageRect.rect.height);
            localPoint = ContentRect.InverseTransformPoint(imageRect.TransformPoint(imagePoint));
            return true;
        }

        internal void DisposeLayers()
        {
            if (_unitImage != null)
            {
                _unitImage.texture = null;
            }
            if (_fogImage != null)
            {
                _fogImage.texture = null;
            }
            if (_terrainImage != null)
            {
                // MiniMapGen has no public terrain disposer. Clearing the RawImage first and
                // destroying its current texture is safe: RenderTerrain checks the retained
                // private reference with Unity null semantics before replacing it next Bind.
                Texture2D? terrainTexture = _terrainImage.texture as Texture2D;
                _terrainImage.texture = null;
                if (terrainTexture != null)
                {
                    UnityEngine.Object.Destroy(terrainTexture);
                }
            }

            DestroyTexture(ref _unitTexture);
            DestroyTexture(ref _fogTexture);
            if (_mapGen != null)
            {
                // The empty snapshot texture belongs to MiniMapGen, not to this component.
                _mapGen.ClearUnitOverlay();
            }

            _fogPixels = null;
            _terrainMaskAlpha = null;
            _lastContainerSize = Vector2.zero;
            _hasNavigationBounds = false;
            _battle = null;
            _mapDirty = true;
        }

        private void Awake()
        {
            EnsureHierarchy();
        }

        private void OnDestroy()
        {
            DisposeLayers();
        }

        private void EnsureHierarchy()
        {
            if (_contentRect != null)
            {
                return;
            }

            _contentRect = CreateRect("ContentRect", transform);
            _contentRect.anchorMin = Vector2.zero;
            _contentRect.anchorMax = Vector2.one;
            _contentRect.offsetMin = Vector2.zero;
            _contentRect.offsetMax = Vector2.zero;
            _contentRect.pivot = new Vector2(0.5f, 0.5f);

            _terrainImage = CreateLayer("Terrain", _contentRect);
            _fogImage = CreateLayer("Fow", _contentRect);
            _unitImage = CreateLayer("Units", _contentRect);
            _mapGen = _contentRect.gameObject.AddComponent<MiniMapGen>();
            _mapGen.raw_image = _terrainImage;
            _mapGen.raw_image_units = _unitImage;
            _mapGen.tile_size = 16;
            _mapGen.tile_no_gap = true;
        }

        private void RebuildMap()
        {
            _mapDirty = false;
            if (_battle == null || _mapGen == null || _terrainImage == null)
            {
                return;
            }

            TerrainData terrain = _battle.terrain;
            RebuildNavigationBounds(terrain);
            _mapGen.RenderTerrain(terrain);
            // ApplyTexture is the native aspect-fit path. Giving it an empty snapshot also
            // gives the separate live-unit RawImage exactly the same dimensions and padding.
            _mapGen.RenderUnitOverlayFromTurnSnap(terrain, new List<UnitTurnState>());
            _mapGen.ApplyTexture();
            _unitImage!.gameObject.SetActive(true);
            _mapPadding = Mathf.Max(
                Mathf.Max(0, 24 - terrain.size.x) / 24f,
                Mathf.Max(0, 24 - terrain.size.y) / 24f) * 0.35f;

            EnsureFogBuffer();
            LayoutLayers();
        }

        private void RebuildUnitsAndFog()
        {
            if (!Ready || _battle == null || _unitImage == null || _fogImage == null)
            {
                return;
            }

            bool noFow = _battle.fow_maps != null && _battle.fow_maps.IsNoFOW();
            FOWMap? fowMap = !noFow && _battle.fow_maps != null ? GetDisplayFow() : null;
            Texture2D? previousTexture = _unitTexture;
            _unitTexture = _unitRenderer.RenderUnitOverlayTiled(
                _battle.terrain,
                _battle.terrain.half_size,
                noFow || fowMap != null ? _battle.all_unit.units_alive : new List<UnitData>(),
                noFow ? null : fowMap);
            _unitTexture.filterMode = FilterMode.Point;
            _unitTexture.wrapMode = TextureWrapMode.Clamp;
            _unitImage.gameObject.SetActive(true);
            _unitImage.texture = _unitTexture;
            if (previousTexture != null)
            {
                UnityEngine.Object.Destroy(previousTexture);
            }

            UpdateFog(noFow, fowMap);
            LayoutLayers();
        }

        private void EnsureFogBuffer()
        {
            if (_terrainImage == null || _terrainImage.texture == null)
            {
                return;
            }

            Texture2D? terrainTexture = _terrainImage.texture as Texture2D;
            if (terrainTexture == null)
            {
                return;
            }

            Color[] terrainPixels = terrainTexture.GetPixels();
            _terrainMaskAlpha = new float[terrainPixels.Length];
            for (int i = 0; i < terrainPixels.Length; i++)
            {
                _terrainMaskAlpha[i] = terrainPixels[i].a;
            }

            if (_fogTexture == null || _fogTexture.width != terrainTexture.width || _fogTexture.height != terrainTexture.height)
            {
                DestroyTexture(ref _fogTexture);
                _fogTexture = new Texture2D(terrainTexture.width, terrainTexture.height, TextureFormat.RGBA32, false, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _fogPixels = new Color[terrainPixels.Length];
            }
            if (_fogImage != null)
            {
                _fogImage.texture = _fogTexture;
            }
        }

        private void UpdateFog(bool noFow, FOWMap? fowMap)
        {
            if (_battle == null || _fogTexture == null || _fogPixels == null || _terrainMaskAlpha == null
                || _fogPixels.Length != _terrainMaskAlpha.Length)
            {
                return;
            }

            Array.Clear(_fogPixels, 0, _fogPixels.Length);
            if (!noFow && fowMap == null)
            {
                // A missing FOW view must not reveal undetected terrain or units.
                for (int i = 0; i < _fogPixels.Length; i++)
                {
                    _fogPixels[i] = new Color(DarkFog.r, DarkFog.g, DarkFog.b, DarkFog.a * _terrainMaskAlpha[i]);
                }
            }
            else if (!noFow)
            {
                TerrainData terrain = _battle.terrain;
                // Use the terrain renderer's order and hex footprint, including clear
                // SEEN tiles. Rectangular blits otherwise darken adjacent visible hexes.
                foreach (GameTileData tile in terrain.dic_map.Values)
                {
                    Inctor2 position = tile.pos;
                    if (!terrain.InGameBound(position))
                    {
                        continue;
                    }

                    FOWState state = fowMap!.map.TryGetValue(position, out var fowTile)
                        ? fowTile.state : FOWState.DARK;
                    Color fog = state == FOWState.SEEN ? Color.clear
                        : state == FOWState.DETECTED ? DetectedFog : DarkFog;
                    Inctor2 relative = position - terrain.pos_min;
                    int tileX = relative.x * 12;
                    int tileY = relative.y * 14 + (IsStaggered(relative, terrain.half_size.x % 2 == 0) ? 7 : 0);
                    int maxX = Math.Min(tileX + _mapGen!.tile_size, _fogTexture.width);
                    int maxY = Math.Min(tileY + _mapGen.tile_size, _fogTexture.height);
                    for (int y = Math.Max(0, tileY); y < maxY; y++)
                    {
                        int row = y * _fogTexture.width;
                        for (int x = Math.Max(0, tileX); x < maxX; x++)
                        {
                            // Matches MiniMapRenderer.GenerateHexTile(tile_no_gap: true).
                            float dx = Mathf.Abs(x - tileX - _mapGen.tile_size * 0.5f);
                            float dy = Mathf.Abs(y - tileY - _mapGen.tile_size * 0.5f);
                            float radius = _mapGen.tile_size * 0.52f;
                            if (dy > radius * 1.7320508f * 0.5f || dx > radius
                                || dx + dy / 1.7320508f > radius) continue;
                            int index = row + x;
                            float alpha = fog.a * _terrainMaskAlpha[index];
                            _fogPixels[index] = new Color(fog.r, fog.g, fog.b, alpha);
                        }
                    }
                }
            }

            // One upload per dirty refresh, rather than per-tile/per-pixel texture writes.
            _fogTexture.SetPixels(_fogPixels);
            _fogTexture.Apply(false, false);
        }

        private void RebuildNavigationBounds(TerrainData terrain)
        {
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            _hasNavigationBounds = false;
            foreach (GameTileData tile in terrain.dic_map.Values)
            {
                if (!terrain.InGameBound(tile.pos)) continue;
                Vector3 world = GetHexWorld(tile.pos);
                var point = new Vector2(world.x, world.z);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
                _hasNavigationBounds = true;
            }
            if (_hasNavigationBounds) _navigationBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void LayoutLayers()
        {
            if (!Ready || _terrainImage == null)
            {
                return;
            }

            DataUtils.SizeToParent(_terrainImage, _mapPadding);
            RectTransform terrainRect = _terrainImage.rectTransform;
            Vector2 size = terrainRect.sizeDelta;
            if (_fogImage != null)
            {
                _fogImage.rectTransform.sizeDelta = size;
                _fogImage.rectTransform.anchoredPosition = terrainRect.anchoredPosition;
            }
            if (_unitImage != null)
            {
                _unitImage.rectTransform.sizeDelta = size;
                _unitImage.rectTransform.anchoredPosition = terrainRect.anchoredPosition;
            }
            _lastContainerSize = ContentRect.rect.size;
        }

        private static bool IsFinite(Vector2 value)
        {
            return IsFinite(value.x) && IsFinite(value.y);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsStaggered(Inctor2 relative, bool halfEven)
        {
            return (!halfEven && relative.x % 2 == 0) || (halfEven && relative.x % 2 != 0);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RawImage CreateLayer(string name, RectTransform parent)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private static void DestroyTexture(ref Texture2D? texture)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
            }
        }
    }
}
