using UnityEngine;
using System.IO;
using System.Globalization;

public class StarTrackerImageExporter : MonoBehaviour
{
    public int width = 1024;
    public int height = 1024;
    public float captureRateHz = 1.0f;

    private float timer = 0f;
    private Camera cam;
    private int frameIndex = 0;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= 1.0f / captureRateHz)
        {
            timer = 0f;
            CaptureFrame();
        }
    }

    void CaptureFrame()
    {
        // --- Render to texture ---
        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        Texture2D img = new Texture2D(width, height, TextureFormat.RGB24, false);

        RenderTexture prevRT     = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture  = rt;
        RenderTexture.active = rt;
        cam.Render();

        img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        img.Apply();

        cam.targetTexture  = prevRT;
        RenderTexture.active = prevActive;

        // --- Compute ECI quaternion ---
        // Unity world axes from your star placement formula:
        //   +Z = vernal equinox, +X = RA90, +Y = north pole
        // ECI axes:
        //   +X = vernal equinox, +Y = RA90, +Z = north pole
        // Remap: new_x=q.z, new_y=q.x, new_z=q.y, new_w=q.w
        Quaternion q = transform.rotation;

        float eci_w = q.w;
        float eci_x = q.z;
        float eci_y = q.x;
        float eci_z = q.y;

        // --- Write PNG ---
        byte[] png = img.EncodeToPNG();
        File.WriteAllBytes("/tmp/star_latest.png", png);

        // --- Write sidecar JSON ---
        // Hand-built to avoid needing JsonUtility limitations
        string json = string.Format(CultureInfo.InvariantCulture,
            "{{\n" +
            "  \"frame\": {0},\n" +
            "  \"quaternion_eci\": {{\n" +
            "    \"w\": {1:F8},\n" +
            "    \"x\": {2:F8},\n" +
            "    \"y\": {3:F8},\n" +
            "    \"z\": {4:F8}\n" +
            "  }},\n" +
            "  \"unity_raw\": {{\n" +
            "    \"w\": {5:F8},\n" +
            "    \"x\": {6:F8},\n" +
            "    \"y\": {7:F8},\n" +
            "    \"z\": {8:F8}\n" +
            "  }}\n" +
            "}}",
            frameIndex,
            eci_w, eci_x, eci_y, eci_z,
            q.w,   q.x,   q.y,   q.z);

        File.WriteAllText("/tmp/star_latest.json", json);

        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "Frame {0} | ECI q=({1:F4}, {2:F4}, {3:F4}, {4:F4})",
            frameIndex, eci_w, eci_x, eci_y, eci_z));

        frameIndex++;

        Destroy(rt);
        Destroy(img);
    }
}