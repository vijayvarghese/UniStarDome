using UnityEngine;
using System.Collections;

public class StarTruthLogger : MonoBehaviour
{
    [Header("Camera used for star tracking")]
    public Camera starCamera;

    [Header("Image resolution (must match RenderTexture & OpenCV)")]
    public int imageWidth = 1024;
    public int imageHeight = 1024;

    void Start()
    {
        // Wait until stars are spawned by StarCatalogLoader
        StartCoroutine(LogAfterSpawn());
    }

    IEnumerator LogAfterSpawn()
    {
        // Wait one frame to ensure all stars are instantiated
        yield return null;

        Debug.Log("[STAR_TRUTH] Logging star truth AFTER spawn");

        foreach (Transform child in transform)
        {
            StarMetadata meta = child.GetComponent<StarMetadata>();
            if (meta == null)
                continue;

            /* =====================================================
             * 1. Project star into camera VIEWPORT space
             *    (this defines actual sensor visibility)
             * ===================================================== */
            Vector3 viewport = starCamera.WorldToViewportPoint(child.position);

            // Reject stars that are not visible to the sensor
            if (viewport.z <= 0 ||
                viewport.x < 0.0 || viewport.x > 1.0 ||
                viewport.y < 0.0 || viewport.y > 1.0)
            {
                continue;
            }

            /* =====================================================
             * 2. Convert viewport → Unity pixel coordinates
             * ===================================================== */
            double u_unity = viewport.x * imageWidth;
            double v_unity = viewport.y * imageHeight;

            /* =====================================================
             * 3. Convert Unity pixel → OpenCV pixel
             *    (Y-axis flip)
             * ===================================================== */
            double u_opencv = u_unity;
            double v_opencv = imageHeight - v_unity;

            /* =====================================================
             * 4. Direction truth (for vector-level validation)
             * ===================================================== */
            Vector3 dirUnity =
                (child.position - starCamera.transform.position).normalized;

            Debug.Log(
                $"[STAR_TRUTH] " +
                $"ID={meta.starId} | " +
                $"RA={meta.raDeg:F6} deg Dec={meta.decDeg:F6} deg | " +
                $"DirUnity=({dirUnity.x:F6},{dirUnity.y:F6},{dirUnity.z:F6}) | " +
                $"PixelOpenCV=({u_opencv:F2},{v_opencv:F2})"
            );
        }
    }
}

