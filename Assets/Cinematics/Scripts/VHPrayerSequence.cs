using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace VHCinematics
{
    public sealed class VHPrayerSequence : MonoBehaviour
    {
        private enum Direction { Right, Up, Left, Down }

        private static readonly Direction[] Sequence =
        {
            Direction.Up, Direction.Left, Direction.Right, Direction.Down, Direction.Left,
            Direction.Up, Direction.Right, Direction.Up, Direction.Down, Direction.Right
        };
        private static readonly Color Gold = new Color(.94f, .76f, .44f);
        private static readonly Color Error = new Color(.99f, .35f, .39f);
        private const float PanelWidth = 1100f;
        private const float PanelHeight = 328f;
        private const float CardSpacing = 179f;

        private sealed class ArrowCard
        {
            public CanvasGroup Group;
            public Image Frame;
            public Color Tone;
        }

        private readonly ArrowCard[] cards = new ArrowCard[Sequence.Length];
        private TMP_Text progress;
        private int correct;
        private float flashUntil;
        private float visualProgress;
        private float visualVelocity;
        private Action onComplete;

        public void Begin(TMP_FontAsset font, Action complete)
        {
            onComplete = complete;
            var root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = new Vector2(.5f, .56f);
            root.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            root.anchoredPosition = Vector2.zero;
            if (root.parent is RectTransform canvasRect && canvasRect.rect.width > 0f)
            {
                float scale = Mathf.Min(1f, canvasRect.rect.width * .92f / PanelWidth);
                root.localScale = Vector3.one * scale;
            }

            AddImage(root, new Color(.058f, .04f, .067f, .76f));
            AddImage(Place(root, "Borde superior", new Vector2(0f, 161f), new Vector2(PanelWidth, 3f)), Gold);
            AddImage(Place(root, "Borde inferior", new Vector2(0f, -162f), new Vector2(PanelWidth, 2f)),
                new Color(.62f, .45f, .28f));
            progress = AddLabel(root, font, 103f, 48f);
            progress.text = $"REZO   0/{Sequence.Length}";
            AddLabel(root, font, -115f, 31f).text = "Pulsa las flechas en orden";

            for (int i = 0; i < cards.Length; i++)
                cards[i] = CreateCard(root, Sequence[i]);

            UpdateQueue();
        }

        private void Update()
        {
            if (onComplete == null) return;

            Keyboard keyboard = Keyboard.current;
            if (correct < Sequence.Length && keyboard != null)
                ReadArrow(keyboard);

            visualProgress = Mathf.SmoothDamp(visualProgress, correct, ref visualVelocity, .105f,
                Mathf.Infinity, Time.unscaledDeltaTime);
            UpdateQueue();

            if (correct == Sequence.Length && visualProgress >= correct - .015f)
            {
                Action complete = onComplete;
                onComplete = null;
                complete();
            }
        }

        private void ReadArrow(Keyboard keyboard)
        {
            if (ArrowKey(keyboard, Sequence[correct]).wasPressedThisFrame)
            {
                correct++;
                flashUntil = 0f;
                progress.text = $"REZO   {correct}/{Sequence.Length}";
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                     keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                flashUntil = Time.unscaledTime + .22f;
            }
        }

        private void UpdateQueue()
        {
            bool wrong = Time.unscaledTime < flashUntil;
            for (int i = 0; i < cards.Length; i++)
            {
                ArrowCard card = cards[i];
                float position = i - visualProgress;
                float depart = Mathf.InverseLerp(-1f, 0f, position);
                float enter = 1f - Mathf.InverseLerp(3f, 4f, position);
                card.Group.alpha = Mathf.Min(depart, enter);
                card.Frame.rectTransform.anchoredPosition = new Vector2((position - 1.5f) * CardSpacing, -4f);

                bool active = i == correct;
                Color frame = active && wrong ? Error : card.Tone;
                frame.a = active ? 1f : .46f;
                card.Frame.color = frame;
            }
        }

        private static ArrowCard CreateCard(RectTransform root, Direction direction)
        {
            RectTransform card = Place(root, "Flecha", Vector2.zero, new Vector2(142f, 142f));
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Color tone = direction switch
            {
                Direction.Up => new Color(1f, .78f, .29f),
                Direction.Left => new Color(.77f, .56f, 1f),
                Direction.Right => new Color(.34f, .78f, 1f),
                _ => new Color(.43f, .94f, .54f)
            };
            Image frame = AddImage(card, tone);
            AddImage(Place(card, "Fondo", Vector2.zero, new Vector2(130f, 130f)), new Color(.10f, .08f, .13f));
            var arrow = Place(card, "Indicador", Vector2.zero, Vector2.zero);
            arrow.localRotation = Quaternion.Euler(0, 0, 90f * (int)direction);
            AddStroke(arrow, new Vector2(-29f, 0f), new Vector2(28f, 0f), tone);
            AddStroke(arrow, new Vector2(4f, 24f), new Vector2(28f, 0f), tone);
            AddStroke(arrow, new Vector2(4f, -24f), new Vector2(28f, 0f), tone);
            return new ArrowCard { Group = group, Frame = frame, Tone = tone };
        }

        private static KeyControl ArrowKey(Keyboard keyboard, Direction direction) => direction switch
        {
            Direction.Right => keyboard.rightArrowKey,
            Direction.Up => keyboard.upArrowKey,
            Direction.Left => keyboard.leftArrowKey,
            _ => keyboard.downArrowKey
        };

        private static TMP_Text AddLabel(RectTransform parent, TMP_FontAsset font, float y, float size)
        {
            var rect = Place(parent, "Texto", new Vector2(0f, y), new Vector2(PanelWidth - 40f, 65f));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.color = Gold;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = size;
            label.raycastTarget = false;
            return label;
        }

        private static void AddStroke(RectTransform parent, Vector2 from, Vector2 to, Color color)
        {
            Vector2 delta = to - from;
            RectTransform line = Place(parent, "Trazo", (from + to) / 2f, new Vector2(delta.magnitude + 5f, 9f));
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            AddImage(line, color);
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Place(RectTransform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
    }
}
