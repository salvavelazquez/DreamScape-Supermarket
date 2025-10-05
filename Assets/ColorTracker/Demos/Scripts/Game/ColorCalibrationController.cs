using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;
using UnityEngine.SceneManagement;

public class ColorCalibrationController : MonoBehaviour, IPointerClickHandler
{
    [Header("UI")]
    public RawImage cameraView;
    public Dropdown cameraDropdown;
    public Toggle mirrorToggle;
    public Text hsvText; // opcional

    [Header("Perfil")]
    public ColorTrackingProfile profile; // arrastra tu asset aquí

    [Header("Webcam")]
    public int requestedWidth = 640, requestedHeight = 480, requestedFPS = 30;

    WebCamTexture camTex;
    Texture2D displayTex;
    bool mirror;

    void Start()
    {
        if (profile != null) profile.LoadFromPrefs();
        mirror = profile != null ? profile.mirrorHorizontal : true;

        // Poblar cámaras
        var devices = WebCamTexture.devices;
        cameraDropdown.ClearOptions();
        cameraDropdown.AddOptions(devices.Select(d => d.name).ToList());
        cameraDropdown.onValueChanged.AddListener(StartSelectedCamera);

        // Toggle espejo
        mirrorToggle.isOn = mirror;
        mirrorToggle.onValueChanged.AddListener(v => mirror = v);

        // Empezar con la primera "real" si existe
        int startIndex = 0;
        for (int i = 0; i < devices.Length; i++)
        {
            var n = devices[i].name.ToLower();
            if (!n.Contains("obs") && !n.Contains("virtual")) { startIndex = i; break; }
        }
        cameraDropdown.value = startIndex;
        StartSelectedCamera(startIndex);
    }

    void OnDestroy()
    {
        if (camTex != null) { camTex.Stop(); Destroy(camTex); }
    }

    void StartSelectedCamera(int index)
    {
        if (camTex != null) { camTex.Stop(); Destroy(camTex); }
        var name = WebCamTexture.devices[Mathf.Clamp(index, 0, WebCamTexture.devices.Length - 1)].name;
        camTex = new WebCamTexture(name, requestedWidth, requestedHeight, requestedFPS);
        camTex.Play();

        int w = camTex.width > 0 ? camTex.width : requestedWidth;
        int h = camTex.height > 0 ? camTex.height : requestedHeight;
        if (displayTex == null || displayTex.width != w || displayTex.height != h)
            displayTex = new Texture2D(w, h, TextureFormat.RGBA32, false);

        cameraView.texture = displayTex;
        FitRawImage(cameraView, w, h);
    }

    void Update()
    {
        if (camTex == null || !camTex.isPlaying) return;

        var pixels = camTex.GetPixels32();
        if (mirror) BlitMirrored(pixels, camTex.width, camTex.height, displayTex);
        else displayTex.SetPixels32(pixels);
        displayTex.Apply(false, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(cameraView.rectTransform, eventData.position, null, out var local))
            return;

        var rect = cameraView.rectTransform.rect;
        if (!rect.Contains(local)) return;

        // Convertir a coords de la textura considerando letterbox/pillarbox
        float texW = displayTex.width, texH = displayTex.height;
        float rectW = rect.width, rectH = rect.height;
        float arTex = texW / texH, arRect = rectW / rectH;

        float drawnW, drawnH, xOff, yOff;
        if (arTex > arRect) { drawnW = rectW; drawnH = rectW / arTex; xOff = 0; yOff = (rectH - drawnH) * 0.5f; }
        else { drawnH = rectH; drawnW = rectH * arTex; yOff = 0; xOff = (rectW - drawnW) * 0.5f; }

        float px = local.x - (rect.xMin + xOff);
        float py = local.y - (rect.yMin + yOff);
        if (px < 0 || py < 0 || px > drawnW || py > drawnH) return;

        float u = px / drawnW;
        float v = py / drawnH;

        int tx = Mathf.Clamp(Mathf.RoundToInt((mirror ? (1f - u) : u) * (camTex.width - 1)), 0, camTex.width - 1);
        int ty = Mathf.Clamp(Mathf.RoundToInt(v * (camTex.height - 1)), 0, camTex.height - 1);

        var c = camTex.GetPixel(tx, ty);
        Color.RGBToHSV(c, out float H, out float S, out float V);

        // Guardar en perfil (centro + rangos sugeridos)
        if (profile != null)
        {
            profile.hCenter = H; profile.sCenter = S; profile.vCenter = V;
            profile.hRange = 0.08f;
            profile.sRange = Mathf.Clamp01(Mathf.Max(0.2f, 0.5f - S * 0.3f));
            profile.vRange = Mathf.Clamp01(Mathf.Max(0.2f, 0.5f - V * 0.3f));
            profile.mirrorHorizontal = mirror;
        }

        if (hsvText != null)
            hsvText.text = $"HSV: {H:F2}, {S:F2}, {V:F2}";
    }

    public void OnSaveAndBack()
    {
        if (profile != null) profile.SaveToPrefs();
        SceneManager.LoadScene("Menu");
    }

    void BlitMirrored(Color32[] src, int w, int h, Texture2D dst)
    {
        var row = new Color32[w];
        for (int y = 0; y < h; y++)
        {
            int rowIdx = y * w;
            for (int x = 0; x < w; x++) row[x] = src[rowIdx + (w - 1 - x)];
            dst.SetPixels32(0, y, w, 1, row);
        }
    }

    void FitRawImage(RawImage img, int texW, int texH)
    {
        var rt = img.rectTransform;
        var canvas = img.canvas;
        float cw = canvas ? canvas.pixelRect.width : Screen.width;
        float ch = canvas ? canvas.pixelRect.height : Screen.height;
        float arTex = (float)texW / texH, arCanvas = cw / ch;
        if (arTex > arCanvas) rt.sizeDelta = new Vector2(cw, cw / arTex);
        else rt.sizeDelta = new Vector2(ch * arTex, ch);
    }
}
