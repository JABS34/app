using System;
using Berneox.Device;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// What still water or a wet street shows: a second camera, under the surface and looking up, draws a small picture that
/// the shaders put upside down over it. It costs as much as another small scene, so it only works on phones with room to
/// spare, and only while the surface is near.
/// </summary>
public sealed class PlanarMirror : MonoBehaviour
{
    private const int Share = 3;
    private const float Reach = 46f, FadeSeconds = 0.8f, Skin = 0.03f;

    private static readonly int PictureId = Shader.PropertyToID("_BerneoxMirror"), PlaceId = Shader.PropertyToID("_BerneoxMirrorAt");

    private Camera eye, under;
    private RenderTexture picture;
    private Func<float> wanted;
    private float shown;

    /// <summary>Where the surface is.</summary>
    public float Height { get; set; }

    /// <summary>Nothing of it is seen: the moment to take it to another surface.</summary>
    public bool IsHidden => shown <= 0f;

    /// <param name="height">Where the surface is.</param>
    /// <param name="wanted">How much of the reflection should be seen now, from 0 to 1.</param>
    public static PlanarMirror Create(Transform parent, float height, Func<float> wanted)
    {
        PlanarMirror mirror = new GameObject("Mirror").AddComponent<PlanarMirror>();
        mirror.transform.SetParent(parent, false);
        mirror.Height = height;
        mirror.wanted = wanted;
        return mirror;
    }

    private void OnEnable() => RenderPipelineManager.beginCameraRendering += Lend;

    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Lend;

    private void OnDestroy()
    {
        PictureLook.ShowMirror(0f);
        Drop();
    }

    // Nobody reads a picture while it is being drawn, not even what is as low as the surface.
    private void Lend(ScriptableRenderContext context, Camera camera)
    {
        if (picture != null) Shader.SetGlobalTexture(PictureId, camera == under ? (Texture)Texture2D.blackTexture : picture);
    }

    // After the camera of the game has taken its place.
    private void LateUpdate()
    {
        float goal = PictureLook.Detail == PictureDetail.Full ? wanted() : 0f;
        shown = Mathf.MoveTowards(shown, goal, Time.deltaTime / FadeSeconds);
        PictureLook.ShowMirror(shown);
        if (shown <= 0f)
        {
            if (under != null && under.enabled) under.enabled = false;
            if (PictureLook.Detail != PictureDetail.Full) Drop();
            return;
        }
        if (eye == null) eye = Camera.main;
        if (eye == null) return;
        if (under == null) Build();
        under.enabled = true;
        Place();
    }

    private void Build()
    {
        under = new GameObject("Mirror Camera").AddComponent<Camera>();
        under.transform.SetParent(transform, false);
        under.CopyFrom(eye);
        under.depth = eye.depth - 1f;
        under.farClipPlane = Reach;
        under.allowDynamicResolution = false;
        picture = new RenderTexture(Mathf.Max(64, Screen.width / Share), Mathf.Max(64, Screen.height / Share), 16) { name = "Mirror", filterMode = FilterMode.Bilinear };
        under.targetTexture = picture;
        UniversalAdditionalCameraData extra = under.GetUniversalAdditionalCameraData();
        extra.renderShadows = false;
        extra.renderPostProcessing = false;
    }

    /// <summary>
    /// The same view from the other side of the surface. A camera cannot be a mirror, so it is turned around itself and
    /// its picture comes out upside down: the shader turns it over when it reads it.
    /// </summary>
    private void Place()
    {
        Shader.SetGlobalVector(PlaceId, new Vector4(0f, Height, 0f, 0f));
        Transform from = eye.transform;
        Vector3 at = from.position, ahead = from.forward, up = from.up;
        at.y = 2f * Height - at.y;
        ahead.y = -ahead.y;
        up.y = -up.y;
        under.transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead, -up));
        under.fieldOfView = eye.fieldOfView;
        under.ResetProjectionMatrix();
        // Nothing that is under the surface gets into the picture.
        Matrix4x4 view = under.worldToCameraMatrix;
        Vector3 point = view.MultiplyPoint(new Vector3(0f, Height + Skin, 0f)), way = view.MultiplyVector(Vector3.up).normalized;
        under.projectionMatrix = under.CalculateObliqueMatrix(new Vector4(way.x, way.y, way.z, -Vector3.Dot(point, way)));
    }

    private void Drop()
    {
        if (under != null) Destroy(under.gameObject);
        under = null;
        if (picture == null) return;
        picture.Release();
        Destroy(picture);
        picture = null;
    }
}
