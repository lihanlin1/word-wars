using UnityEngine;

namespace WordWars
{
    /// <summary>
    /// 弹道视图：按塔字换箭图（弓=箭 / 弩=重矢），未出图的字回落旧白图条状弹道。
    /// 主条沿飞行方向转向；衬底尾迹（宣纸色软光斑）保证弹道飞过深色墨路时也立得住对比度。
    ///
    /// 尺寸读 GameParams：
    /// - 有箭图：**等比**缩放（长轴 = arrowLength 0.50），长宽比由美术自己决定，不再拉伸；
    /// - 无箭图：白图条兜底，长度/宽度走 arrowFallbackLength 0.16 × arrowWidth 0.05（旧口径原样）。
    /// ADR-025 修复白图 PPU 后，旧 1.98×0.6 巨箭回退为 0.16×0.05；换成真箭图后 0.16 太碎
    /// （箭杆只剩 1px、箭头 3~4px，等于看不见），故箭图档单独放大到 0.50，白图档保持不动。
    ///
    /// 着色：墨稿是**深色像素**，乘任何颜色只会乘成更黑 —— 所以箭身一律不染色（color = white），
    /// 塔字识别交给**箭形本身**（弓=轻箭、弩=重矢）与弹速/命中的差别；衬底光斑固定宣纸白、不掺色相
    /// （掺朱红会在纸面上留下一团粉，比不加还难看 —— 2026-11-10 实测）。
    /// 每帧读模型位置飞行；命中/消散由 GameManager 归还池。
    /// </summary>
    public class ProjectileView : MonoBehaviour
    {
        public ProjectileState State { get; private set; }

        // [SerializeField]：对象池克隆需要复制这些引用（Instantiate 只快照序列化字段）
        [SerializeField] private SpriteRenderer dot;
        [SerializeField] private SpriteRenderer halo; // 宣纸衬底光斑
        [SerializeField] private GameParams cfg;      // 弹道尺寸参数（可空：回落内置缺省）
        [SerializeField] private Sprite fallback;     // 旧白图（无箭图的字兜底）——必须序列化，
                                                      // 否则池克隆里是 null → 这些字直接不显示弹道

        private bool usingArt;     // 当前这发是否用真箭图（决定尺寸/朝向口径）

        // —— 序列帧（冰这类「有动画」的弹道）：单张的字这两个字段恒为 null/0 ——
        private Sprite[] frames;
        private int frameIndex;
        private float frameT;

        /// <summary>在模板上调用一次（SpriteRenderer 视图，无需 TMP 构件）。cfg 可空。</summary>
        public void Init(Sprite white, GameParams gameParams = null)
        {
            cfg = gameParams;
            fallback = white;

            dot = GetComponent<SpriteRenderer>();
            if (dot == null) dot = gameObject.AddComponent<SpriteRenderer>();
            dot.sprite = white;

            if (halo == null)
            {
                var haloGo = new GameObject("Halo", typeof(SpriteRenderer));
                haloGo.transform.SetParent(transform, false);
                haloGo.transform.localPosition = new Vector3(-0.26f, 0f, 0.02f); // 拖在箭身后面
                haloGo.transform.localScale = new Vector3(0.78f, 0.42f, 1f);     // 窄而短：像甩出去的一道笔锋
                halo = haloGo.GetComponent<SpriteRenderer>();
                halo.sprite = BrushTrail();
                halo.color = new Color(1f, 1f, 1f, 0f);
            }
            ApplySize();
        }

        /// <summary>
        /// 长轴 = 飞行方向。每次 Show 重取：Play 中改 GameParams，下一发即生效。
        /// 有图时等比（只吃 arrowLength，arrowWidth 退役为白图专用）；无图时保持旧的非等比拉伸。
        /// </summary>
        private void ApplySize()
        {
            if (usingArt)
            {
                float len = cfg != null ? cfg.arrowLength : 0.50f;
                transform.localScale = new Vector3(len, len, 1f); // 等比：长宽比交给美术
                return;
            }
            // 无箭图的字：白图条兜底，长度/宽度各自独立（旧口径 0.16 × 0.05 原样保留）
            float fallbackLen = cfg != null ? cfg.arrowFallbackLength : 0.16f;
            float wid = cfg != null ? cfg.arrowWidth : 0.05f;
            transform.localScale = new Vector3(fallbackLen, wid, 1f);
        }

        public void Show(ProjectileState state)
        {
            State = state;

            // 序列帧优先（冰）；没有序列才走单张（弓/弩）；都没有 → 白图条兜底
            frames = ProjectileArt.GetFrames(state.charId);
            frameIndex = 0;
            frameT = 0f;

            Sprite art = null;
            if (frames != null && frames.Length > 0)
            {
                art = frames[0];
            }
            else
            {
                art = ProjectileArt.Get(state.charId);
                frames = null;
            }

            usingArt = art != null;
            dot.sprite = usingArt ? art : fallback;
            dot.color = usingArt ? Color.white : InkFor(state.charId);
            ApplySize();

            if (halo != null)
            {
                var wash = WashFor(state.charId);
                wash.a *= cfg != null ? cfg.arrowGlowAlpha : 0.45f;
                halo.color = wash;
                ApplyBacking();
            }

            transform.position = new Vector3(state.position.x, state.position.y, -0.35f);
        }

        /// <summary>序列帧推进（只在有 2 帧以上时跑；单张弹道零开销）。</summary>
        private void StepFrames()
        {
            if (frames == null || frames.Length < 2) return;
            float fps = cfg != null ? cfg.projectileFps : 12f;
            if (fps <= 0f) return;

            frameT += Time.deltaTime;
            float step = 1f / fps;
            if (frameT < step) return;
            frameT -= step * Mathf.Floor(frameT / step); // 掉帧时也不追帧（弹道生命很短）
            frameIndex = (frameIndex + 1) % frames.Length;
            dot.sprite = frames[frameIndex];
        }

        /// <summary>预览工具用：定格到某一帧（不参与运行时逻辑）。</summary>
        public void SetFrame(int index)
        {
            if (frames == null || frames.Length == 0) return;
            frameIndex = Mathf.Clamp(index, 0, frames.Length - 1);
            dot.sprite = frames[frameIndex];
            frameT = 0f;
        }

        /// <summary>
        /// 衬底样式（GameParams.arrowBacking 现场切）：只改贴图与子物体的位移/缩放，
        /// 每发都调一次（Play 中改下拉，下一发即生效）。
        /// </summary>
        private void ApplyBacking()
        {
            var mode = cfg != null ? cfg.arrowBacking : ProjectileBacking.Trail;
            halo.enabled = mode != ProjectileBacking.None;
            if (mode == ProjectileBacking.Halo)
            {
                halo.sprite = SoftDisc();
                halo.transform.localPosition = new Vector3(-0.04f, 0f, 0.02f);
                halo.transform.localScale = new Vector3(1.50f, 0.85f, 1f);
                return;
            }
            halo.sprite = BrushTrail();
            halo.transform.localPosition = new Vector3(-0.26f, 0f, 0.02f);
            halo.transform.localScale = new Vector3(0.78f, 0.42f, 1f);
        }

        private void Update()
        {
            if (State == null) return;
            StepFrames();
            var p = new Vector3(State.position.x, State.position.y, -0.35f);
            // 朝向 = 本帧位移方向（模型不存速度向量；位移极小时保持原朝向防抖）
            Vector2 delta = p - transform.position;
            if (delta.sqrMagnitude > 1e-6f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            transform.position = p;
        }

        /// <summary>无美术兜底：旧白图条按塔字着色（墨稿乘色无效，故只给白图用）。</summary>
        private static Color InkFor(string charId)
        {
            if (charId == "弩") return HexUtil.ToColor("#B83A2E"); // 狙击朱红（单发重伤的「重」感）
            if (charId == "矛") return HexUtil.ToColor("#3E6B8C"); // 群体青（远射程溅射的「凉」感）
            return HexUtil.ToColor("#26231F");                     // 默认浓墨
        }

        /// <summary>
        /// 衬底光斑色 = 纯宣纸白（不掺塔字色）：深色墨路上靠它把墨箭托起来，
        /// 纸面上与底色同色 → 完全隐形。这是「同一层既能提对比度、又不在浅底上留脏」的关键。
        /// </summary>
        private static Color WashFor(string charId) => HexUtil.ToColor("#F7F2E7");

        // ============ 程序化衬底层（免美术资源，1×1 世界单位） ============

        private static Sprite softDisc;
        private static Sprite brushTrail;

        /// <summary>
        /// 拖尾（当前方案）：**头重尾轻的笔锋**，不是圆光斑。
        /// 贴图本身是 1×1 单位、alpha 沿 −X 衰减，摆到箭身后面就成了一道"甩出去"的枯笔；
        /// 颜色仍是宣纸白 → 纸面上与底色同色看不见，压到深色墨路上才显形。
        /// </summary>
        public static Sprite BrushTrail()
        {
            if (brushTrail != null) return brushTrail;
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "BrushTrail",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;                       // 0 = 尾（左） 1 = 头（右）
                    float v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);  // 0 = 中线 1 = 上下边
                    float half = Mathf.Lerp(0.05f, 0.45f, u * u);   // 头粗尾细
                    float a = Mathf.Clamp01(1f - v / half);
                    a = a * a * (3f - 2f * a);                      // 横截面化开
                    a *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.85f, u)); // 尾端淡出
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            brushTrail = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), w);
            brushTrail.name = "BrushTrail";
            return brushTrail;
        }

        /// <summary>旧方案（圆形软光斑）：只在预览里做 A/B 对比用，游戏里已不用。</summary>
        public static Sprite SoftDisc()
        {
            if (softDisc != null) return softDisc;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "SoftDisc",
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
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            softDisc = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
            softDisc.name = "SoftDisc";
            return softDisc;
        }

        public void ClearState() => State = null;
    }
}
