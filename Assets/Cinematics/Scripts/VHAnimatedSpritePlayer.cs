
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VHCinematics
{
    [RequireComponent(typeof(Image))]
    public class VHAnimatedSpritePlayer : MonoBehaviour
    {
        public string resourcePath;
        public int columns = 4;
        public int rows = 4;
        public float fps = 6.858f;
        public bool loop = true;
        public bool playOnAwake = true;
        public bool preserveAspect = true;

        private Image _image;
        private readonly List<Sprite> _frames = new List<Sprite>();
        private float _timer;
        private int _index;
        private bool _isPlaying;
        private string _loadedPath;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _image.preserveAspect = preserveAspect;
            if (playOnAwake && !string.IsNullOrEmpty(resourcePath))
            {
                SetAnimation(resourcePath, true);
            }
        }

        public void SetAnimation(string path, bool restart = true)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (_loadedPath != path)
            {
                LoadFrames(path);
            }
            if (restart)
            {
                _index = 0;
                _timer = 0f;
                ApplyFrame();
            }
            _isPlaying = true;
        }

        public void Stop() => _isPlaying = false;
        public void Play() => _isPlaying = true;

        private void Update()
        {
            if (!_isPlaying || _frames.Count == 0 || fps <= 0f) return;
            _timer += Time.unscaledDeltaTime;
            float frameTime = 1f / fps;
            while (_isPlaying && _timer >= frameTime)
            {
                _timer -= frameTime;
                _index++;
                if (_index >= _frames.Count)
                {
                    if (loop)
                    {
                        _index = 0;
                    }
                    else
                    {
                        _index = _frames.Count - 1;
                        _isPlaying = false;
                    }
                }
                ApplyFrame();
            }
        }

        private void ApplyFrame()
        {
            if (_frames.Count == 0) return;
            _image.sprite = _frames[Mathf.Clamp(_index, 0, _frames.Count - 1)];
        }

        private void LoadFrames(string path)
        {
            foreach (var frame in _frames) if (frame != null) Destroy(frame);
            _frames.Clear();
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogError("[VH Cinematics] Could not load texture at Resources/" + path);
                return;
            }

            int cellWidth = texture.width / columns;
            int cellHeight = texture.height / rows;
            for (int y = rows - 1; y >= 0; y--)
            {
                for (int x = 0; x < columns; x++)
                {
                    Rect rect = new Rect(x * cellWidth, y * cellHeight, cellWidth, cellHeight);
                    Sprite s = Sprite.Create(texture, rect, new Vector2(0.5f, 0.08f), 100f);
                    s.name = texture.name + "_" + _frames.Count;
                    _frames.Add(s);
                }
            }
            _loadedPath = path;
            ApplyFrame();
        }
    }
}
