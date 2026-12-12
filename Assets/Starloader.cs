using UnityEngine;
using System.IO;
using System.Globalization;

public class StarCatalogLoader : MonoBehaviour
{
    public TextAsset starCSV;
    public GameObject starPrefab;
    public float sphereRadius = 10000f;
    private Camera starTrackerCam;

//     void Start()
//     {
// starTrackerCam = GameObject.Find("StarTrackerCam").GetComponent<Camera>();
//         LoadStars();


//     }


    void Start()
{
    starTrackerCam = GameObject.Find("StarTrackerCam")
        .GetComponent<Camera>();

Debug.Log($"[CAMERA DEBUG] Pos: {starTrackerCam.transform.position} | Rot(Quat): {starTrackerCam.transform.rotation} | Rot(Euler): {starTrackerCam.transform.rotation.eulerAngles} | Fwd: {starTrackerCam.transform.forward} | Right: {starTrackerCam.transform.right} | Up: {starTrackerCam.transform.up}");
    
    LoadStars();
}

    void LoadStars()
    {
        string[] lines = starCSV.text.Split('\n');

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] fields = line.Split(',');

            string id = fields[0];
            float raDeg = float.Parse(fields[1], CultureInfo.InvariantCulture);
            float decDeg = float.Parse(fields[2], CultureInfo.InvariantCulture);
            float mag = float.Parse(fields[3], CultureInfo.InvariantCulture);

            float ra = raDeg * Mathf.Deg2Rad;
            float dec = decDeg * Mathf.Deg2Rad;

            Vector3 dir = new Vector3(
                -Mathf.Cos(dec) * Mathf.Sin(ra),
                Mathf.Sin(dec),
                Mathf.Cos(dec) * Mathf.Cos(ra)
            );

            Vector3 pos = dir * sphereRadius;

            GameObject star = Instantiate(starPrefab, pos, Quaternion.identity, transform);
            StarMetadata meta = star.AddComponent<StarMetadata>();
            meta.starId = id;
            meta.raDeg = raDeg;
            meta.decDeg = decDeg;
                    float baseSize = 52.25f;   // start here
            float intensity = Mathf.Exp(-0.4f * mag);
            star.transform.localScale = Vector3.one * baseSize * intensity;
 //Vector3 worldDir = star.transform.position.normalized;
 //Vector3 camDir = starTrackerCam.transform.InverseTransformDirection(worldDir).normalized;
 //Debug.Log(
 //    $"HIP NEW {id} | RA={raDeg:F6} Dec={decDeg:F6} | " +
 //    $"CamDir=({camDir.x:F6}, {camDir.y:F6}, {camDir.z:F6})" +
 //    $"WorldDir=({worldDir.x:F6}, {worldDir.y:F6}, {worldDir.z:F6})"
 //);

// Vector3 worldDir =
//     star.transform.position.normalized;

// Vector3 camDir =
//     starTrackerCam.transform
//     .InverseTransformDirection(worldDir).normalized;

// Debug.Log(
//     $"HIP {id} | RA={raDeg} | Dec={decDeg} | " +
//     $"WorldDir={worldDir} | CamDir={camDir}"
//);



// Direction produced directly from RA/Dec conversion
Vector3 catalogueUnityDir = dir.normalized;

// Actual direction from camera position towards the star
Vector3 worldDir =
    (star.transform.position - starTrackerCam.transform.position)
    .normalized;

// Convert world direction into camera-local coordinates
Vector3 camDir =
    starTrackerCam.transform
    .InverseTransformDirection(worldDir)
    .normalized;

// Print all coordinate transformations
Debug.Log(
    $"\n========== STAR DEBUG ==========\n" +
    $"HIP ID: {id}\n" +
    $"RA: {raDeg:F6} | Dec: {decDeg:F6}\n\n" +

    $"1. RA/Dec -> Unity direction:\n" +
    $"({catalogueUnityDir.x:F6}, " +
    $"{catalogueUnityDir.y:F6}, " +
    $"{catalogueUnityDir.z:F6})\n\n" +

    $"2. Unity World direction:\n" +
    $"({worldDir.x:F6}, " +
    $"{worldDir.y:F6}, " +
    $"{worldDir.z:F6})\n\n" +

    $"3. Camera Local direction:\n" +
    $"({camDir.x:F6}, " +
    $"{camDir.y:F6}, " +
    $"{camDir.z:F6})\n" +

    $"================================"
);


        }
    }
}

