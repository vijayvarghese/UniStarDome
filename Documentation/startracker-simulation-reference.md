# StarTracker Simulation Reference

## 1. Catalog placement: RA/Dec to world-space direction

The star catalog is loaded as RA/Dec pairs and converted to a unit direction vector before instantiating each star in the Unity scene.

The current code in [Assets/Starloader.cs](../Assets/Starloader.cs) does this:

```csharp
float ra = raDeg * Mathf.Deg2Rad;
float dec = decDeg * Mathf.Deg2Rad;

Vector3 dir = new Vector3(
    -Mathf.Cos(dec) * Mathf.Sin(ra),
    Mathf.Sin(dec),
    Mathf.Cos(dec) * Mathf.Cos(ra)
);

Vector3 pos = dir * sphereRadius;
```

This is a spherical-to-Cartesian mapping for the celestial sphere. The vector is normalized by construction, so the stars sit on a radius sphere around the origin.

Important: this is not a generic "Unity world" frame; it is a sky frame defined by the catalog. In practice, the camera sees those star directions in the same inertial frame as the star catalog, then the camera attitude is evaluated relative to that sky geometry.

## 2. Camera projection and extracted frame

The camera frame is extracted by rendering a camera to a `RenderTexture`, then reading the pixels as a `Texture2D`.

The visible-star logic is:

```csharp
Vector3 vp = cam.WorldToViewportPoint(star.transform.position);

bool inFrustum = vp.z > 0f
              && vp.x >= 0f && vp.x <= 1f
              && vp.y >= 0f && vp.y <= 1f;
```

This means a star is considered visible only if it lies in front of the camera and within the normalized viewport rectangle.

After that, the pixel position is recovered with:

```csharp
float px = vp.x * width;
float py = (1.0f - vp.y) * height;
```

The Y axis is flipped because Unity viewport coordinates increase upward while image arrays are usually indexed from the top-left corner.

## 3. What is the truth quaternion in this simulation?

The simulator truth is `transform.rotation` on the Unity camera object. This is the camera orientation in Unity space, not automatically in the same convention as the star catalog or the Quest estimator.

The current exporter converts that Unity rotation into an inertial-like basis via a basis permutation:

```csharp
Matrix4x4 P = Matrix4x4.identity;
P.SetColumn(0, new Vector4(0f, 1f, 0f, 0f));
P.SetColumn(1, new Vector4(0f, 0f, 1f, 0f));
P.SetColumn(2, new Vector4(1f, 0f, 0f, 0f));

Matrix4x4 Reci = P * R * P.transpose;
Quaternion qEci = Quaternion.LookRotation(Reci.GetColumn(2), Reci.GetColumn(1));
```

This is a frame conversion step. It is a valid way to express the same physical orientation in a different axis ordering, but it is not a universal astronomy convention. It is only comparable to other data if the same convention is used on both sides.

## 4. Is it comparable to the estimator output?

Yes, but only after the frames are aligned.

Three conditions must match:

1. Same attitude convention (body-to-world vs world-to-body)
2. Same handedness (right-handed vs left-handed)
3. Same frame basis (Unity axes vs ECI axes vs camera frame)

If those differ, the quaternion may look wrong even when the attitude is physically correct.

The robust comparison is:

```csharp
Quaternion qErr = Quaternion.Inverse(qTruth) * qEstimated;
qErr.Normalize();
float theta = 2.0f * Mathf.Acos(Mathf.Clamp(Mathf.Abs(qErr.w), -1f, 1f));
float angleDeg = theta * Mathf.Rad2Deg;
```

This gives the principal rotation angle between the true and estimated orientations.

Equivalent form if you prefer the opposite convention:

```csharp
Quaternion qErr = qEstimated * Quaternion.Inverse(qTruth);
```

The exact order depends on whether you define the quaternion as rotating from body to inertial or inertial to body. The key is to be consistent across both truth and estimate.

## 5. Recommended validation workflow

1. Keep the Unity truth quaternion in the same reference frame as the exported ECI quaternion.
2. Convert the Quest estimate into that same frame before comparison.
3. Compute the attitude error quaternion using `q_err = q_est * q_truth^-1` or the equivalent chosen convention.
4. Convert the quaternion error into an angle error using the principal rotation angle.
5. Log both the raw quaternion and the angular error in degrees.

## 6. TCP quaternion output added

The exporter now sends a dedicated length-delimited quaternion packet in addition to the existing image frame payload.

The packet is JSON formatted and includes:

```json
{"type":2,"frame":3,"quaternion_eci":{"w":...,"x":...,"y":...,"z":...}}
```

This is intended to be easy to parse in the TCP consumer and compare later against the Quest attitude estimate.

## 7. Practical guidance

- The star catalog gives a synthetic truth in inertial sky coordinates.
- The Unity camera transform gives an equivalent truth in the simulation's world axes.
- The star tracker algorithm returns an estimated pose in its own frame.
- Only the matched-frame result is meaningful for error calculation.

If you want to make the comparison truly scientific, define one canonical frame once and convert all data into that frame before evaluating the quaternion error.
