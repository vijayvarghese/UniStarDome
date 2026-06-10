using UnityEngine;
using System.IO;
using System.Globalization;

public class StarCatalogLoader : MonoBehaviour
{
    public TextAsset starCSV;
    public GameObject starPrefab;
    public float sphereRadius = 10000f;

    void Start()
    {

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
                Mathf.Cos(dec) * Mathf.Sin(ra),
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

}
    }
}

