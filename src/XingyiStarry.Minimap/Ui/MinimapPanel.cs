using ANNW;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XingyiStarry.Minimap.Game;

namespace XingyiStarry.Minimap.Ui;

internal sealed class MinimapPanel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float PanelWidth = 480f;
    private const float TitleHeight = 26f;
    private const float ScreenMargin = 10f;
    private const float BodyPadding = 6f;

    private GS_Battle battle = null!;
    private BattleEventBus? eventBus;
    private RectTransform rootRect = null!;
    private RectTransform? parentRect;
    private RectTransform titleRect = null!;
    private RectTransform bodyRect = null!;
    private RectTransform mapRect = null!;
    private TextMeshProUGUI toggleLabel = null!;
    private MinimapMapView mapView = null!;
    private MinimapViewportGraphic viewport = null!;
    private bool collapsed;
    private bool disposed;
    private bool pointerInside;

    internal bool PointerOver { get; private set; }

    internal static MinimapPanel? Create(Transform parent, GS_Battle battle)
    {
        if (parent == null || battle == null) return null;
        var rect = MinimapUiKit.Rect("XingyiStarryMinimap_Panel", parent);
        var panel = rect.gameObject.AddComponent<MinimapPanel>();
        return panel.Initialize(battle) ? panel : null;
    }

    internal void Tick(float deltaTime)
    {
        _ = deltaTime;
        if (disposed || mapView == null) return;
        if (!ShouldShow())
        {
            PointerOver = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
            return;
        }
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        LayoutPanel();
        ClampToParent();
        UpdatePointerOver();
        if (collapsed) return;

        mapView.Tick();
        viewport.Refresh();
        ClampToParent();
    }

    internal void DisposePanel()
    {
        if (disposed) return;
        Cleanup();
        if (this != null && gameObject != null) Destroy(gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        PointerOver = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        PointerOver = false;
    }

    private bool Initialize(GS_Battle value)
    {
        battle = value;
        rootRect = (RectTransform)transform;
        parentRect = rootRect.parent as RectTransform;
        rootRect.anchorMin = Vector2.one;
        rootRect.anchorMax = Vector2.one;
        rootRect.pivot = Vector2.one;
        rootRect.anchoredPosition = new Vector2(-ScreenMargin, -ScreenMargin);
        rootRect.localScale = Vector3.one;
        var background = MinimapUiKit.Panel(rootRect, new Color(0.1f, 0.075f, 0.05f, 0.96f));
        background.raycastTarget = true;

        titleRect = MinimapUiKit.Rect("TitleBar", rootRect);
        SetTopAnchored(titleRect, TitleHeight, 0f);
        var titleBackground = MinimapUiKit.Panel(titleRect, new Color(0.2f, 0.135f, 0.075f, 0.98f));
        titleBackground.raycastTarget = true;

        var titleText = MinimapUiKit.Text(titleRect, "Title", "${ui_minimap}", 15f, TextAlignmentOptions.MidlineLeft);
        titleText.rectTransform.offsetMin = new Vector2(8f, 0f);
        titleText.rectTransform.offsetMax = new Vector2(-32f, 0f);

        var toggleRect = MinimapUiKit.Rect("FoldIcon", titleRect);
        toggleRect.anchorMin = Vector2.one;
        toggleRect.anchorMax = Vector2.one;
        toggleRect.pivot = Vector2.one;
        toggleRect.sizeDelta = new Vector2(22f, 22f);
        toggleRect.anchoredPosition = new Vector2(-2f, -2f);
        var toggleBackground = MinimapUiKit.Panel(toggleRect, new Color(0.45f, 0.25f, 0.1f, 0.95f));
        // Route both title and icon gestures to the same title-bar handler.
        toggleBackground.raycastTarget = false;
        toggleLabel = MinimapUiKit.Text(toggleRect, "Glyph", "−", 18f, TextAlignmentOptions.Center, false);
        toggleLabel.raycastTarget = false;

        var titleInput = titleRect.gameObject.AddComponent<TitleInput>();
        titleInput.Owner = this;
        titleInput.FoldRect = toggleRect;

        bodyRect = MinimapUiKit.Rect("Body", rootRect);
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 0f);
        bodyRect.pivot = new Vector2(0.5f, 0f);
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = new Vector2(0f, PanelWidth);
        var bodyBackground = MinimapUiKit.Panel(bodyRect, new Color(0.075f, 0.065f, 0.05f, 0.98f));
        bodyBackground.raycastTarget = true;

        mapRect = MinimapUiKit.Rect("Map", bodyRect);
        mapRect.anchorMin = new Vector2(0.5f, 0.5f);
        mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.anchoredPosition = Vector2.zero;
        var mapBackground = MinimapUiKit.Panel(mapRect, new Color(0.025f, 0.03f, 0.025f, 1f));
        mapBackground.raycastTarget = true;
        var clickTarget = mapRect.gameObject.AddComponent<MapClickInput>();
        clickTarget.Owner = this;

        mapView = mapRect.gameObject.AddComponent<MinimapMapView>();
        mapView.Bind(battle);
        if (!mapView.Ready || mapView.ContentRect == null)
        {
            DisposePanel();
            return false;
        }

        var viewportRect = MinimapUiKit.Rect("CameraViewport", mapView.ContentRect);
        MinimapUiKit.Stretch(viewportRect);
        viewport = viewportRect.gameObject.AddComponent<MinimapViewportGraphic>();
        viewport.Bind(mapView);

        LayoutPanel();
        SubscribeEvents();
        Canvas.ForceUpdateCanvases();
        mapView.MarkMapDirty();
        mapView.MarkUnitsDirty();
        mapView.Tick();
        viewport.Refresh();
        return true;
    }

    private void LayoutPanel()
    {
        var bodyHeight = 0f;
        if (!collapsed)
        {
            bodyHeight = CalculateMapSize(out var mapSize) + BodyPadding * 2f;
            if (mapRect.sizeDelta != mapSize) mapRect.sizeDelta = mapSize;
        }

        var rootSize = new Vector2(PanelWidth, TitleHeight + bodyHeight);
        if (rootRect.sizeDelta != rootSize) rootRect.sizeDelta = rootSize;
        if (bodyRect.gameObject.activeSelf == collapsed) bodyRect.gameObject.SetActive(!collapsed);
        if (!collapsed)
        {
            var bodySize = new Vector2(0f, bodyHeight);
            if (bodyRect.sizeDelta != bodySize) bodyRect.sizeDelta = bodySize;
        }
        var glyph = collapsed ? "+" : "−";
        if (toggleLabel.text != glyph) toggleLabel.text = glyph;
    }

    private float CalculateMapSize(out Vector2 mapSize)
    {
        var width = PanelWidth - BodyPadding * 2f;
        var aspect = 1f;
        if (battle.terrain != null && battle.terrain.size.x > 0 && battle.terrain.size.y > 0)
        {
            var textureWidth = battle.terrain.size.x * 12f + 4f;
            var textureHeight = battle.terrain.size.y * 14f + 9f;
            aspect = textureHeight / textureWidth;
        }
        var height = width * aspect;
        var availableHeight = parentRect == null
            ? Screen.height - (ScreenMargin * 2f + TitleHeight + BodyPadding * 2f)
            : parentRect.rect.height - (ScreenMargin * 2f + TitleHeight + BodyPadding * 2f);
        availableHeight = Mathf.Max(1f, availableHeight);
        if (height > availableHeight)
        {
            height = availableHeight;
            width = height / aspect;
        }
        mapSize = new Vector2(width, height);
        return height;
    }

    private void ClampToParent()
    {
        if (parentRect == null) return;
        var parentBounds = parentRect.rect;
        var size = rootRect.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        var position = rootRect.anchoredPosition;

        var minX = parentBounds.xMin + ScreenMargin - parentBounds.xMax + size.x;
        var maxX = -ScreenMargin;
        position.x = ClampAxis(position.x, minX, maxX,
            parentBounds.center.x - parentBounds.xMax + size.x * 0.5f);

        var minY = parentBounds.yMin + ScreenMargin - parentBounds.yMax + size.y;
        var maxY = -ScreenMargin;
        position.y = ClampAxis(position.y, minY, maxY,
            parentBounds.center.y - parentBounds.yMax + size.y * 0.5f);
        rootRect.anchoredPosition = position;
    }

    private static float ClampAxis(float value, float min, float max, float center)
    {
        return min > max ? center : Mathf.Clamp(value, min, max);
    }

    private void UpdatePointerOver()
    {
        // UGUI enter/exit works for both overlay and camera canvases without
        // polling legacy input or double-handling child raycast targets.
        PointerOver = pointerInside;
    }

    private bool ShouldShow()
    {
        if (!ReferenceEquals(GS_Battle.self, battle) || battle.is_movie_mode) return false;
        var game = SingletonMono<SS_ANNW_Game>.self;
        if (game == null || game.ui == null || game.cam_control == null || !game.cam_control.isActiveAndEnabled) return false;
        if (game.cam_free != null && game.cam_free.isActiveAndEnabled) return false;
        return true;
    }

    private bool MayInteract()
    {
        if (!ShouldShow() || !battle.game_running || battle.game_pre_ended) return false;
        var game = SingletonMono<SS_ANNW_Game>.self;
        if (game.game_pre_ended) return false;
        if (game.ui.pop_mission_end != null && game.ui.pop_mission_end.gameObject.activeSelf) return false;
        if (game.ui.level_summary != null && game.ui.level_summary.gameObject.activeSelf) return false;
        return Singleton<StackableUIManager>.self == null || !Singleton<StackableUIManager>.self.HasActiveUI;
    }

    private void ToggleCollapsed()
    {
        if (disposed || !MayInteract()) return;
        collapsed = !collapsed;
        LayoutPanel();
        ClampToParent();
        if (collapsed)
        {
            viewport.Clear();
            return;
        }
        mapView.MarkMapDirty();
        mapView.MarkUnitsDirty();
        mapView.Tick();
        viewport.Refresh();
    }

    private void MovePanelFromDrag(Vector2 startScreen, Vector2 currentScreen, Camera? eventCamera, Vector2 initialPosition)
    {
        if (parentRect == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, startScreen, eventCamera, out var startLocal) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, currentScreen, eventCamera, out var currentLocal)) return;
        rootRect.anchoredPosition = initialPosition + currentLocal - startLocal;
        ClampToParent();
    }

    private void ClickMap(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || collapsed || !MayInteract() || !mapView.Ready) return;
        var game = SingletonMono<SS_ANNW_Game>.self;
        if (game == null) return;
        if (!mapView.TryScreenToWorld(eventData.position, eventData.pressEventCamera, out var world)) return;
        MinimapCamera.LookAt(game, world);
        viewport.Refresh();
    }

    private void SubscribeEvents()
    {
        eventBus = BattleEventBus.self;
        if (eventBus == null) return;
        eventBus.OnUnitCreated += OnUnitCreated;
        eventBus.OnUnitPSEnter += OnUnitCreated;
        eventBus.OnUnitRemoved += OnUnitChanged;
        eventBus.OnUnitDied += OnUnitDied;
        eventBus.OnUnitMoved += OnUnitMoved;
        eventBus.OnEditorUnitMove += OnUnitMoved;
        eventBus.OnUnitCaptured += OnUnitChanged;
        eventBus.OnUnitProduced += OnUnitChanged;
        eventBus.OnUnitBuildCompleted += OnUnitChanged;
        eventBus.OnFOWChanged += OnFowChanged;
        eventBus.OnFOWDirty += OnFowChanged;
        eventBus.OnMapChanged += OnMapChanged;
        eventBus.OnMapSizeChanged += OnMapChanged;
        eventBus.OnBattlefieldChanged += OnMapChanged;
        eventBus.OnTerrainRegionChanged += OnTerrainRegionChanged;
        eventBus.OnTerrainThemeChange += OnTerrainThemeChanged;
        eventBus.OnWorldInit += OnMapChanged;
        eventBus.OnOptionChanged += OnOptionChanged;
        eventBus.OnPlayerTurnStarted += OnPlayerTurnStarted;
        eventBus.OnPlayerDefeat += OnPlayerDefeatChanged;
        eventBus.OnUndoMove += OnUnitsOnlyChanged;
        eventBus.OnActionExecuted += OnActionExecuted;
    }

    private void UnsubscribeEvents()
    {
        if (eventBus == null) return;
        eventBus.OnUnitCreated -= OnUnitCreated;
        eventBus.OnUnitPSEnter -= OnUnitCreated;
        eventBus.OnUnitRemoved -= OnUnitChanged;
        eventBus.OnUnitDied -= OnUnitDied;
        eventBus.OnUnitMoved -= OnUnitMoved;
        eventBus.OnEditorUnitMove -= OnUnitMoved;
        eventBus.OnUnitCaptured -= OnUnitChanged;
        eventBus.OnUnitProduced -= OnUnitChanged;
        eventBus.OnUnitBuildCompleted -= OnUnitChanged;
        eventBus.OnFOWChanged -= OnFowChanged;
        eventBus.OnFOWDirty -= OnFowChanged;
        eventBus.OnMapChanged -= OnMapChanged;
        eventBus.OnMapSizeChanged -= OnMapChanged;
        eventBus.OnBattlefieldChanged -= OnMapChanged;
        eventBus.OnTerrainRegionChanged -= OnTerrainRegionChanged;
        eventBus.OnTerrainThemeChange -= OnTerrainThemeChanged;
        eventBus.OnWorldInit -= OnMapChanged;
        eventBus.OnOptionChanged -= OnOptionChanged;
        eventBus.OnPlayerTurnStarted -= OnPlayerTurnStarted;
        eventBus.OnPlayerDefeat -= OnPlayerDefeatChanged;
        eventBus.OnUndoMove -= OnUnitsOnlyChanged;
        eventBus.OnActionExecuted -= OnActionExecuted;
        eventBus = null;
    }

    private void MarkUnitsDirty()
    {
        if (!collapsed && mapView != null) mapView.MarkUnitsDirty();
    }

    private void MarkMapDirty()
    {
        if (!collapsed && mapView != null) mapView.MarkMapDirty();
    }

    private void OnUnitCreated(UnitData unit, CREATE_REASON reason) => MarkUnitsDirty();
    private void OnUnitChanged(UnitData unit) => MarkUnitsDirty();
    private void OnUnitDied(UnitData victim, DieReason reason, UnitData killer) => MarkUnitsDirty();
    private void OnUnitMoved(UnitData unit, Inctor2 from, Inctor2 to) => MarkUnitsDirty();
    private void OnUnitsOnlyChanged() => MarkUnitsDirty();
    private void OnFowChanged() => MarkUnitsDirty();
    private void OnMapChanged() => MarkMapDirty();
    private void OnTerrainRegionChanged(Inctor2 region) => MarkMapDirty();
    private void OnTerrainThemeChanged() => MarkMapDirty();
    private void OnOptionChanged() => MarkUnitsDirty();
    private void OnPlayerTurnStarted(Player player, int turn) => MarkUnitsDirty();
    private void OnPlayerDefeatChanged(Player player) => MarkUnitsDirty();
    private void OnActionExecuted(UnitData unit, ActionCate action, GameTileData target) => MarkUnitsDirty();

    private void Cleanup()
    {
        UnsubscribeEvents();
        pointerInside = false;
        PointerOver = false;
        disposed = true;
        if (viewport != null) viewport.Clear();
        if (mapView != null) mapView.DisposeLayers();
    }

    private void OnDestroy()
    {
        if (!disposed) Cleanup();
    }

    private void OnDisable()
    {
        pointerInside = false;
        PointerOver = false;
    }

    private static void SetTopAnchored(RectTransform rect, float height, float top)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, -top - height);
        rect.offsetMax = new Vector2(0f, -top);
    }

    private sealed class TitleInput : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        internal MinimapPanel Owner { get; set; } = null!;
        internal RectTransform FoldRect { get; set; } = null!;
        private bool pressing;
        private bool dragged;
        private bool pressedFold;
        private int pointerId;
        private Vector2 startScreen;
        private Vector2 initialPosition;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !Owner.MayInteract()) return;
            pressing = true;
            dragged = false;
            pointerId = eventData.pointerId;
            startScreen = eventData.position;
            initialPosition = Owner.rootRect.anchoredPosition;
            pressedFold = RectTransformUtility.RectangleContainsScreenPoint(
                FoldRect, eventData.position, eventData.pressEventCamera);
        }

        public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (!pressing || eventData.pointerId != pointerId) return;
            UpdateDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressing || eventData.pointerId != pointerId || eventData.button != PointerEventData.InputButton.Left) return;
            UpdateDrag(eventData);
            var wasDragged = dragged;
            pressing = false;
            dragged = false;
            var overFold = RectTransformUtility.RectangleContainsScreenPoint(
                FoldRect, eventData.position, eventData.pressEventCamera);
            if (!wasDragged && pressedFold && overFold) Owner.ToggleCollapsed();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == pointerId) ResetGesture();
        }

        private void UpdateDrag(PointerEventData eventData)
        {
            if (!Owner.MayInteract()) return;
            var eventSystem = EventSystem.current;
            var threshold = eventSystem == null ? 6f : eventSystem.pixelDragThreshold;
            if (!dragged) dragged = (eventData.position - startScreen).magnitude > threshold;
            if (dragged) Owner.MovePanelFromDrag(startScreen, eventData.position, eventData.pressEventCamera, initialPosition);
        }

        private void ResetGesture()
        {
            pressing = false;
            dragged = false;
            pressedFold = false;
        }

        private void OnDisable() => ResetGesture();
    }

    private sealed class MapClickInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler
    {
        internal MinimapPanel Owner { get; set; } = null!;
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData) => Owner.ClickMap(eventData);
        public void OnDrag(PointerEventData eventData) => Owner.ClickMap(eventData);
    }
}
