using System.Collections.Generic;
using ConNuoc.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.Game
{
    /// <summary>
    /// Horizontal tide strip under the top bar (§11): the level now plus the next 6 beats. Each locked zone
    /// adds a small strip in its border colour showing the level it holds. While a tile is previewed, each
    /// cell is coloured dry or flooded for that tile (§9).
    /// </summary>
    public sealed class TideGaugeView : MonoBehaviour
    {
        public const float ZoneStripHeight = 52f;

        [SerializeField] Image[] cellBackgrounds = new Image[TideForecast.PreviewBeats + 1];
        [SerializeField] Image[] cellFills = new Image[TideForecast.PreviewBeats + 1];
        [SerializeField] TMP_Text[] cellLabels = new TMP_Text[TideForecast.PreviewBeats + 1];
        [SerializeField] TMP_Text caption;
        [SerializeField] RectTransform zoneStripRoot;

        [SerializeField] Color cellColor = new Color(0.12f, 0.20f, 0.28f);
        [SerializeField] Color nowCellColor = new Color(0.20f, 0.32f, 0.44f);
        [SerializeField] Color dryColor = new Color(0.36f, 0.62f, 0.30f);
        [SerializeField] Color floodedColor = new Color(0.72f, 0.26f, 0.24f);
        [SerializeField] Color raftFloatingColor = new Color(0.25f, 0.65f, 0.85f);
        [SerializeField] Color hintBeatColor = new Color(1f, 0.82f, 0.25f);

        const string DefaultCaption = "Thủy triều: bây giờ và 6 nhịp tới";

        readonly List<(GameObject root, TMP_Text label)> zoneStrips = new List<(GameObject, TMP_Text)>();
        LevelData level;

        /// <summary>Creates one (hidden) strip per zone of the level.</summary>
        public void BindLevel(LevelData levelData, BoardStyle style)
        {
            level = levelData;
            foreach (var strip in zoneStrips) Destroy(strip.root);
            zoneStrips.Clear();
            for (int z = 0; z < level.Zones.Count; z++) zoneStrips.Add(CreateZoneStrip(level.Zones[z].Name, style.ZoneColor(z)));
        }

        public void Show(GameState state)
        {
            SetCells(TideForecast.SharedLevels(state));
            for (int i = 0; i < cellBackgrounds.Length; i++) cellBackgrounds[i].color = i == 0 ? nowCellColor : cellColor;
            caption.text = DefaultCaption;
            ShowZoneStrips(state);
        }

        public void ShowPreview(GameState state, LevelData levelData, GridPos tile)
        {
            Show(state);
            SetCells(TideForecast.LevelsAt(state, levelData, tile)); // a locked zone shows its held level
            if (state.RaftAt(tile) != GameState.NoRaft)
            {
                ShowRaftPreview(state, levelData, tile);
                return;
            }
            var dry = TideForecast.DryAt(state, levelData, tile);
            for (int i = 0; i < dry.Length; i++) cellBackgrounds[i].color = dry[i] ? dryColor : floodedColor;
            caption.text = CaptionFor(state, levelData, tile);
        }

        public void ClearPreview(GameState state) => Show(state);

        /// <summary>Hint tier 2: outline the cell of the beat when the key action must be played (0 = now).</summary>
        public void MarkHintBeat(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= cellBackgrounds.Length) return;
            cellBackgrounds[cellIndex].color = hintBeatColor;
        }

        void SetCells(int[] levels)
        {
            for (int i = 0; i < levels.Length; i++)
            {
                cellFills[i].fillAmount = (levels[i] + 1) / (float)(TidePhase.Highest + 1);
                cellLabels[i].text = levels[i].ToString();
            }
        }

        // Standing on a raft is always safe (§4.5); what matters is whether it floats (can carry Mây).
        void ShowRaftPreview(GameState state, LevelData levelData, GridPos tile)
        {
            var floating = TideForecast.RaftFloatingAt(state, levelData, tile);
            for (int i = 0; i < floating.Length; i++)
                cellBackgrounds[i].color = floating[i] ? raftFloatingColor : dryColor;
            caption.text = "Bè: xanh dương = nổi (chở được), xanh lá = mắc cạn";
        }

        static string CaptionFor(GameState state, LevelData levelData, GridPos tile)
        {
            if (levelData.IsWall(tile)) return "Tường: không đi được";
            int gate = levelData.GateAt(tile);
            if (gate != LevelData.NoGate) return $"Cần gạt vùng {levelData.Gates[gate].ZoneName}: đi về phía nó để gạt";
            int height = levelData.HeightAt(tile);
            if (height > TidePhase.Highest) return "Đá: không bao giờ ngập";
            int zone = levelData.ZoneIndexAt(tile);
            if (zone != LevelData.NoZone && state.IsZoneLocked(zone))
                return $"Ô cao {height}, vùng {levelData.Zones[zone].Name} đang khóa: xanh = khô, đỏ = ngập";
            return $"Ô cao {height}: xanh = khô, đỏ = ngập";
        }

        // ---- locked zone strips ----

        void ShowZoneStrips(GameState state)
        {
            int shown = 0;
            for (int z = 0; z < zoneStrips.Count; z++)
            {
                var (root, label) = zoneStrips[z];
                bool locked = state.IsZoneLocked(z);
                root.SetActive(locked);
                if (!locked) continue;
                label.text = $"Vùng {level.Zones[z].Name} khóa ở mức {state.ZoneLockLevels[z]}";
                ((RectTransform)root.transform).anchoredPosition = new Vector2(0f, -shown * ZoneStripHeight);
                shown++;
            }
        }

        (GameObject, TMP_Text) CreateZoneStrip(string zoneName, Color color)
        {
            var root = new GameObject($"Zone {zoneName} Strip", typeof(RectTransform));
            root.layer = gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(zoneStripRoot, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-16f, ZoneStripHeight - 6f);
            var background = root.AddComponent<Image>();
            background.color = new Color(color.r, color.g, color.b, 0.85f);
            background.raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.layer = gameObject.layer;
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            label.font = caption.font;
            label.fontSize = 32;
            label.color = new Color(0.06f, 0.08f, 0.1f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            root.SetActive(false);
            return (root, label);
        }
    }
}
