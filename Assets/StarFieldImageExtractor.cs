using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

public class StarTrackerImageExporter : MonoBehaviour
{
    public int width = 1024;
    public int height = 1024;
    public float captureRateHz = 1.0f;

    private float timer = 0f;
    private Camera cam;
    private int frameIndex = 0;

    // Cached at Start — all stars in the scene
    private StarMetadata[] allStars;

    void Start()
    {
        cam = GetComponent<Camera>();
        allStars = FindObjectsByType<StarMetadata>(FindObjectsSortMode.InstanceID);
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

        if (allStars.Length == 0){
            allStars = FindObjectsByType<StarMetadata>(FindObjectsSortMode.InstanceID);
            Debug.Log($"Star exporter ready. Catalog size in scene: {allStars.Length}");
        }
        


        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        Texture2D img = new Texture2D(width, height, TextureFormat.RGB24, false);

        RenderTexture prevRT     = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture    = rt;
        RenderTexture.active = rt;
        cam.Render();

        img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        img.Apply();

        cam.targetTexture    = prevRT;
        RenderTexture.active = prevActive;

        // --- Compute ECI quaternion ---
        Quaternion q = transform.rotation;

        float eci_w = q.w;
        float eci_x = q.z;   // remap: new_x = q.z
        float eci_y = q.x;   // remap: new_y = q.x
        float eci_z = q.y;   // remap: new_z = q.y

        // --- Collect visible stars ---
        List<StarMetadata> visibleStars = GetVisibleStars();

        // --- Build JSON manually ---
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("{");

        // Frame index
        sb.AppendLine($"  \"frame\": {frameIndex},");

        // ECI quaternion
        sb.AppendLine("  \"quaternion_eci\": {");
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"w\": {0:F8},", eci_w));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"w\": {0:F8},", eci_w));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"x\": {0:F8},", eci_x));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"y\": {0:F8},", eci_y));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"z\": {0:F8}", eci_z));
        sb.AppendLine("  },");

        // Unity raw (kept for debug)
        sb.AppendLine("  \"unity_raw\": {");
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"w\": {0:F8},", q.w));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"x\": {0:F8},", q.x));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"y\": {0:F8},", q.y));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"z\": {0:F8}", q.z));
        sb.AppendLine("  },");

        // Visible stars array
        sb.AppendLine($"  \"visible_star_count\": {visibleStars.Count},");
        sb.AppendLine("  \"visible_stars\": [");

        for (int i = 0; i < visibleStars.Count; i++)
        {
            StarMetadata s = visibleStars[i];

            // Viewport position — useful to know roughly where on sensor
            Vector3 vp = cam.WorldToViewportPoint(s.transform.position);

            // Pixel position on the 1024x1024 sensor
            float px = vp.x * width;
            float py = (1.0f - vp.y) * height;  // flip Y: Unity viewport Y=0 is bottom

            bool last = (i == visibleStars.Count - 1);
            sb.AppendLine("    {");
            sb.AppendLine($"      \"id\": \"{s.starId}\",");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "      \"ra_deg\":  {0:F6},", s.raDeg));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "      \"dec_deg\": {0:F6},", s.decDeg));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "      \"pixel_x\": {0:F2},", px));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "      \"pixel_y\": {0:F2}", py));
            sb.AppendLine(last ? "    }" : "    },");
        }

        sb.AppendLine("  ]");
        sb.AppendLine("}");

        // --- Write files ---
        byte[] png = img.EncodeToPNG();
        File.WriteAllBytes("/tmp/star_latest.png", png);
        File.WriteAllText("/tmp/star_latest.json", sb.ToString());

        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "Frame {0} | ECI q=({1:F4},{2:F4},{3:F4},{4:F4}) | Visible stars: {5}",
            frameIndex, eci_w, eci_x, eci_y, eci_z, visibleStars.Count));

        frameIndex++;
        Destroy(rt);
        Destroy(img);
    }

    List<StarMetadata> GetVisibleStars()
    {
        List<StarMetadata> visible = new List<StarMetadata>();

        foreach (StarMetadata star in allStars)
        {
            // WorldToViewportPoint gives (0..1, 0..1, depth)
            Vector3 vp = cam.WorldToViewportPoint(star.transform.position);

            bool inFrustum = vp.z > 0f        // in front of camera
                          && vp.x >= 0f && vp.x <= 1f   // within width
                          && vp.y >= 0f && vp.y <= 1f;  // within height

            if (inFrustum)
                visible.Add(star);
        }

        return visible;
    }
}