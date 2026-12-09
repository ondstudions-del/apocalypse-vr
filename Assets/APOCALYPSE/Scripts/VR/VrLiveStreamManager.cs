using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using ZXing;

namespace Apocalypse.VR
{
    /// <summary>
    /// Real-time QR Screen Sharing for APOCALYPSE VR:
    /// - Scans the QR code displayed on https://apocalypse.ond-s.com/ver.html (via WebCamTexture + ZXing)
    ///   OR accepts the 6-character room code manually.
    /// - Streams the player's live first-person view (left eye camera, 640x360 JPEG @ ~10 FPS)
    ///   directly to https://apocalypse.ond-s.com/stream.php?room=XXXXXX so anyone on a TV/PC/phone
    ///   can watch exactly what the VR player sees in real time!
    /// </summary>
    public class VrLiveStreamManager : MonoBehaviour
    {
        public static VrLiveStreamManager Instance { get; private set; }

        private const string StreamEndpoint = "https://apocalypse.ond-s.com/stream.php";
        private const int StreamWidth = 640;
        private const int StreamHeight = 360;
        private const float FrameInterval = 0.10f; // ~10 FPS smooth live stream with zero gameplay stutter

        public bool IsStreaming => !string.IsNullOrEmpty(_roomCode);
        public string ActiveRoom => _roomCode;

        private string _roomCode;
        private RenderTexture _rt;
        private Texture2D _readTex;
        private bool _uploading;
        private float _nextCaptureTime;

        // QR Scanner UI
        private Canvas _scannerCanvas;
        private RawImage _camPreview;
        private Text _statusText;
        private InputField _codeInput;
        private WebCamTexture _webCam;
        private BarcodeReaderGeneric _qrReader;
        private float _nextDecodeTime;
        private bool _scannerOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("VrLiveStreamManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<VrLiveStreamManager>();
        }

        public void OpenQrScanner()
        {
            if (_scannerCanvas == null) BuildScannerUi();
            _scannerOpen = true;
            _scannerCanvas.gameObject.SetActive(true);
            _statusText.text = IsStreaming
                ? $"TRANSMITIENDO EN VIVO (SALA: {_roomCode})\nEscanea otro QR para cambiar o pulsa DETENER."
                : "Apunta la cámara al QR en apocalypse.ond-s.com/ver.html";

#if UNITY_ANDROID
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
                StartCoroutine(WaitPermissionAndStartCamera());
                return;
            }
#endif
            StartCameraPreview();
        }

        public void CloseQrScanner()
        {
            _scannerOpen = false;
            StopCameraPreview();
            if (_scannerCanvas != null)
                _scannerCanvas.gameObject.SetActive(false);
        }

        public void StartStreamingToRoom(string rawRoom)
        {
            string code = ExtractRoomCode(rawRoom);
            if (string.IsNullOrEmpty(code))
            {
                if (_statusText != null) _statusText.text = "Código inválido. Usa el QR de ver.html (6 caracteres).";
                return;
            }

            _roomCode = code;
            EnsureCaptureBuffers();
            if (_statusText != null)
                _statusText.text = $"¡CONECTADO! Transmitiendo en vivo a sala {_roomCode}";
            Debug.Log($"[APOCALYPSE LIVE] Streaming started to room {_roomCode}");
            CloseQrScanner();
        }

        public void StopStreaming()
        {
            _roomCode = null;
            if (_statusText != null)
                _statusText.text = "Transmisión detenida.";
        }

        private IEnumerator WaitPermissionAndStartCamera()
        {
            float end = Time.unscaledTime + 6f;
            while (Time.unscaledTime < end)
            {
#if UNITY_ANDROID
                if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
                {
                    StartCameraPreview();
                    yield break;
                }
#endif
                yield return new WaitForSecondsRealtime(0.3f);
            }
            if (_statusText != null)
                _statusText.text = "Permiso de cámara denegado. Puedes escribir el código de 6 letras abajo:";
        }

        private void StartCameraPreview()
        {
            try
            {
                if (_webCam == null)
                {
                    var devices = WebCamTexture.devices;
                    string chosen = null;
                    for (int i = 0; i < devices.Length; i++)
                    {
                        if (!devices[i].isFrontFacing)
                        {
                            chosen = devices[i].name;
                            break;
                        }
                    }
                    if (string.IsNullOrEmpty(chosen) && devices.Length > 0)
                        chosen = devices[0].name;

                    if (string.IsNullOrEmpty(chosen))
                    {
                        _statusText.text = "No se encontró cámara. Escribe el código de la web abajo:";
                        return;
                    }
                    _webCam = new WebCamTexture(chosen, 640, 480, 15);
                }

                _webCam.Play();
                if (_camPreview != null)
                {
                    _camPreview.texture = _webCam;
                    _camPreview.color = Color.white;
                }
                if (_qrReader == null)
                {
                    _qrReader = new BarcodeReaderGeneric
                    {
                        AutoRotate = true,
                        Options = new ZXing.Common.DecodingOptions
                        {
                            TryHarder = false,
                            PossibleFormats = new[] { BarcodeFormat.QR_CODE }
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                if (_statusText != null)
                    _statusText.text = $"Cámara no disponible ({ex.Message}). Ingresa el código abajo:";
            }
        }

        private void StopCameraPreview()
        {
            if (_webCam != null && _webCam.isPlaying)
                _webCam.Stop();
        }

        private void Update()
        {
            // 1) Decode QR frames while scanner is open
            if (_scannerOpen && _webCam != null && _webCam.isPlaying && _webCam.width > 100 && Time.unscaledTime >= _nextDecodeTime)
            {
                _nextDecodeTime = Time.unscaledTime + 0.22f;
                TryDecodeQrFrame();
            }

            // 2) Stream live VR camera view in real time when paired to a room
            if (IsStreaming && !_scannerOpen && !_uploading && Time.unscaledTime >= _nextCaptureTime)
            {
                _nextCaptureTime = Time.unscaledTime + FrameInterval;
                CaptureAndUploadFrame();
            }
        }

        private void TryDecodeQrFrame()
        {
            try
            {
                var pixels = _webCam.GetPixels32();
                int w = _webCam.width;
                int h = _webCam.height;
                byte[] rgb = new byte[w * h * 3];
                for (int i = 0, j = 0; i < pixels.Length; i++, j += 3)
                {
                    rgb[j] = pixels[i].r;
                    rgb[j + 1] = pixels[i].g;
                    rgb[j + 2] = pixels[i].b;
                }
                var lum = new RGBLuminanceSource(rgb, w, h, RGBLuminanceSource.BitmapFormat.RGB24);
                var result = _qrReader.Decode(lum);
                if (result != null && !string.IsNullOrEmpty(result.Text))
                {
                    StartStreamingToRoom(result.Text);
                }
            }
            catch
            {
                // Ignore individual frame decode failures
            }
        }

        private void CaptureAndUploadFrame()
        {
            var cam = Camera.main;
            if (cam == null) return;
            EnsureCaptureBuffers();

            var prevTarget = cam.targetTexture;
            var prevRect = cam.rect;
            var prevActive = RenderTexture.active;

            try
            {
                // Render full 16:9 single-eye view cleanly to offscreen RT so web spectators get crisp full-screen video!
                cam.targetTexture = _rt;
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.Render();

                RenderTexture.active = _rt;
                _readTex.ReadPixels(new Rect(0, 0, StreamWidth, StreamHeight), 0, 0, false);
                _readTex.Apply(false, false);

                byte[] jpg = _readTex.EncodeToJPG(58);
                if (jpg != null && jpg.Length > 0)
                    StartCoroutine(UploadFrameRoutine(jpg));
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.rect = prevRect;
                RenderTexture.active = prevActive;
            }
        }

        private IEnumerator UploadFrameRoutine(byte[] jpg)
        {
            _uploading = true;
            string url = $"{StreamEndpoint}?room={_roomCode}";
            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(jpg);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "image/jpeg");
            req.timeout = 4;
            yield return req.SendWebRequest();
            _uploading = false;
        }

        private void EnsureCaptureBuffers()
        {
            if (_rt == null)
            {
                _rt = new RenderTexture(StreamWidth, StreamHeight, 16, RenderTextureFormat.ARGB32);
                _rt.Create();
            }
            if (_readTex == null)
                _readTex = new Texture2D(StreamWidth, StreamHeight, TextureFormat.RGB24, false);
        }

        private static string ExtractRoomCode(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string trimmed = input.Trim();
            var m = Regex.Match(trimmed, @"room=([A-Za-z0-9]{4,12})", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToUpperInvariant();

            string clean = Regex.Replace(trimmed.ToUpperInvariant(), @"[^A-Z0-9]", "");
            return clean.Length >= 4 && clean.Length <= 12 ? clean : null;
        }

        private void BuildScannerUi()
        {
            var go = new GameObject("QrScannerCanvas");
            go.transform.SetParent(transform, false);
            _scannerCanvas = go.AddComponent<Canvas>();
            _scannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _scannerCanvas.sortingOrder = 400;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            go.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Full dark backdrop
            var bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            var bgrt = bg.AddComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.04f, 0.04f, 0.06f, 0.96f);

            // Title
            CreateLabel(bg.transform, "Title", "COMPARTIR PANTALLA EN VIVO (QR)", font, 30,
                new Color(0.96f, 0.22f, 0.16f, 1f), new Vector2(0f, 295f), new Vector2(880f, 44f));

            // Camera preview box
            var camGo = new GameObject("CamPreview");
            camGo.transform.SetParent(bg.transform, false);
            var crt = camGo.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = new Vector2(0f, 40f);
            crt.sizeDelta = new Vector2(460f, 320f);
            _camPreview = camGo.AddComponent<RawImage>();
            _camPreview.color = new Color(0.12f, 0.12f, 0.15f, 1f);

            // Status label
            _statusText = CreateLabel(bg.transform, "Status", "Apunta al código QR en apocalypse.ond-s.com/ver.html",
                font, 18, Color.white, new Vector2(0f, -155f), new Vector2(960f, 52f));

            // Manual room code input fallback
            var inputGo = new GameObject("CodeInput");
            inputGo.transform.SetParent(bg.transform, false);
            var irt = inputGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 0.5f);
            irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(-145f, -225f);
            irt.sizeDelta = new Vector2(260f, 52f);
            inputGo.AddComponent<Image>().color = new Color(0.14f, 0.15f, 0.20f, 1f);
            _codeInput = inputGo.AddComponent<InputField>();

            var ph = CreateLabel(inputGo.transform, "Placeholder", "O escribe código (ej: A4K92B)", font, 16,
                new Color(0.65f, 0.65f, 0.70f, 1f), Vector2.zero, new Vector2(240f, 44f));
            var txt = CreateLabel(inputGo.transform, "Text", "", font, 22, Color.white, Vector2.zero, new Vector2(240f, 44f));
            _codeInput.placeholder = ph;
            _codeInput.textComponent = txt;

            // Connect button
            CreateBtn(bg.transform, "BtnConnect", "CONECTAR", new Vector2(80f, -225f), new Vector2(160f, 52f),
                new Color(0.12f, 0.58f, 0.24f, 1f), font, () => StartStreamingToRoom(_codeInput.text));

            // Stop button
            CreateBtn(bg.transform, "BtnStop", "DETENER", new Vector2(250f, -225f), new Vector2(140f, 52f),
                new Color(0.55f, 0.22f, 0.14f, 1f), font, StopStreaming);

            // Close button
            CreateBtn(bg.transform, "BtnClose", "CERRAR", new Vector2(0f, -295f), new Vector2(220f, 48f),
                new Color(0.24f, 0.25f, 0.30f, 1f), font, CloseQrScanner);

            go.SetActive(false);
        }

        private static Text CreateLabel(Transform parent, string name, string text, Font font, int size, Color col,
            Vector2 pos, Vector2 dims)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.text = text;
            return t;
        }

        private static void CreateBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            Color col, Font font, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = col;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateLabel(go.transform, "Label", label, font, 18, Color.white, Vector2.zero, size);
        }

        private void OnDestroy()
        {
            StopCameraPreview();
            if (_rt != null) _rt.Release();
        }
    }
}
