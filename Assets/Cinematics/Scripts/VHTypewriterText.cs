
using System.Collections;
using TMPro;
using UnityEngine;

namespace VHCinematics
{
    [RequireComponent(typeof(TMP_Text))]
    public class VHTypewriterText : MonoBehaviour
    {
        public float charactersPerSecond = 36f;
        public AudioSource audioSource;
        public AudioClip tickClip;
        public int soundEveryNCharacters = 4;

        private TMP_Text _text;
        private Coroutine _routine;
        public bool IsPlaying { get; private set; }
        public string FullText { get; private set; }

        private void Awake() => _text = GetComponent<TMP_Text>();

        public void SetInstant(string value)
        {
            if (_routine != null) StopCoroutine(_routine);
            FullText = value ?? string.Empty;
            _text.text = FullText;
            _text.maxVisibleCharacters = int.MaxValue;
            IsPlaying = false;
        }

        public void Play(string value)
        {
            if (_routine != null) StopCoroutine(_routine);
            FullText = value ?? string.Empty;
            _routine = StartCoroutine(TypeRoutine());
        }

        public void CompleteNow()
        {
            if (!IsPlaying) return;
            SetInstant(FullText);
        }

        private IEnumerator TypeRoutine()
        {
            IsPlaying = true;
            _text.text = FullText;
            _text.maxVisibleCharacters = 0;
            int counter = 0;
            float delay = charactersPerSecond <= 0f ? 0f : 1f / charactersPerSecond;
            foreach (char c in FullText)
            {
                _text.maxVisibleCharacters++;
                if (!char.IsWhiteSpace(c))
                {
                    counter++;
                    if (tickClip != null && audioSource != null && counter % Mathf.Max(1, soundEveryNCharacters) == 0)
                    {
                        audioSource.PlayOneShot(tickClip, 0.12f);
                    }
                }
                yield return new WaitForSecondsRealtime(delay);
            }
            IsPlaying = false;
        }
    }
}
