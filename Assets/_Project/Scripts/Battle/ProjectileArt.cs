using System.Collections.Generic;
using UnityEngine;

namespace WordWars
{
    /// <summary>
    /// 弹道箭图登记表（美术资源 → 塔字）。
    /// 走 `Resources/Art/Projectiles/` 加载：本工程全场景零美术引用（GameManager 运行时自建），
    /// 故不能靠 Inspector 挂图；Resources 是唯一免改 ProjectSetup 的通道。
    /// 两种资源形态：
    ///   · 单张：`arrow_bow` → `Art/Projectiles/arrow_bow.png`
    ///   · 序列：`ice` → `Art/Projectiles/ice/ice_00.png …`（`Resources.LoadAll` 按文件名排序）
    /// 缺图（未导入 / 该字没出图）时返回 null，调用方回落旧白图条状弹道 —— 美术缺失不挡玩法。
    /// 结果静态缓存（含 null 的负缓存），运行期不重复走 Resources.Load。
    /// </summary>
    public static class ProjectileArt
    {
        private const string Root = "Art/Projectiles/";

        /// <summary>字 → 单张图名。</summary>
        private static readonly Dictionary<string, string> FileByChar = new Dictionary<string, string>
        {
            { "弓", "arrow_bow" },
            { "弩", "arrow_cross" },
            // { "矛", "arrow_spear" }, // 待出图：矛=AOE 溅射，建议长枪/戟形，别用弩的短矢
        };

        /// <summary>字 → 序列帧文件夹（帧数不限，按文件名排序）。</summary>
        private static readonly Dictionary<string, string> FramesByChar = new Dictionary<string, string>
        {
            { "冰", "ice" },
        };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite[]> FramesCache = new Dictionary<string, Sprite[]>();

        /// <summary>取该塔字的单张弹道图；无此字或无资源 → null。</summary>
        public static Sprite Get(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return null;
            if (Cache.TryGetValue(charId, out var cached)) return cached;

            Sprite sprite = null;
            if (FileByChar.TryGetValue(charId, out var file))
            {
                sprite = Resources.Load<Sprite>(Root + file);
                if (sprite == null)
                    Debug.LogWarning("[ProjectileArt] 缺弹道图：" + Root + file + "（回落白图条状弹道）");
            }
            Cache[charId] = sprite; // 负缓存：缺图只在首次告警一次
            return sprite;
        }

        /// <summary>取该塔字的序列帧；无此字 / 无资源 / 只有 1 帧 → 返回空数组（调用方走单张）。</summary>
        public static Sprite[] GetFrames(string charId)
        {
            if (string.IsNullOrEmpty(charId)) return System.Array.Empty<Sprite>();
            if (FramesCache.TryGetValue(charId, out var cached)) return cached;

            Sprite[] frames = System.Array.Empty<Sprite>();
            if (FramesByChar.TryGetValue(charId, out var folder))
            {
                var loaded = Resources.LoadAll<Sprite>(Root + folder);
                if (loaded != null && loaded.Length > 1)
                {
                    System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
                    frames = loaded;
                }
                else
                {
                    Debug.LogWarning("[ProjectileArt] 序列帧不足 2 张：" + Root + folder);
                }
            }
            FramesCache[charId] = frames;
            return frames;
        }

        /// <summary>已登记的弹道字数（自检 / 编辑器工具用）。</summary>
        public static int RegisteredCount => FileByChar.Count + FramesByChar.Count;
    }
}
