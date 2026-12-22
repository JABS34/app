using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using UnityEngine.UI;

namespace UnityEngine
{
    /// <summary>Writes what the player would see: the interface as HTML and the 3D scene as data for Blender.</summary>
    public static class Export
    {
        private static readonly Dictionary<Texture2D, string> Saved = new Dictionary<Texture2D, string>();

        public static void Frame(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            StringBuilder html = new StringBuilder();
            string font(string w) => new Uri(Path.Combine(SceneFile.Assets, "Resources/BERNEOX/Fonts/" + w + ".ttf")).AbsoluteUri;
            html.Append("<!DOCTYPE html><meta charset=utf-8><style>@font-face{font-family:B;font-weight:400;src:url(").Append(font("BarlowSemiCondensed-Regular"))
                .Append(")}@font-face{font-family:B;font-weight:600;src:url(").Append(font("BarlowSemiCondensed-SemiBold")).Append(")}@font-face{font-family:B;font-weight:900;src:url(").Append(font("LondrinaSolid-Black"))
                .Append(")}html,body{margin:0;background:#140f0b}#screen{position:relative;overflow:hidden;width:").Append(Screen.width).Append("px;height:").Append(Screen.height)
                .Append("px;background-size:100% 100%}#screen div{position:absolute;box-sizing:border-box}.t{display:flex;font-family:B;line-height:1.2}</style><div id=screen data-frame=").Append(name).Append('>');
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>().OrderBy(c => c.sortingOrder))
            {
                RectTransform root = (RectTransform)canvas.transform;
                Vector2 size = root.Size;
                html.Append("<div style=\"left:0;bottom:0;transform-origin:0 100%;transform:scale(").Append(F(root.CanvasFactor)).Append(");width:").Append(F(size.x)).Append("px;height:").Append(F(size.y)).Append("px\">");
                foreach (Transform child in root.children) Element(html, (RectTransform)child, folder);
                html.Append("</div>");
            }
            File.WriteAllText(Path.Combine(folder, name + ".html"), html.Append("</div>").ToString());
            Scene(Path.Combine(folder, name + ".json"));
        }

        private static void Element(StringBuilder html, RectTransform at, string folder)
        {
            if (!at.gameObject.selfActive) return;
            Rect r = at.InParent;
            StringBuilder style = new StringBuilder($"left:{F(r.x)}px;bottom:{F(r.y)}px;width:{F(Math.Max(0f, r.width))}px;height:{F(Math.Max(0f, r.height))}px;");
            float turn = at.localRotation.eulerAngles.z, scale = at.localScale.x;
            if (Math.Abs(turn) > 0.01f || Math.Abs(scale - 1f) > 0.001f) style.Append($"transform-origin:{F(at.pivot.x * 100f)}% {F(100f - at.pivot.y * 100f)}%;transform:rotate({F(-turn)}deg) scale({F(scale)});");
            if (at.TryGetComponent(out CanvasGroup group)) style.Append($"opacity:{F(group.alpha)};");
            if (at.TryGetComponent(out RectMask2D _)) style.Append("overflow:hidden;");
            // The only mask of the game is a circle.
            bool hidden = at.TryGetComponent(out Mask mask) && !mask.showMaskGraphic;
            if (mask is object) style.Append("overflow:hidden;border-radius:50%;");
            string content = string.Empty, kind = string.Empty;
            if (at.TryGetComponent(out Graphic graphic) && graphic.enabled && !hidden)
            {
                Color tint = graphic.color;
                Selectable owner = at.GetComponentInParent<Selectable>();
                if (owner is object && ReferenceEquals(owner.targetGraphic, graphic) && !owner.IsInteractable() && owner.transition == Selectable.Transition.ColorTint)
                {
                    Color off = owner.colors.disabledColor;
                    tint = new Color(tint.r * off.r, tint.g * off.g, tint.b * off.b, tint.a * off.a);
                }
                if (graphic is Image image) Picture(style, image, tint, folder);
                else if (graphic is RawImage raw) style.Append($"background:url({Save((Texture2D)raw.texture, folder)}) center/100% 100% no-repeat;");
                else if (graphic is Text text) { kind = " class=t"; content = Words(style, text, tint); }
                else content = Shape(graphic, at.rect, tint);
            }
            string touch = at.TryGetComponent(out Button button) && button.IsInteractable() ? " data-touch=1" : string.Empty;
            html.Append($"<div{kind}{touch} title=\"{Escape(at.name)}\" style=\"{style}\">{content}");
            foreach (Transform child in at.children) if (child is RectTransform next) Element(html, next, folder);
            html.Append("</div>");
        }

        private static void Picture(StringBuilder style, Image image, Color tint, string folder)
        {
            // Tinting a picture by blending ignores the alpha, so opacity carries it.
            if (tint.a <= 0f) return;
            if (image.sprite is null) { style.Append($"background-color:{Css(tint)};"); return; }
            string file = Save(image.sprite.texture, folder);
            if (image.type == Image.Type.Sliced && image.sprite.border > 0f)
            {
                float border = image.sprite.border;
                style.Append($"background-color:{Css(tint)};-webkit-mask-box-image:url({file}) {F(border)} fill / {F(border / image.pixelsPerUnitMultiplier)}px stretch;");
                return;
            }
            string size = image.preserveAspect ? "contain" : "100% 100%", mask = $"url({file}) center/{size} no-repeat";
            if (image.type == Image.Type.Filled)
            {
                if (image.fillMethod == Image.FillMethod.Radial360) mask += $",conic-gradient(#000 {F(image.fillAmount * 360f)}deg,transparent 0);-webkit-mask-composite:source-in;mask-composite:intersect";
                else throw new NotSupportedException("Fill " + image.fillMethod);
            }
            style.Append($"background:url({file}) center/{size} no-repeat {Css(new Color(tint.r, tint.g, tint.b))};{(tint.a < 1f ? $"opacity:{F(tint.a)};" : string.Empty)}background-blend-mode:multiply;-webkit-mask:{mask};");
        }

        private static string Words(StringBuilder style, Text text, Color tint)
        {
            int column = (int)text.alignment % 3, row = (int)text.alignment / 3;
            string[] flex = { "flex-start", "center", "flex-end" }, align = { "left", "center", "right" };
            style.Append($"font-size:{text.fontSize}px;font-weight:{(text.font && text.font.name.EndsWith("SemiBold") ? 600 : text.font && text.font.name.EndsWith("Black") ? 900 : 400)};color:{Css(tint)};justify-content:{flex[column]};align-items:{flex[row]};text-align:{align[column]};");
            style.Append(text.horizontalOverflow == HorizontalWrapMode.Overflow ? "white-space:pre;" : "white-space:pre-wrap;");
            if (text.TryGetComponent(out Outline outline))
            {
                float d = outline.effectDistance.x;
                string c = Css(outline.effectColor);
                style.Append($"text-shadow:{F(d)}px {F(d)}px {c},-{F(d)}px {F(d)}px {c},{F(d)}px -{F(d)}px {c},-{F(d)}px -{F(d)}px {c};");
            }
            return "<span>" + Escape(text.text) + "</span>";
        }

        private static string Shape(Graphic graphic, Rect area, Color tint)
        {
            VertexHelper mesh = graphic.Draw();
            StringBuilder svg = new StringBuilder($"<svg width=100% height=100% viewBox=\"{F(area.xMin)} {F(-area.yMax)} {F(area.width)} {F(area.height)}\" style=\"position:absolute;overflow:visible\"><path fill=\"{Css(tint)}\" stroke=\"{Css(tint)}\" stroke-width=.3 d=\"");
            for (int i = 0; i < mesh.Indices.Count; i += 3)
                for (int k = 0; k < 3; k++) { Vector3 p = mesh.Verts[mesh.Indices[i + k]].position; svg.Append(k == 0 ? "M" : "L").Append(F(p.x)).Append(' ').Append(F(-p.y)).Append(k == 2 ? "Z" : ""); }
            return svg.Append("\"/></svg>").ToString();
        }

        private static string Save(Texture2D texture, string folder)
        {
            if (texture.path != null) return new Uri(texture.path).AbsoluteUri;
            if (Saved.TryGetValue(texture, out string file) && File.Exists(Path.Combine(folder, file))) return file;
            file = "sprite_" + texture.name.Replace(" ", "_") + ".png";
            byte[] raw = new byte[(texture.width * 4 + 1) * texture.height];
            for (int y = 0, i = 0; y < texture.height; y++)
            {
                raw[i++] = 0;
                for (int x = 0; x < texture.width; x++) { Color32 c = texture.pixels[(texture.height - 1 - y) * texture.width + x]; raw[i++] = c.r; raw[i++] = c.g; raw[i++] = c.b; raw[i++] = c.a; }
            }
            using FileStream stream = File.Create(Path.Combine(folder, file));
            stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            byte[] header = new byte[13];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header, texture.width);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), texture.height);
            header[8] = 8; header[9] = 6;
            Chunk(stream, "IHDR", header);
            using MemoryStream packed = new MemoryStream();
            using (ZLibStream zip = new ZLibStream(packed, CompressionLevel.Fastest, true)) zip.Write(raw);
            Chunk(stream, "IDAT", packed.ToArray());
            Chunk(stream, "IEND", new byte[0]);
            return Saved[texture] = file;
        }
        private static void Chunk(Stream stream, string type, byte[] data)
        {
            byte[] body = Encoding.ASCII.GetBytes(type).Concat(data).ToArray(), number = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            stream.Write(number);
            stream.Write(body);
            uint crc = 0xffffffff;
            foreach (byte b in body) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
            stream.Write(number);
        }

        // ---- 3D -----------------------------------------------------------------------------

        private static void Scene(string path)
        {
            Camera camera = Camera.main;
            List<object> meshes = new List<object>(), models = new List<object>(), lights = new List<object>();
            Dictionary<Mesh, string> shapes = new Dictionary<Mesh, string>();
            Dictionary<string, object> shapeData = new Dictionary<string, object>();
            foreach (GameObject o in World.Objects)
            {
                if (!o.activeInHierarchy) continue;
                if (o.TryGetComponent(out Light light) && light.enabled)
                    lights.Add(new { type = light.type.ToString(), color = C(light.color), light.intensity, light.range, position = V(light.transform.position), forward = V(light.transform.forward) });
                if (!o.TryGetComponent(out Renderer renderer) || !renderer.enabled) continue;
                Material m = renderer.sharedMaterial;
                object material = m is null ? null : new { onlyShadow = renderer.shadowCastingMode == Rendering.ShadowCastingMode.ShadowsOnly, m.name, color = C(m.color), emission = C(m.emission), m.texture, m.tiling, flash = C(renderer.block?.GetValueOrDefault("_Flash") ?? Color.clear) };
                if (renderer.model != null)
                {
                    Transform grip = o.transform.parent;
                    Animation body = o.GetComponent<Animation>();
                    models.Add(new
                    {
                        renderer.model, matrix = M(o.transform), material,
                        clip = body is null ? null : body.Gesture ?? body.Main, time = body is null ? 0f : body.Gesture != null ? body.GestureTime : body.MainTime,
                        legless = o.transform.Find("ShinR") is Transform shin && shin.localScale.x < 0.01f,
                        heldBy = grip is object && grip.name == "Grip" ? M(grip.parent) : null
                    });
                    continue;
                }
                Mesh shape = o.GetComponent<MeshFilter>()?.sharedMesh;
                if (!shape) continue;
                string key = shape.kind?.ToString();
                if (key == null && !shapes.TryGetValue(shape, out key))
                {
                    shapes[shape] = key = "mesh" + shapes.Count;
                    shapeData[key] = new
                    {
                        vertices = shape.vertices.Select(V).ToArray(), shape.triangles, colors = shape.colors?.Select(C).ToArray(), forms = shape.forms?.Select(V).ToArray(),
                        parts = shape.parts?.Select(p => new { p.mesh.model, matrix = p.transform.Rows }).ToArray()
                    };
                }
                meshes.Add(new { o.name, shape = key, matrix = M(o.transform), material });
            }
            Material floor = Object.FindObjectsByType<MeshRenderer>().Select(r => r.sharedMaterial).FirstOrDefault(m => m && m.values.TryGetValue("_MapTex", out object map) && map is Texture2D);
            object data = new
            {
                width = Screen.width, height = Screen.height,
                camera = camera is null ? null : new { camera.fieldOfView, position = V(camera.transform.position), forward = V(camera.transform.forward), up = V(camera.transform.up), background = C(camera.backgroundColor) },
                fog = new { on = RenderSettings.fog, color = C(RenderSettings.fogColor), start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance },
                ambient = RenderSettings.ambientMode == Rendering.AmbientMode.Trilight ? new[] { C(RenderSettings.ambientLight), C(RenderSettings.ambientEquatorColor), C(RenderSettings.ambientGroundColor) } : new[] { C(RenderSettings.ambientLight), C(RenderSettings.ambientLight), C(RenderSettings.ambientLight) },
                shapes = shapeData, meshes, models, lights,
                globals = Shader.Globals.ToDictionary(g => g.Key, g => new[] { g.Value.x, g.Value.y, g.Value.z, g.Value.w }),
                sky = camera is object && camera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox ? Values(RenderSettings.skybox) : null,
                ground = floor is null ? null : new { map = Save((Texture2D)floor.values["_MapTex"], Path.GetDirectoryName(path)), values = Values(floor) }
            };
            File.WriteAllText(path, JsonSerializer.Serialize(data));
        }
        private static Dictionary<string, object> Values(Material m) => m.values.Where(v => !(v.Value is Texture)).ToDictionary(v => v.Key, v => v.Value is Color c ? C(c) : v.Value);
        private static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] C(Color c) => new[] { c.r, c.g, c.b, c.a };
        private static float[] M(Transform t) { var m = t.Matrix; return new[] { m.M11, m.M21, m.M31, m.M41, m.M12, m.M22, m.M32, m.M42, m.M13, m.M23, m.M33, m.M43 }; }
        private static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        private static string Css(Color c) => $"rgba({(int)(Mathf.Clamp01(c.r) * 255f + 0.5f)},{(int)(Mathf.Clamp01(c.g) * 255f + 0.5f)},{(int)(Mathf.Clamp01(c.b) * 255f + 0.5f)},{F(Mathf.Clamp01(c.a))})";
        private static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace("\"", "&quot;");
    }
}
