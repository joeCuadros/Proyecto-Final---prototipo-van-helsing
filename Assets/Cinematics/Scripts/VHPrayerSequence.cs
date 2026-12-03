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

        private const int RequiredHits = 10;
        private const float PanelWidth = 1100f;
        private const float PanelHeight = 328f;
        private const float CardSize = 118f;
        private const float TargetX = -285f;
        private const float ScrollSpeed = 245f;
        private const float NoteSpacing = .86f;
        private const float HitWindow = .20f;
        private const float FeedbackDuration = .48f;
        private static readonly Color Gold = new Color(.94f, .76f, .44f);
        private static readonly Color Brass = new Color(.81f, .65f, .44f);
        private static readonly Color Error = new Color(.80f, .22f, .26f);
        private static readonly Color Success = new Color(.97f, .93f, .82f);
        private static readonly Color Dim = new Color(.62f, .55f, .46f);

        private sealed class ArrowCard
        {
            public CanvasGroup Group;
            public Image Frame;
            public Image Symbol;
            public Direction Direction;
            public float HitAt;
        }

        private readonly ArrowCard[] cards = new ArrowCard[5];
        private Sprite cardArt;
        private Sprite arrowArt;
        private Sprite hitArt;
        private Sprite missArt;
        private Image target;
        private Image feedback;
        private TMP_Text progress;
        private AudioClip hitClip;
        private AudioClip missClip;
        private AudioSource feedbackSource;
        private Action onComplete;
        private float elapsed;
        private float latestHitAt = 2.1f - NoteSpacing;
        private float feedbackEnds;
        private Direction nextDirection;
        private int head;
        private int correct;
        private bool lastHit;

        private ArrowCard Current => cards[head];

        public void Begin(TMP_FontAsset font, Action complete, AudioSource audioSource)
        {
            onComplete = complete;
            feedbackSource = audioSource;
            cardArt = Resources.Load<Sprite>("Level3/GothicArrowCard");
            arrowArt = Resources.Load<Sprite>("Level3/GothicArrow");
            hitArt = Resources.Load<Sprite>("Level3/PrayerHit");
            missArt = Resources.Load<Sprite>("Level3/PrayerMiss");
            hitClip = Resources.Load<AudioClip>("Level3/ArrowHit");
            missClip = Resources.Load<AudioClip>("Level3/ArrowMiss");

            var root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = new Vector2(.5f, .56f);
            root.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            root.anchoredPosition = Vector2.zero;
            if (root.parent is RectTransform canvasRect && canvasRect.rect.width > 0f)
            {
                float scale = Mathf.Min(1f, canvasRect.rect.width * .92f / PanelWidth);
                root.localScale = Vector3.one * scale;
            }

            AddImage(root, new Color(.052f, .033f, .060f, .92f));
            AddImage(Place(root, "Borde superior", new Vector2(0f, 161f), new Vector2(PanelWidth, 3f)), Brass);
            AddImage(Place(root, "Borde inferior", new Vector2(0f, -162f), new Vector2(PanelWidth, 2f)),
                new Color(.62f, .45f, .28f));
            AddImage(Place(root, "Carril de flechas", Vector2.zero, new Vector2(1000f, 128f)),
                new Color(.082f, .051f, .067f));
            float targetWidth = CardSize + 2f * HitWindow * ScrollSpeed;
            RectTransform zone = Place(root, "Zona de acierto", new Vector2(TargetX, 0f),
                new Vector2(targetWidth, 143f));
            target = AddImage(zone, Brass);
            AddImage(Place(zone, "Interior", Vector2.zero, zone.sizeDelta - Vector2.one * 5f),
                new Color(.20f, .12f, .14f));

            progress = AddLabel(root, font, 111f, 42f);
            RefreshProgress();
            AddLabel(root, font, -125f, 29f).text = "Pulsa la flecha cuando quede dentro del marco";

            nextDirection = (Direction)UnityEngine.Random.Range(0, 4);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = CreateCard(root);
                Schedule(cards[i]);
            }
            feedback = AddImage(Place(root, "Resultado", new Vector2(TargetX, -79f), new Vector2(224f, 54f)), Color.white);
            feedback.preserveAspect = true;
            feedback.enabled = false;
            UpdateTrack();
        }

        private void Update()
        {
            if (onComplete == null || !Application.isFocused) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .10f);
            if (correct == RequiredHits && elapsed >= feedbackEnds)
            {
                Action complete = onComplete;
                onComplete = null;
                complete();
                return;
            }

            if (correct < RequiredHits)
            {
                if (elapsed > Current.HitAt + HitWindow)
                {
                    Advance();
                    ShowFeedback(false);
                }
                else
                {
                    ReadArrow();
                }
            }
            UpdateTrack();
        }

        private void ReadArrow()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            Direction expected = Current.Direction;
            if (ArrowKey(keyboard, expected).wasPressedThisFrame)
            {
                Submit(expected);
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                var direction = (Direction)i;
                if (!ArrowKey(keyboard, direction).wasPressedThisFrame) continue;
                Submit(direction);
                return;
            }
        }

        private void Submit(Direction direction)
        {
            if (elapsed < Current.HitAt - HitWindow)
            {
                ShowFeedback(false);
                return;
            }

            bool hit = direction == Current.Direction;
            if (hit)
            {
                correct++;
                RefreshProgress();
            }
            Advance();
            ShowFeedback(hit);
        }

        private void Advance()
        {
            Schedule(Current);
            head = (head + 1) % cards.Length;
        }

        private void Schedule(ArrowCard card)
        {
            latestHitAt += NoteSpacing;
            card.HitAt = latestHitAt;
            card.Direction = nextDirection;
            card.Symbol.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f * (int)nextDirection);
            nextDirection = (Direction)(((int)nextDirection + UnityEngine.Random.Range(1, 4)) % 4);
        }

        private void RefreshProgress() => progress.text = $"REZO   {correct}/{RequiredHits}";

        private void ShowFeedback(bool hit)
        {
            lastHit = hit;
            feedbackEnds = elapsed + FeedbackDuration;
            feedback.sprite = hit ? hitArt : missArt;
            feedback.rectTransform.localRotation = Quaternion.Euler(0f, 0f, hit ? -5f : 5f);
            AudioClip clip = hit ? hitClip : missClip;
            if (clip && feedbackSource) feedbackSource.PlayOneShot(clip, .70f);
        }

        private void UpdateTrack()
        {
            bool inWindow = Mathf.Abs(Current.HitAt - elapsed) <= HitWindow;
            bool showFeedback = elapsed < feedbackEnds;
            target.color = showFeedback ? (lastHit ? Success : Error) : inWindow ? Gold : Brass;

            for (int i = 0; i < cards.Length; i++)
            {
                ArrowCard card = cards[i];
                float x = TargetX + (card.HitAt - elapsed) * ScrollSpeed;
                float alpha = Mathf.InverseLerp(488f, 417f, x);
                card.Group.alpha = correct == RequiredHits ? 0f : alpha;
                card.Frame.rectTransform.anchoredPosition = new Vector2(x, 0f);
                card.Frame.color = i == head && inWindow ? Gold : Dim;
            }

            feedback.enabled = showFeedback && feedback.sprite != null;
            if (!feedback.enabled) return;
            float remaining = feedbackEnds - elapsed;
            feedback.color = new Color(1f, 1f, 1f, Mathf.Clamp01(remaining / .17f));
            feedback.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.13f,
                Mathf.InverseLerp(FeedbackDuration - .11f, FeedbackDuration, remaining));
            feedback.rectTransform.anchoredPosition = new Vector2(TargetX, -79f - (FeedbackDuration - remaining) * 19f);
        }

        private ArrowCard CreateCard(RectTransform root)
        {
            RectTransform card = Place(root, "Flecha", Vector2.zero, Vector2.one * CardSize);
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Image frame = AddImage(card, Color.white);
            frame.sprite = cardArt;
            if (!cardArt)
                AddImage(Place(card, "Fondo", Vector2.zero, Vector2.one * (CardSize - 12f)), new Color(.10f, .08f, .13f));
            Image symbol = AddArrow(card, 75f);
            return new ArrowCard { Group = group, Frame = frame, Symbol = symbol };
        }

        private Image AddArrow(RectTransform parent, float size)
        {
            var arrow = Place(parent, "Indicador", Vector2.zero, Vector2.one * size);
            Image icon = AddImage(arrow, Gold);
            icon.sprite = arrowArt;
            icon.preserveAspect = true;
            return icon;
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
