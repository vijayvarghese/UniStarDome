using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Sockets;

public class StarTrackerImageExporter : MonoBehaviour
{
    public int width = 1024;
    public int height = 1024;
    public float captureRateHz = 1.0f;

    private const int MessageTypeFrame = 1;
    private const int MessageTypeQuaternion = 2;

    private float timer = 0f;
    private Camera cam;
    private int frameIndex = 0;

    //TCP 
    private TcpClient client;
    private NetworkStream stream;
    private bool connected = false;
    private float reconnectTimer = 0f;

    // Cached at Start — all stars in the scene
    private StarMetadata[] allStars;

    void Start()
    {
    Start_old();
    //Start_new();
    }


    void Start_old()
    {
        cam = GetComponent<Camera>();
        allStars = FindObjectsByType<StarMetadata>(FindObjectsSortMode.InstanceID);

        cam = GetComponent<Camera>();
        Debug.Log("[EXPORT] Exporter started.");
        if (cam == null)
        {
           Debug.LogError("[EXPORT] No Camera component found on this GameObject!");
           enabled = false;
           return;
        }
        allStars = FindObjectsByType<StarMetadata>(
           FindObjectsSortMode.InstanceID
        );
        Debug.Log("[EXPORT] Camera: " + cam.name);
        Debug.Log("[EXPORT] Stars found: " + allStars.Length);
        Debug.Log("[EXPORT] Save directory: " + Application.persistentDataPath);
        //Start_new();
    }

    void Start_new()
    {
        Debug.Log("[TEST] StarTrackerImageExporter STARTED");

        string folder = Application.persistentDataPath;

        Debug.Log("[TEST] Save folder: " + folder);

        try
        {
            Directory.CreateDirectory(folder);

            string testPath = Path.Combine(folder, "export_test.txt");

            File.WriteAllText(testPath, "UNITY FILE WRITE WORKS");

            Debug.Log("[TEST] FILE CREATED: " + testPath);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[TEST] FILE WRITE FAILED: " + ex);
        }

        cam = GetComponent<Camera>();

        Debug.Log("[TEST] Camera: " + (cam != null ? cam.name : "NULL"));

        allStars = FindObjectsByType<StarMetadata>(
            FindObjectsSortMode.InstanceID
        );

        Debug.Log("[TEST] Stars found: " + allStars.Length);
    }


    // void Update()
    // {
    //     Tryconnect();
    //     if (!connected)
    //     {   
    //         Debug.Log("Server not connected. Retrying...");
    //         reconnectTimer += Time.deltaTime;
        
    //         if (reconnectTimer > 1.0f)
    //         {
    //             Debug.Log("Connecting.....");
    //             reconnectTimer = 0f;
    //             Tryconnect();
    //         }
        
    //         return;
    //     }
    //     timer += Time.deltaTime;
    //     if (timer >= 1.0f / captureRateHz)
    //     {
    //         timer = 0f;
    //         CaptureFrame();
    //     }
    // }

void Update()
{
    // Capture independently of TCP connection
    timer += Time.deltaTime;

    if (captureRateHz > 0f && timer >= 1.0f / captureRateHz)
    {
        timer = 0f;
        Debug.Log("[DEBUG] Calling CaptureFrame()");
        CaptureFrame();
    }

    // Try connecting only once per second
    if (!connected)
    {
        reconnectTimer += Time.deltaTime;

        if (reconnectTimer >= 1.0f)
        {
            reconnectTimer = 0f;
            Tryconnect();
        }
    }
}






    void CaptureFrame(){
        // --- Render to texture ---
        Debug.Log("[DEBUG] CaptureFrame ENTERED");
        if (allStars.Length == 0){
            allStars = FindObjectsByType<StarMetadata>(FindObjectsSortMode.InstanceID);
            Debug.Log($"Star exporter ready. Catalog size in scene: {allStars.Length}");
        }
        


        // RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        // Texture2D img = new Texture2D(width, height, TextureFormat.RGB24, false);

        // RenderTexture prevRT     = cam.targetTexture;
        // RenderTexture prevActive = RenderTexture.active;

        // cam.targetTexture    = rt;
        // RenderTexture.active = rt;
        // cam.Render();

        // img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        // img.Apply();

        // cam.targetTexture    = prevRT;
        // RenderTexture.active = prevActive;


RenderTexture rt = new RenderTexture(
    width, height, 24, RenderTextureFormat.ARGB32
);

Texture2D img = new Texture2D(
    width, height, TextureFormat.RGB24, false
);

RenderTexture prevRT = cam.targetTexture;
RenderTexture prevActive = RenderTexture.active;

// Create the render texture
rt.Create();

// Tell camera to render into this texture
cam.targetTexture = rt;

// Render the camera
cam.Render();
Debug.Log("[DEBUG] Camera Render completed");

// IMPORTANT: Set active AFTER camera rendering
RenderTexture.active = rt;

// Read rendered pixels
img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
img.Apply();
Debug.Log("[DEBUG] ReadPixels completed");
// Restore previous settings
cam.targetTexture = prevRT;
RenderTexture.active = prevActive;

//Debug.Log($"[CAPTURE DEBUG] Camera: {cam.name}");
//Debug.Log($"[CAPTURE DEBUG] RT Created: {rt.IsCreated()}");
//Debug.Log($"[CAPTURE DEBUG] Image: {img.width}x{img.height}");






Debug.Log(
    "\n========== UNITY ATTITUDE DEBUG ==========\n" +
    $"Camera World Quaternion: {cam.transform.rotation}\n" +
    $"Camera Local Quaternion: {cam.transform.localRotation}\n" +
    $"Satellite World Quaternion: {transform.parent.rotation}\n" +
    $"Camera World Euler: {cam.transform.rotation.eulerAngles}\n" +
    "=========================================="
);





        // --- Compute truth quaternion in the same inertial basis used by the star catalog ---
        Quaternion unityTruth = transform.rotation;
        Quaternion qEci = ConvertUnityRotationToBodyFromEci(unityTruth);

        float eci_w = qEci.w;
        float eci_x = qEci.x;
        float eci_y = qEci.y;
        float eci_z = qEci.z;

        Debug.Log(
    "\n========== ATTITUDE COMPARISON ==========\n" +

    $"Unity Camera World (x,y,z,w):\n" +
    $"{unityTruth.x:F6}, {unityTruth.y:F6}, " +
    $"{unityTruth.z:F6}, {unityTruth.w:F6}\n\n" +

    $"Unity Camera Local (x,y,z,w):\n" +
    $"{cam.transform.localRotation.x:F6}, " +
    $"{cam.transform.localRotation.y:F6}, " +
    $"{cam.transform.localRotation.z:F6}, " +
    $"{cam.transform.localRotation.w:F6}\n\n" +

    $"Converted ECI -> Body (x,y,z,w):\n" +
    $"{qEci.x:F6}, {qEci.y:F6}, " +
    $"{qEci.z:F6}, {qEci.w:F6}\n" +

    "========================================="
);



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
            "    \"w\": {0:F8},", qEci.w));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"x\": {0:F8},", qEci.x));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"y\": {0:F8},", qEci.y));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"z\": {0:F8}", qEci.z));
        sb.AppendLine("  },");

        // Unity raw (kept for debug)
        sb.AppendLine("  \"unity_raw\": {");
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"w\": {0:F8},", unityTruth.w));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"x\": {0:F8},", unityTruth.x));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"y\": {0:F8},", unityTruth.y));
        sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "    \"z\": {0:F8}", unityTruth.z));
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

byte[] png = img.EncodeToPNG();

Debug.Log("[DEBUG] PNG encoded. Bytes: " + png.Length);
byte[] jsonBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());

// Save location
string folder = "/tmp/";

string imagePath = Path.Combine(folder, "star_latest.png");
string jsonPath = Path.Combine(folder, "star_latest.json");

try
{
    File.WriteAllBytes(imagePath, png);
    File.WriteAllText(jsonPath, sb.ToString());

    //Debug.Log("[EXPORT] PNG saved: " + imagePath);
    //Debug.Log("[EXPORT] JSON saved: " + jsonPath);
}
catch (System.Exception ex)
{
    //Debug.LogError("[EXPORT] File write failed: " + ex.Message);
}

// Send to C++ only if connected
if (connected && stream != null)
{
    SendFrame(png, jsonBytes);
}

        // Formatted to match your C++ log output for easy visual comparison
        //Debug.Log($"[Unity Truth] q=[w={unityTruth.w:F6} x={unityTruth.x:F6} y={unityTruth.y:F6} z={unityTruth.z:F6}]");

        frameIndex++;
        Destroy(rt);
        Destroy(img);
    }

    List<StarMetadata> GetVisibleStars(){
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
    void Tryconnect(){
        if(connected){
            return;
        }
        try {
            client = new TcpClient();
            client.Connect("127.0.0.1", 5000);
            stream = client.GetStream();
            connected = true;
            Debug.Log("Connected to star tracker.");
        }
        catch {
            connected = false;
        }
    }
    // private Quaternion ConvertUnityRotationToEci(Quaternion q)
    // {
    //     Matrix4x4 R = Matrix4x4.Rotate(q);

    //     Matrix4x4 P = Matrix4x4.identity;
    //     P.SetColumn(0, new Vector4(0f, 1f, 0f, 0f));
    //     P.SetColumn(1, new Vector4(0f, 0f, 1f, 0f));
    //     P.SetColumn(2, new Vector4(1f, 0f, 0f, 0f));

    //     Matrix4x4 Reci = P * R * P.transpose;

    //     Quaternion qEci = Quaternion.LookRotation(Reci.GetColumn(2), Reci.GetColumn(1));
    //     return qEci.normalized;
    // }

                                                                                                                                         
    /// Converts Unity Camera rotation into the Inertial (ECI) -> Body quaternion                                                                          
    /// solved by QUEST in the StarTracker C++ pipeline.                                                                                                                                                                                                                                           
    public static Quaternion ConvertUnityRotationToBodyFromEci(Quaternion qUnity)                                                                          
    {                                                                                                                                                      
        // 1. Invert world rotation and convert Left-Handed Unity camera to Right-Handed Body frame                                                        
        Quaternion qPrime = new Quaternion(qUnity.x, -qUnity.y, qUnity.z, qUnity.w);                                                                       
  
        // 2. Base alignment quaternion (maps ECI axes to default camera boresight)
        Quaternion qBase = new Quaternion(0.5f, -0.5f, 0.5f, 0.5f);
  
        // 3. Composite quaternion: ECI -> Body
        Quaternion qTruth = qPrime * qBase;
  
        // Enforce positive scalar w (matching Eigen / QUEST convention)
        if (qTruth.w < 0f)
        {
            qTruth = new Quaternion(-qTruth.x, -qTruth.y, -qTruth.z, -qTruth.w);
        }
  
        return qTruth;
    }


    private void SendQuaternionPacket(Quaternion q)
    {
        if (stream == null)
            return;

        try
        {
            string payload = string.Format(CultureInfo.InvariantCulture,
                "{{\"type\":{0},\"frame\":{1},\"quaternion_eci\":{{\"w\":{2:F8},\"x\":{3:F8},\"y\":{4:F8},\"z\":{5:F8}}}}}\n",
                MessageTypeQuaternion,
                frameIndex,
                q.w,
                q.x,
                q.y,
                q.z);

            byte[] payloadBytes = System.Text.Encoding.UTF8.GetBytes(payload);
            BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(payloadBytes.Length);
            writer.Write(payloadBytes);
            writer.Flush();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Quaternion TCP send failed: {ex.Message}");
            connected = false;
            stream?.Close();
            client?.Close();
        }
    }

    void SendFrame(byte[] png, byte[] jsonBytes){
        try
        {
            BinaryWriter writer =
                new BinaryWriter(stream);

            writer.Write(frameIndex);
            writer.Write(jsonBytes.Length);
            writer.Write(png.Length);

            writer.Write(jsonBytes);
            writer.Write(png);

            writer.Flush();

            //SendQuaternionPacket(ConvertUnityRotationToBodyFromEci(transform.rotation));
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning(
                $"Connection lost: {ex.Message}"
            );

            connected = false;

            stream?.Close();
            client?.Close();
        }
    }
}