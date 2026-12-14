using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlaceObject : MonoBehaviour
{
    public GameObject objectToPlace;

    private ARRaycastManager _arRaycastManager;
    private GameObject _spawnedObject;
    private static readonly List<ARRaycastHit> _hits =
        new List<ARRaycastHit>();

    private string _status = "Arahkan kamera ke plane, lalu tap.";

    void Awake()
    {
        _arRaycastManager = GetComponent<ARRaycastManager>();
    }

    void Update()
    {
        // Pastikan Input System baru mendeteksi layar sentuh.
        if (Touchscreen.current == null)
        {
            _status = "Touchscreen tidak terdeteksi.";
            return;
        }

        var touch = Touchscreen.current.primaryTouch;

        // Jalankan hanya saat sentuhan baru dimulai.
        if (!touch.press.wasPressedThisFrame)
            return;

        Vector2 screenPosition = touch.position.ReadValue();

        if (objectToPlace == null)
        {
            _status = "Prefab Cube belum diisi pada Object To Place.";
            return;
        }

        // Cari bidang AR tepat di bawah titik yang ditap.
        bool hitPlane = _arRaycastManager.Raycast(
            screenPosition,
            _hits,
            TrackableType.PlaneWithinPolygon
        );

        if (!hitPlane)
        {
            _status = "Tap terbaca, tetapi tidak mengenai plane. Tap di dalam area plane.";
            return;
        }

        Pose hitPose = _hits[0].pose;

        // Cube bawaan Unity memiliki tinggi dasar 1 unit.
        // Scale Y prefab menentukan tinggi akhirnya.
        float halfHeight = objectToPlace.transform.localScale.y * 0.5f;

        // Geser dari titik permukaan ke atas mengikuti arah normal plane.
        // Untuk lantai horizontal, arah ini sama dengan arah atas.
        Vector3 placementPosition =
            hitPose.position + hitPose.up * halfHeight;

        if (_spawnedObject == null)
        {
            _spawnedObject = Instantiate(
                objectToPlace,
                placementPosition,
                hitPose.rotation
            );

            _status = "Cube berhasil diletakkan di atas plane.";
        }
        else
        {
            _spawnedObject.transform.SetPositionAndRotation(
                placementPosition,
                hitPose.rotation
            );

            _status = "Cube dipindahkan ke titik tap.";
        }
    }

    void OnGUI()
    {
        // Gaya teks status tap di bagian atas layar
        GUIStyle statusStyle = new GUIStyle(GUI.skin.label);
        statusStyle.fontSize = 28;
        statusStyle.wordWrap = true;
        statusStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(20, 20, Screen.width - 40, 140),
            _status,
            statusStyle
        );

        // Latar gelap transparan agar identitas mudah dibaca di atas kamera
        Rect identityRect = new Rect(
            20,
            Screen.height - 100,
            Mathf.Min(430, Screen.width - 40),
            75
        );

        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.Box(identityRect, GUIContent.none);
        GUI.color = previousColor;

        // Teks nama dan NIM di bagian bawah layar
        GUIStyle identityStyle = new GUIStyle(GUI.skin.label);
        identityStyle.fontSize = 26;
        identityStyle.fontStyle = FontStyle.Bold;
        identityStyle.alignment = TextAnchor.MiddleLeft;
        identityStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(
                identityRect.x + 12,
                identityRect.y + 5,
                identityRect.width - 24,
                identityRect.height - 10
            ),
            "Ikhsan Setiawan\nNIM: 42240191",
            identityStyle
        );
    }

}
