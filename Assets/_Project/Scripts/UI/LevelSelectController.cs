using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WordWars
{
    /// <summary>
    /// 选关场景（用户 2026-11-28 改版）：
    ///   0) **世界地图**（仿 PvZ2 章岛横滑）：5 张章卡片横向排开、**可拖拽滚动 / 吸附居中**，
    ///      左右的章露在两边（缩小+压暗）；锁住的章盖「锁」字；点当前居中的章 → 进章节路径。
    ///   1) **章节路径**：本章 5 关沿一条折线路排开（圆节点 + 连线），关末放宝箱（★5/5 可领）；
    ///      「从头开始 / 继续存档」两钮；节点位置由 NodePos(i) 生成——以后加**支线**只需在这里加分支节点。
    /// 困难模式关解锁跟简单进度（maxLevelUnlocked）；宝箱按模式各算各的。
    /// </summary>
    public class LevelSelectController : MenuSceneBase
    {
        private static readonly Color Ink = HexUtil.ToColor("#26231F");
        private static readonly Color Vermilion = HexUtil.ToColor("#B83A2E");
        private static readonly Color BlueInk = HexUtil.ToColor("#2B4C7E");
        private static readonly Color Gold = HexUtil.ToColor("#A67C1B");
        private static readonly Color Dim = new Color(0.62f, 0.60f, 0.56f, 0.9f);
        private static readonly Color LockedBg = new Color(0.80f, 0.77f, 0.70f, 0.7f);
        private static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f, 0.97f);
        private static readonly Color PaperDim = new Color(0.86f, 0.83f, 0.76f, 0.85f);
        // 程序化宝箱配色（没有美术素材时用）
        private static readonly Color ChestOutline = new Color(0.12f, 0.10f, 0.08f, 0.55f);
        private static readonly Color ChestLid = HexUtil.ToColor("#6B4F35");
        private static readonly Color ChestBody = HexUtil.ToColor("#8A6A45");
        private static readonly Color ChestLock = HexUtil.ToColor("#D9A43B");

        private const int ChapterCount = 5;
        private const float ChapterSpacing = 6.4f;   // 章卡片间距（= 一格滚动的世界单位）
        private const int LevelsPerChapter = 5;

        private SaveData save;
        [SerializeField] private ShopConfig shopConfig; // 宝箱金额（BuildMenuScene 自动注入）
        [Tooltip("宝箱图标（空 = 程序化画一个占位箱子）；有图直接拖进来即可替换")]
        [SerializeField] private Sprite chestIcon;
        [Tooltip("章节表（地图/路径页显示章名，如「水泽卷」）；空 = 回退「第 N 章」")]
        [SerializeField] private ChapterConfig[] chapters;

        private bool hardMode;
        private int openChapter; // 0 = 世界地图；1-5 = 章节路径
        private Transform root;
        private float rootScale = 1f;
        private readonly List<GameObject> view = new List<GameObject>();
        private GameObject jumpConfirm; // 中途硬闯确认框（P，用户 2026-10-26）

        // —— 世界地图滚动（用户 2026-11-28）——
        private class MapCard
        {
            public int chapter;
            public Transform holder;
            public GameObject focusFrame; // 居中的朱框（只有当前章显）
        }
        private readonly List<MapCard> mapCards = new List<MapCard>();
        private float mapScroll = 1f;   // 当前居中位置（连续值 1..5）
        private int mapFocus = 1;       // 吸附目标（整数章）
        private bool mapDragging;
        private bool mapDragMoved;
        private Vector3 mapPressScreen;
        private float mapPressScroll;

        private static Sprite softCircle; // 程序化圆（关节点/圆盘），1 世界单位直径

        private void Start()
        {
            EnsureScene();
            save = SaveSystem.Load();
            hardMode = save != null && save.lastMode == 1;
            root = new GameObject("LevelSelectRoot").transform;
            root.SetParent(transform, false);
            mapFocus = Mathf.Clamp(ChapterOfSavedLevel(), 1, ChapterCount);
            mapScroll = mapFocus;
            Rebuild();
        }

        private void Add(GameObject go) { if (go != null) view.Add(go); }

        private void Clear()
        {
            foreach (var go in view) if (go != null) Destroy(go);
            view.Clear();
            mapCards.Clear();
        }

        private void Rebuild()
        {
            Clear();
            ClearJumpConfirm();
            rootScale = ScreenFit();
            root.localScale = Vector3.one * rootScale;

            // 返回（左上）：章节路径 = 回地图；地图 = 回主界面
            Add(Button(root, "Back", new Vector3(-7.4f, 4.25f, -1.7f), new Vector2(2.0f, 0.9f),
                openChapter == 0 ? "主界面" : "返回地图", Ink, OnBack, out _, 6.5f));

            // 模式切换（右上）
            Add(Button(root, "Mode", new Vector3(6.6f, 4.25f, -1.7f), new Vector2(3.0f, 1.0f),
                hardMode ? "困难模式" : "简单模式", hardMode ? Vermilion : BlueInk, ToggleMode, out _, 7.5f));

            if (openChapter == 0) BuildWorldMap();
            else BuildChapterPath(openChapter);
        }

        // ============ 世界地图（横滑章岛） ============

        private void BuildWorldMap()
        {
            Add(Label(root, "选 关", new Vector3(0f, 4.25f, -1.7f), 16f, Ink,
                TextAlignmentOptions.Center, 8f).gameObject);

            for (int c = 1; c <= ChapterCount; c++)
                mapCards.Add(BuildMapCard(c));

            ApplyMapLayout();

            // 底部：两行模式说明（用户 2026-11-28：提示行「拖拽/点两侧…」去掉了）

            // 左右箭头（鼠标/键盘党不拖也能翻）——只有三角，没有纸底方框（用户 2026-11-28）
            if (mapFocus > 1) ArrowButton("Prev", new Vector3(-8.35f, 0.6f, -1.7f), false, () => FocusChapter(mapFocus - 1));
            if (mapFocus < ChapterCount) ArrowButton("Next", new Vector3(8.35f, 0.6f, -1.7f), true, () => FocusChapter(mapFocus + 1));

            AddModeNotes();
        }

        /// <summary>侧边翻章箭头：裸三角（无纸底）+ 透明判定区（旋转 180° 朝左）。</summary>
        private void ArrowButton(string name, Vector3 pos, bool right, System.Action onClick)
        {
            var holder = new GameObject(name + "Holder");
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = pos;

            // 判定区：隐形（只挂 collider，不画底），比三角大一圈便于点/触
            var hit = new GameObject(name, typeof(BoxCollider2D));
            hit.transform.SetParent(holder.transform, false);
            hit.transform.localScale = new Vector3(1.20f, 1.90f, 1f);
            hit.GetComponent<BoxCollider2D>().size = Vector2.one * 1.02f;
            hit.AddComponent<WorldButton>().Init(onClick, null);

            var tri = new GameObject("Arrow", typeof(SpriteRenderer));
            tri.transform.SetParent(holder.transform, false);
            tri.transform.localPosition = new Vector3(0f, 0f, -0.15f);
            tri.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            tri.transform.localRotation = Quaternion.Euler(0f, 0f, right ? 0f : 180f);
            var tsr = tri.GetComponent<SpriteRenderer>();
            tsr.sprite = ArrowSprite();
            tsr.color = Ink;
            Add(holder);
        }

        private MapCard BuildMapCard(int c)
        {
            int first = (c - 1) * LevelsPerChapter + 1;
            int last = c * LevelsPerChapter;
            bool unlocked = IsLevelUnlocked(first);
            int stars = ChapterStars(c);

            var card = new MapCard { chapter = c };
            var holder = new GameObject("Chapter" + c);
            holder.transform.SetParent(root, false);
            card.holder = holder.transform;
            Add(holder); // ← 整卡登记（Clear 时连子物体一起销毁；否则每次 Rebuild 都会叠一层旧卡）

            // 聚焦朱框（垫底、比纸大一圈）
            var frameGo = new GameObject("FocusFrame", typeof(SpriteRenderer));
            frameGo.transform.SetParent(holder.transform, false);
            frameGo.transform.localPosition = new Vector3(0f, 0.05f, 0.08f);
            frameGo.transform.localScale = new Vector3(4.72f, 5.18f, 1f);
            var fsr = frameGo.GetComponent<SpriteRenderer>();
            fsr.sprite = whiteSprite;
            fsr.color = Vermilion;
            card.focusFrame = frameGo;

            // 纸岛（一张纸卡；用户 2026-11-28：原来下面那个斜方块太丑，已去掉）
            var plate = new GameObject("Plate", typeof(SpriteRenderer));
            plate.transform.SetParent(holder.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            plate.transform.localScale = new Vector3(4.4f, 4.85f, 1f);
            var psr = plate.GetComponent<SpriteRenderer>();
            psr.sprite = whiteSprite;
            psr.color = unlocked ? Paper : PaperDim;

            // 章号 + 章名（用户 2026-11-28：地图要显示章名，如「水泽卷」）
            Add(Label(holder.transform, "第" + c + "章", new Vector3(0f, 2.05f, -0.2f), 4.0f,
                unlocked ? Dim : new Color(0.62f, 0.60f, 0.56f, 0.55f), TextAlignmentOptions.Center, 4f).gameObject);
            Add(Label(holder.transform, ShortChapterName(c), new Vector3(0f, 1.15f, -0.2f), 9.5f,
                unlocked ? Ink : Dim, TextAlignmentOptions.Center, 4.4f).gameObject);
            Add(Label(holder.transform, first + " - " + last + " 关", new Vector3(0f, 0.28f, -0.2f), 3.8f,
                unlocked ? Dim : new Color(0.62f, 0.60f, 0.56f, 0.55f), TextAlignmentOptions.Center, 4f).gameObject);

            // 锁住的章：右上角一个「锁」角标（本作全文字 UI，比画锁更贴）+ 星级位置改「未解锁」
            if (unlocked)
                Add(Label(holder.transform, "★ " + stars + " / 5", new Vector3(0f, -0.72f, -0.2f), 4.6f,
                    stars > 0 ? Gold : Dim, TextAlignmentOptions.Center, 4f).gameObject);
            else
            {
                Add(Label(holder.transform, "未解锁", new Vector3(0f, -0.72f, -0.2f), 4.0f,
                    new Color(0.55f, 0.52f, 0.48f, 0.9f), TextAlignmentOptions.Center, 4f).gameObject);
                Add(Label(holder.transform, "锁", new Vector3(1.42f, 1.95f, -0.2f), 5.2f,
                    new Color(0.35f, 0.32f, 0.28f, 0.55f), TextAlignmentOptions.Center, 2f).gameObject);
            }

            // 宝箱（满 5 星可领；地图上只作状态展示，点领在章节路径页）
            AddChest(c, holder.transform, 0f, -2.05f, 0.72f, false);

            return card;
        }

        /// <summary>每帧按 mapScroll 摆卡片：居中 1.0 倍、两侧按距离缩小/压后（形成弧形横滑的层次）。</summary>
        private void ApplyMapLayout()
        {
            for (int i = 0; i < mapCards.Count; i++)
            {
                var card = mapCards[i];
                if (card.holder == null) continue;
                float d = card.chapter - mapScroll;
                float ad = Mathf.Abs(d);
                float s = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(ad));
                card.holder.localPosition = new Vector3(d * ChapterSpacing, 0f, ad * 0.12f); // 两侧略往后
                card.holder.localScale = Vector3.one * s;
                if (card.focusFrame != null)
                {
                    bool on = card.chapter == mapFocus;
                    if (card.focusFrame.activeSelf != on) card.focusFrame.SetActive(on);
                }
            }
        }

        private void FocusChapter(int target)
        {
            mapFocus = Mathf.Clamp(target, 1, ChapterCount);
            Rebuild(); // 左右箭头会跟着重摆（数量随边界变化）
        }

        /// <summary>点击/拖拽收尾 → 进章。</summary>
        private void EnterChapter(int chapter)
        {
            if (chapter < 1 || chapter > ChapterCount) return;
            openChapter = chapter;
            SfxPlayer.Confirm();
            Rebuild();
        }

        /// <summary>指针落在哪张卡片上（0 = 没命中）。</summary>
        private int CardHit(float localX)
        {
            int best = 0;
            float bestD = 2.5f; // 半宽（略宽于视觉，指尖友好）
            for (int c = 1; c <= ChapterCount; c++)
            {
                float x = (c - mapScroll) * ChapterSpacing;
                float d = Mathf.Abs(localX - x);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        private void Update()
        {
            if (openChapter != 0 || jumpConfirm != null) return;
            if (mapCards.Count == 0) return;

            // 键盘左右（桌面调试/无鼠标兜底）
            if (Input.GetKeyDown(KeyCode.LeftArrow) && mapFocus > 1) FocusChapter(mapFocus - 1);
            if (Input.GetKeyDown(KeyCode.RightArrow) && mapFocus < ChapterCount) FocusChapter(mapFocus + 1);

            if (Input.GetMouseButtonDown(0))
            {
                mapDragging = true;
                mapDragMoved = false;
                mapPressScreen = Input.mousePosition;
                mapPressScroll = mapScroll;
            }
            else if (mapDragging && Input.GetMouseButton(0))
            {
                // 只在「卡片带」里才滚（顶部返回/模式钮、两侧箭头都不抢）
                float dx = WorldLocalX(Input.mousePosition) - WorldLocalX(mapPressScreen);
                if (Mathf.Abs(dx) > 0.10f) mapDragMoved = true;
                mapScroll = Mathf.Clamp(mapPressScroll - dx / ChapterSpacing, 1f, ChapterCount);
                ApplyMapLayout();
            }
            else if (mapDragging && !Input.GetMouseButton(0))
            {
                mapDragging = false;
                if (!mapDragMoved)
                {
                    // 点中间的章 = 进章；点两侧 = 滑到它。范围外的点击（顶栏/箭头）不参与。
                    Vector2 local = WorldLocal(Input.mousePosition);
                    if (Mathf.Abs(local.y) <= 3.15f && Mathf.Abs(local.x) <= 7.6f)
                    {
                        int hit = CardHit(local.x);
                        if (hit == mapFocus) EnterChapter(hit);
                        else if (hit > 0) FocusChapter(hit);
                    }
                }
                else
                {
                    mapFocus = Mathf.Clamp(Mathf.RoundToInt(mapScroll), 1, ChapterCount);
                    Rebuild(); // 箭头数量随边界变
                }
            }

            if (!mapDragging) // 吸附动画（指数逼近，帧率无关）
            {
                mapScroll = Mathf.Lerp(mapScroll, mapFocus, 1f - Mathf.Exp(-14f * Time.deltaTime));
                if (Mathf.Abs(mapScroll - mapFocus) < 0.002f) mapScroll = mapFocus;
                ApplyMapLayout();
            }
        }

        /// <summary>屏幕坐标 → 选关根节点的本地坐标（与卡片同坐标系；root 有 ScreenFit 缩放）。</summary>
        private Vector2 WorldLocal(Vector3 screenPos)
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            var w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            float s = Mathf.Max(0.01f, rootScale);
            return new Vector2((w.x - root.position.x) / s, (w.y - root.position.y) / s);
        }

        private float WorldLocalX(Vector3 screenPos) => WorldLocal(screenPos).x;

        // ============ 章节路径（5 关 + 宝箱） ============

        /// <summary>第 i 关节点的位置（折线）。以后做**支线**就在这里加分支坐标。
        /// 用户 2026-11-28 两次收小：±6.4 → ±5.25 → ±4.4，节点 1.75 → 1.52 → **1.24**；
        /// 同步把整条路径上移一点（节点小下来后下方留白太多）。</summary>
        private static Vector2 NodePos(int i)
        {
            float[] xs = { -4.4f, -2.3f, -0.1f, 2.1f, 4.3f };
            float[] ys = { 0.0f, -0.6f, -0.05f, -0.65f, -0.05f };
            i = Mathf.Clamp(i, 0, LevelsPerChapter - 1);
            return new Vector2(xs[i], ys[i]);
        }

        private void BuildChapterPath(int ch)
        {
            int first = (ch - 1) * LevelsPerChapter + 1;
            int last = ch * LevelsPerChapter;

            Add(Label(root, ChapterName(ch), new Vector3(0f, 3.5f, -1.7f), 11f, Ink,
                TextAlignmentOptions.Center, 12f).gameObject);
            Add(Label(root, "★ " + ChapterStars(ch) + " / 5", new Vector3(0f, 2.72f, -1.7f), 5f,
                ChapterStars(ch) > 0 ? Gold : Dim, TextAlignmentOptions.Center, 6f).gameObject);

            // 连线（先画，压在节点下面）
            for (int i = 0; i < LevelsPerChapter - 1; i++)
            {
                Vector2 a = NodePos(i), b = NodePos(i + 1);
                var mid = (a + b) * 0.5f;
                float len = (b - a).magnitude;
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                var seg = new GameObject("Seg" + i, typeof(SpriteRenderer));
                seg.transform.SetParent(root, false);
                seg.transform.localPosition = new Vector3(mid.x, mid.y, -1.70f);
                seg.transform.localScale = new Vector3(len, 0.075f, 1f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                var sr = seg.GetComponent<SpriteRenderer>();
                sr.sprite = whiteSprite;
                sr.color = new Color(BlueInk.r, BlueInk.g, BlueInk.b, 0.30f);
                Add(seg);
            }

            // 5 个关节点
            for (int i = 0; i < LevelsPerChapter; i++)
            {
                int idx = first + i;
                Vector2 p = NodePos(i);
                bool unlocked = IsLevelUnlocked(idx);
                bool cleared = IsCleared(idx);

                var holder = new GameObject("Node" + idx);
                holder.transform.SetParent(root, false);
                holder.transform.localPosition = new Vector3(p.x, p.y, -1.76f);

                // 外圈（圆盘）：朱 = 可打 / 金 = 已通关 / 灰 = 未解锁
                Circle(holder.transform, 0f, 0f, 1.24f, -0.02f,
                    cleared ? Gold : (unlocked ? Vermilion : new Color(0.62f, 0.60f, 0.56f, 0.55f)));
                // 内盘（宣纸）
                Circle(holder.transform, 0f, 0f, 0.99f, -0.04f,
                    unlocked ? Paper : new Color(0.82f, 0.79f, 0.72f, 0.9f));

                Add(Label(holder.transform, (i + 1).ToString(), new Vector3(0f, 0.02f, -0.12f), 6.2f,
                    unlocked ? Ink : Dim, TextAlignmentOptions.Center, 2f).gameObject);

                if (cleared)
                    Add(Label(holder.transform, "★", new Vector3(0.40f, 0.42f, -0.12f), 3.4f,
                        Gold, TextAlignmentOptions.Center, 1f).gameObject);
                if (!unlocked)
                    Add(Label(holder.transform, "锁", new Vector3(0f, 0.80f, -0.12f), 3.2f,
                        new Color(0.45f, 0.42f, 0.38f, 0.9f), TextAlignmentOptions.Center, 2f).gameObject);

                // 当前存档进度：头顶一个「继续」小旗（玩家一眼知道从哪开打）
                if (unlocked && !cleared && idx == SavedLevelIn(first, last))
                    Add(Label(holder.transform, "继续", new Vector3(0f, 0.80f, -0.12f), 3.0f,
                        BlueInk, TextAlignmentOptions.Center, 2f).gameObject);

                Add(holder);

                if (unlocked)
                {
                    var col = holder.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(1.25f, 1.25f);
                    int lv = idx;
                    holder.AddComponent<PanelClicker>().Init(() => StartLevel(lv, false));
                }
            }

            // 章末宝箱（挂在第 5 关右侧）
            Vector2 tail = NodePos(LevelsPerChapter - 1);
            AddChest(ch, root, tail.x + 1.65f, tail.y + 0.10f, 0.82f);

            Add(Button(root, "First", new Vector3(-2.9f, -2.95f, -1.7f), new Vector2(4.2f, 1.1f),
                "从头开始", Ink, () => StartLevel(first, false), out _, 8f));
            Add(Button(root, "Continue", new Vector3(2.9f, -2.95f, -1.7f), new Vector2(4.2f, 1.1f),
                "继续存档", Ink, () => StartLevel(SavedLevelIn(first, last), true), out _, 7.5f));

            AddModeNotes();
        }

        /// <summary>圆盘（程序生成软圆，1 世界单位直径 × scale）。</summary>
        private void Circle(Transform parent, float x, float y, float diameter, float z, Color c)
        {
            var go = new GameObject("Disc", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(diameter, diameter, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = SoftCircle();
            sr.color = c;
        }

        private static Sprite SoftCircle()
        {
            if (softCircle != null) return softCircle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "SoftCircle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - r) / (2f / n)); // 1px 软边
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            softCircle = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
            softCircle.name = "SoftCircle";
            return softCircle;
        }

        // ============ 章名 ============

        /// <summary>整章名（路径页标题）：章节资产 title → 内置表 → 「第 N 章」。
        /// 内置表只为「场景还没注入 chapters」时也能显示真章名（重建场景后以资产为准）。</summary>
        private static readonly string[] FallbackChapterNames =
        {
            "第一章 · 草原", "第二章 · 水泽", "第三章 · 幽夜", "第四章 · 火山", "第五章 · 诡异",
        };

        private string ChapterName(int ch)
        {
            var c = chapters != null && ch - 1 >= 0 && ch - 1 < chapters.Length ? chapters[ch - 1] : null;
            if (c != null && !string.IsNullOrEmpty(c.title)) return c.title;
            if (ch - 1 >= 0 && ch - 1 < FallbackChapterNames.Length) return FallbackChapterNames[ch - 1];
            return "第" + ch + "章";
        }

        /// <summary>地图卡片上的短章名：取 title 里「·」后面的部分并补「卷」（「第二章 · 水泽」→「水泽卷」）。</summary>
        private string ShortChapterName(int ch)
        {
            string full = ChapterName(ch);
            int dot = full.LastIndexOf('·');
            if (dot < 0) return full.Trim();                 // 没有「·」= 兜底名（第 N 章），不补卷
            string s = dot + 1 < full.Length ? full.Substring(dot + 1).Trim() : "";
            if (s.Length == 0) return "第" + ch + "章";
            if (!s.EndsWith("卷") && s.Length <= 4) s += "卷";
            return s;
        }

        /// <summary>存档进度所在章（0 = 教学关归第一章）。</summary>
        private int ChapterOfSavedLevel()
        {
            int idx = 1;
            if (save != null)
            {
                var st = save.StateFor(hardMode);
                if (st != null) idx = Mathf.Max(1, st.levelIndex);
            }
            return (idx - 1) / LevelsPerChapter + 1;
        }

        /// <summary>
        /// 底部两行「模式说明」（用户 2026-11-06 定稿）：当前模式高亮、另一条压淡。
        /// 旧版是单个「简单模式」标签，和右上角那颗同名按钮重复，看不出两种难度到底差在哪。
        /// </summary>
        private void AddModeNotes()
        {
            Add(Label(root, "简单模式 · 新手友好，但会禁用天赋", new Vector3(0f, -4.30f, -1.7f), 4.4f,
                hardMode ? Dim : BlueInk, TextAlignmentOptions.Center, 14f).gameObject);
            Add(Label(root, "困难模式 · 敌人血量翻倍，但可以配置天赋", new Vector3(0f, -4.80f, -1.7f), 4.4f,
                hardMode ? Vermilion : Dim, TextAlignmentOptions.Center, 14f).gameObject);
        }

        /// <summary>本模式存档进度（clamp 到本章范围）；无档 = 本章第一关。</summary>
        private int SavedLevelIn(int first, int last)
        {
            int saved = 0;
            if (save != null)
            {
                var st = save.StateFor(hardMode);
                if (st != null) saved = st.levelIndex;
            }
            return Mathf.Clamp(saved, first, last);
        }

        /// <summary>关解锁：≤ maxLevelUnlocked-1（至少放行 L1，教学可选不强制）。</summary>
        private bool IsLevelUnlocked(int idx)
        {
            int max = save != null ? save.maxLevelUnlocked : 1;
            return idx <= Mathf.Max(1, max - 1);
        }

        /// <summary>当前模式该关是否已通关（选关右上角 ★）。</summary>
        private bool IsCleared(int idx)
        {
            if (save == null) return false;
            var list = hardMode ? save.hardClearedLevels : save.easyClearedLevels;
            return list != null && list.Contains(idx);
        }

        // ============ 章节宝箱（用户 2026-11-07） ============

        private string ChestKey(int ch) => ch + "_" + (hardMode ? 1 : 0);

        private bool IsChestClaimed(int ch)
        {
            return save != null && save.claimedChests != null && save.claimedChests.Contains(ChestKey(ch));
        }

        /// <summary>该章·该模式已通关关数（星数）。</summary>
        private int ChapterStars(int ch)
        {
            if (save == null) return 0;
            var list = hardMode ? save.hardClearedLevels : save.easyClearedLevels;
            if (list == null) return 0;
            int first = (ch - 1) * LevelsPerChapter + 1, n = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i] >= first && list[i] <= first + LevelsPerChapter - 1) n++;
            return n;
        }

        private void ClaimChest(int ch, Vector3 iconPos)
        {
            if (save == null || ChapterStars(ch) < 5 || IsChestClaimed(ch)) return;
            if (save.claimedChests == null) save.claimedChests = new System.Collections.Generic.List<string>();
            save.claimedChests.Add(ChestKey(ch));
            int amount = shopConfig != null ? Mathf.Max(0, shopConfig.chestGold) : 0;
            save.gold += amount;
            SaveSystem.Write(save);
            SfxPlayer.Confirm();
            SpawnGoldToast(iconPos, amount);
            Rebuild();
        }

        /// <summary>
        /// 章节宝箱图标：有 chestIcon 就贴图，没有就程序化画一个（轮廓 + 箱体 + 箱盖 + 金锁）。
        /// 三种状态：可领 = 满色 + 金锁，可点；已领 = 开盖 + 极淡；未满 = 闭盖 + 淡。
        /// </summary>
        private void AddChest(int ch, Transform parent, float x, float y, float scale, bool clickable = true)
        {
            bool claimed = IsChestClaimed(ch);
            bool ready = !claimed && ChapterStars(ch) >= 5;

            var holder = new GameObject("Chest_" + ch);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = new Vector3(x, y, -1.80f);
            holder.transform.localScale = Vector3.one * Mathf.Max(0.2f, scale);

            float a = ready ? 1f : (claimed ? 0.20f : 0.38f);

            if (chestIcon != null)
            {
                var go = new GameObject("Icon", typeof(SpriteRenderer));
                go.transform.SetParent(holder.transform, false);
                float s = 0.66f / Mathf.Max(0.01f, chestIcon.bounds.size.y);
                go.transform.localScale = new Vector3(s, s, 1f);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = chestIcon;
                sr.color = new Color(1f, 1f, 1f, a);
            }
            else
            {
                ChestPart(holder.transform, 0f, 0.02f, 0.74f, 0.58f, 0.02f, Fade(ChestOutline, a));
                ChestPart(holder.transform, 0f, -0.10f, 0.64f, 0.28f, 0f, Fade(ChestBody, a));
                ChestPart(holder.transform, 0f, claimed ? 0.22f : 0.14f, 0.68f, 0.18f, -0.01f, Fade(ChestLid, a));
                ChestPart(holder.transform, 0f, -0.02f, 0.13f, 0.15f, -0.02f, Fade(ChestLock, a));
            }

            Add(holder);

            if (!ready || !clickable) return;
            var col = holder.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 1.0f);
            holder.AddComponent<PanelClicker>().Init(() => ClaimChest(ch, new Vector3(x, y, 0f)));
        }

        /// <summary>宝箱的一块（白图染色）。挂 holder 下，z 由调用方排。</summary>
        private void ChestPart(Transform parent, float x, float y, float w, float h, float z, Color c)
        {
            var go = new GameObject("Part", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.color = c;
        }

        private static Color Fade(Color c, float a) { c.a *= a; return c; }

        /// <summary>领奖反馈：+N 金币从箱子位置向上飘淡出（不挂 view，Rebuild 不会把它一起清掉）。</summary>
        private void SpawnGoldToast(Vector3 iconPos, int amount)
        {
            if (amount <= 0) return;
            var t = Label(root, "+" + amount + " 金币", new Vector3(iconPos.x, iconPos.y + 0.5f, -1.75f), 4.2f,
                Gold, TextAlignmentOptions.Center, 3.6f);
            StartCoroutine(ToastRoutine(t));
        }

        private System.Collections.IEnumerator ToastRoutine(TextMeshPro t)
        {
            Vector3 p0 = t.transform.localPosition;
            Color c0 = t.color;
            const float life = 1.1f;
            for (float e = 0f; e < life; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float k = Mathf.Clamp01(e / life);
                t.transform.localPosition = p0 + Vector3.up * (0.55f * k);
                var c = c0;
                c.a = 1f - k * k;
                t.color = c;
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        private void ToggleMode()
        {
            hardMode = !hardMode;
            if (save != null)
            {
                save.lastMode = hardMode ? 1 : 0;
                SaveSystem.Write(save);
            }
            mapFocus = Mathf.Clamp(ChapterOfSavedLevel(), 1, ChapterCount);
            mapScroll = mapFocus;
            Rebuild();
        }

        private void OnBack()
        {
            if (openChapter != 0) { openChapter = 0; Rebuild(); }
            else LoadSceneSafe("MainMenu");
        }

        private void StartLevel(int idx, bool resume)
        {
            if (!IsLevelUnlocked(idx)) return;

            // P（用户 2026-10-26）：只允许「本章第一关」或「本模式存档进度」直接开打；
            // 其余关卡（中途硬闯）先弹确认，防手滑跳过剧情/奖励。
            bool chapterFirst = idx % LevelsPerChapter == 1; // 关卡号 1 基：1/6/11/16/21
            var st = save != null ? save.StateFor(hardMode) : null;
            bool savedProgress = st != null && st.levelIndex == idx;
            if (resume || chapterFirst || savedProgress) { Launch(idx, resume); return; }

            ShowJumpConfirm(idx);
        }

        private void Launch(int idx, bool resume)
        {
            GameSession.Reset();
            GameSession.Active = true;
            GameSession.HardMode = hardMode;
            GameSession.StartLevelIndex = idx;
            GameSession.ResumeSnapshot = resume;
            LoadSceneSafe("Game");
        }

        /// <summary>中途硬闯确认：暗幕 + 「你真的要直接打这一关？」+ 确定/取消。</summary>
        private void ShowJumpConfirm(int idx)
        {
            ClearJumpConfirm();
            var holder = new GameObject("JumpConfirm");
            holder.transform.SetParent(transform, false);
            jumpConfirm = holder;
            var hi = holder.transform;

            var dimGo = new GameObject("Dim", typeof(SpriteRenderer), typeof(BoxCollider2D));
            dimGo.transform.SetParent(hi, false);
            dimGo.transform.localPosition = new Vector3(0f, 0f, -2.0f);
            dimGo.transform.localScale = new Vector3(30f, 15f, 1f);
            var dim = dimGo.GetComponent<SpriteRenderer>();
            dim.sprite = whiteSprite;
            dim.color = new Color(0.15f, 0.13f, 0.10f, 0.82f);
            dimGo.GetComponent<BoxCollider2D>().size = Vector2.one * 1.02f;

            Label(hi, "你真的要直接打这一关？", new Vector3(0f, 0.9f, -2.1f), 11f,
                HexUtil.ToColor("#F7F2E7"), TextAlignmentOptions.Center, 16f);
            Label(hi, "第 " + idx + " 关 · 既不是本章第一关，也不是存档进度", new Vector3(0f, 0.05f, -2.1f), 6.2f,
                new Color(0.86f, 0.83f, 0.75f), TextAlignmentOptions.Center, 16f);

            Button(hi, "JumpYes", new Vector3(-2.3f, -1.7f, -2.1f), new Vector2(3.2f, 1.1f),
                "确定", Vermilion, () => { ClearJumpConfirm(); Launch(idx, false); }, out _, 8.5f);
            Button(hi, "JumpNo", new Vector3(2.3f, -1.7f, -2.1f), new Vector2(3.2f, 1.1f),
                "取消", Ink, ClearJumpConfirm, out _, 8.5f);
        }

        private void ClearJumpConfirm()
        {
            if (jumpConfirm != null) Destroy(jumpConfirm);
            jumpConfirm = null;
        }
    }
}
