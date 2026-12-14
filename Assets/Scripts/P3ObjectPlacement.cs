// FILE: P3ObjectPlacement.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARRaycastManager))]
public class P3ObjectPlacement : MonoBehaviour
{
    [Header("Pengaturan Kubus Virtual")]
    public GameObject cubePrefab;
    public Vector3 cubeScale = new Vector3(0.1f, 0.1f, 0.1f);

    [Header("Pengaturan Cylinder Oklusi (Depth Mask)")]
    public GameObject occlusionCylinder;
    public Vector3 cylinderScale = new Vector3(0.12f, 0.2f, 0.12f);
    public Material depthMaskMaterial;

    private ARRaycastManager _raycastManager;
    private GameObject _spawnedCube;
    private Renderer _cylinderRenderer;
    private Material _previewMaterial;

    private bool _placeCylinderMode = false;
    private bool _showCylinderPreview = false;
    private bool _cylinderPlaced = false;
    private string _status = "Mode Cube: arahkan ke lantai lalu tap untuk taruh Cube (0,1 m).";

    private static readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    // Area UI bawah agar ketukan pada tombol tidak ikut menggeser objek AR
    private const float UiBottomGuardHeight = 260f;

    void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();

        if (occlusionCylinder != null)
        {
            occlusionCylinder.transform.localScale = cylinderScale;
            _cylinderRenderer = occlusionCylinder.GetComponent<Renderer>();

            if (_cylinderRenderer != null && depthMaskMaterial != null)
            {
                _cylinderRenderer.sharedMaterial = depthMaskMaterial;
            }

            // Buat material penanda dari material bawaan Cube agar aman di Android build
            if (cubePrefab != null)
            {
                var cubeRenderer = cubePrefab.GetComponent<Renderer>();
                if (cubeRenderer != null && cubeRenderer.sharedMaterial != null)
                {
                    _previewMaterial = new Material(cubeRenderer.sharedMaterial);
                    _previewMaterial.color = new Color(0.2f, 0.75f, 1.0f, 1.0f);
                }
            }

            // Sembunyikan sampai ditaruh pengguna di Mode Cylinder
            occlusionCylinder.SetActive(false);
        }
    }

    void Update()
    {
        if (Touchscreen.current == null)
            return;

        var touch = Touchscreen.current.primaryTouch;
        if (!touch.press.wasPressedThisFrame)
            return;

        Vector2 screenPosition = touch.position.ReadValue();

        // Abaikan sentuhan di area tombol bawah layar
        if (screenPosition.y <= UiBottomGuardHeight)
            return;

        if (!_raycastManager.Raycast(screenPosition, _hits, TrackableType.PlaneWithinPolygon))
        {
            _status = "Tap belum mengenai lantai (plane). Arahkan kamera ke lantai dulu.";
            return;
        }

        Pose hitPose = _hits[0].pose;

        if (!_placeCylinderMode)
        {
            PlaceOrMoveCube(hitPose);
        }
        else
        {
            PlaceOrMoveCylinder(hitPose);
        }
    }

    private void PlaceOrMoveCube(Pose hitPose)
    {
        if (cubePrefab == null)
        {
            _status = "Cube Prefab belum diisi di Inspector.";
            return;
        }

        Vector3 pos = hitPose.position + hitPose.up * (cubeScale.y * 0.5f);

        if (_spawnedCube == null)
        {
            _spawnedCube = Instantiate(cubePrefab, pos, hitPose.rotation);
            _spawnedCube.transform.localScale = cubeScale;
            _status = "Cube (0,1 m) diletakkan di lantai.";
        }
        else
        {
            _spawnedCube.transform.SetPositionAndRotation(pos, hitPose.rotation);
            _spawnedCube.transform.localScale = cubeScale;
            _status = "Cube dipindahkan ke titik tap.";
        }
    }

    private void PlaceOrMoveCylinder(Pose hitPose)
    {
        if (occlusionCylinder == null)
        {
            _status = "Occlusion Cylinder belum diisi di Inspector.";
            return;
        }

        // Tinggi asli Cylinder Unity adalah 2 unit, jadi setengah tingginya = localScale.y
        Vector3 pos = hitPose.position + hitPose.up * cylinderScale.y;
        occlusionCylinder.SetActive(true);
        occlusionCylinder.transform.localScale = cylinderScale;
        occlusionCylinder.transform.SetPositionAndRotation(pos, Quaternion.identity);
        _cylinderPlaced = true;

        ApplyCylinderVisual();
        _status = _showCylinderPreview
            ? "Cylinder diletakkan (Penanda ON). Matikan penanda untuk uji oklusi."
            : "Cylinder DepthMask diletakkan (tak kasat mata). Geser sudut pandang/Cube ke belakangnya.";
    }

    private void ApplyCylinderVisual()
    {
        if (_cylinderRenderer == null)
            return;

        if (_showCylinderPreview && _previewMaterial != null)
        {
            _cylinderRenderer.sharedMaterial = _previewMaterial;
        }
        else if (depthMaskMaterial != null)
        {
            _cylinderRenderer.sharedMaterial = depthMaskMaterial;
        }
    }

    void OnGUI()
    {
        // Status di bagian atas layar
        GUIStyle statusStyle = new GUIStyle(GUI.skin.label);
        statusStyle.fontSize = 26;
        statusStyle.wordWrap = true;
        statusStyle.normal.textColor = Color.white;

        Rect statusBg = new Rect(16, 40, Screen.width - 32, 95);
        Color prevColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.Box(statusBg, GUIContent.none);
        GUI.color = prevColor;
        GUI.Label(new Rect(28, 48, Screen.width - 56, 80), _status, statusStyle);

        // Identitas Nama & NIM di atas tombol bawah
        Rect identityRect = new Rect(16, Screen.height - 245, Mathf.Min(460, Screen.width - 32), 75);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.Box(identityRect, GUIContent.none);
        GUI.color = prevColor;

        GUIStyle identityStyle = new GUIStyle(GUI.skin.label);
        identityStyle.fontSize = 24;
        identityStyle.fontStyle = FontStyle.Bold;
        identityStyle.alignment = TextAnchor.MiddleLeft;
        identityStyle.normal.textColor = Color.white;
        GUI.Label(
            new Rect(identityRect.x + 12, identityRect.y + 4, identityRect.width - 24, identityRect.height - 8),
            "Ikhsan Setiawan\nNIM: 42240191",
            identityStyle
        );

        // Tombol kontrol di bagian bawah layar
        GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = 24;
        btnStyle.fontStyle = FontStyle.Bold;

        float padding = 16f;
        float btnWidth = (Screen.width - padding * 3f) * 0.5f;
        float btnHeight = 110f;
        float btnY = Screen.height - btnHeight - 40f;

        string modeLabel = _placeCylinderMode ? "Mode: CYLINDER\n(Tap = Pindah Tiang)" : "Mode: CUBE\n(Tap = Pindah Kubus)";
        if (GUI.Button(new Rect(padding, btnY, btnWidth, btnHeight), modeLabel, btnStyle))
        {
            _placeCylinderMode = !_placeCylinderMode;
            _status = _placeCylinderMode
                ? "Mode Cylinder: tap lantai untuk menaruh Cylinder DepthMask."
                : "Mode Cube: tap lantai untuk menaruh/memindahkan Cube (0,1 m).";
        }

        string previewLabel = _showCylinderPreview ? "Lihat Cylinder: ON\n(Warna Biru)" : "Lihat Cylinder: OFF\n(DepthMask Aktif)";
        if (GUI.Button(new Rect(padding * 2f + btnWidth, btnY, btnWidth, btnHeight), previewLabel, btnStyle))
        {
            _showCylinderPreview = !_showCylinderPreview;
            ApplyCylinderVisual();
            if (!_cylinderPlaced)
            {
                _status = "Cylinder belum ditaruh. Pilih Mode Cylinder lalu tap lantai dulu.";
            }
            else
            {
                _status = _showCylinderPreview
                    ? "Penanda Cylinder ON (terlihat biru untuk cek posisi)."
                    : "Penanda Cylinder OFF (DepthMask aktif, tak kasat mata).";
            }
        }
    }
}
