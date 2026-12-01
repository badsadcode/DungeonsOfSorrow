using System.Collections.Generic;
using System.Linq;
using DungeonsOfSorrow.Core;
using DungeonsOfSorrow.Rendering;
using Godot;
using NoorLevel;
using Node = Godot.Node;
using NoorLevel.Export;

namespace DungeonsOfSorrow.World;

/// <summary>
/// NoorLevel Level -> Godot: one MeshInstance3D per (named part, material), so parts like
/// "room:5/vault" stay findable for future art swaps; one concave collision shape for the
/// whole level; torches and lamps as real lights; the exit as a trigger.
///
/// Milestone 0 note: doors, secret doors, lifts and ladders are left out (entities: false),
/// so every doorway is simply open. Keys and doors come with the hub work.
/// </summary>
public static class LevelBuilder
{
    static readonly HashSet<string> NonSolid = new() { "water", "trigger", "glass" };

    public static BuiltLevel Build(Level level)
    {
        var root = new BuiltLevel { Name = "Level", Data = level };
        var geometry = new Node3D { Name = "Geometry" };
        root.AddChild(geometry);

        var collisionFaces = new List<Vector3>();
        var mb = LevelMesh.Build(level, entities: false);
        foreach (var part in mb.Parts.OrderBy(p => p.Key, System.StringComparer.Ordinal))
        {
            foreach (var (material, group) in part.Value)
            {
                if (group.Idx.Count == 0) continue;
                var (mesh, faces) = BuildSurface(group);
                mesh.SurfaceSetMaterial(0, RetroMaterials.ForLevel(material));
                var instance = new MeshInstance3D { Name = SafeName($"{part.Key}|{material}"), Mesh = mesh };
                if (material == "water" || material == "sky")
                    instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                geometry.AddChild(instance);
                if (!NonSolid.Contains(material)) collisionFaces.AddRange(faces);
            }
        }

        var body = new StaticBody3D { Name = "Collision", CollisionLayer = Layers.World, CollisionMask = 0 };
        var shape = new ConcavePolygonShape3D();
        shape.SetFaces(collisionFaces.ToArray());
        body.AddChild(new CollisionShape3D { Shape = shape });
        root.AddChild(body);

        AddEntities(level, root);
        return root;
    }

    static (ArrayMesh, Vector3[]) BuildSurface(MeshGroup g)
    {
        int n = g.VertexCount;
        var verts = new Vector3[n];
        var normals = new Vector3[n];
        var uvs = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            verts[i] = LevelCoords.ToGodot(g.Pos[3 * i], g.Pos[3 * i + 1], g.Pos[3 * i + 2]);
            normals[i] = LevelCoords.NormalToGodot(g.Nrm[3 * i], g.Nrm[3 * i + 1], g.Nrm[3 * i + 2]);
            uvs[i] = new Vector2(g.Uv[2 * i], -g.Uv[2 * i + 1]); // NoorLevel's V runs up the wall, Godot's runs down the image
        }

        // Godot's front faces wind clockwise; NoorLevel's wind counter-clockwise round the normal.
        // Check per triangle instead of trusting a convention, it costs nothing.
        var idx = g.Idx.ToArray();
        var faces = new Vector3[idx.Length];
        for (int t = 0; t < idx.Length; t += 3)
        {
            var a = verts[idx[t]]; var b = verts[idx[t + 1]]; var c = verts[idx[t + 2]];
            if ((b - a).Cross(c - a).Dot(normals[idx[t]]) > 0)
                (idx[t + 1], idx[t + 2]) = (idx[t + 2], idx[t + 1]);
            faces[t] = verts[idx[t]]; faces[t + 1] = verts[idx[t + 1]]; faces[t + 2] = verts[idx[t + 2]];
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = idx;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return (mesh, faces);
    }

    static void AddEntities(Level level, BuiltLevel root)
    {
        var lights = new Node3D { Name = "Lights" };
        root.AddChild(lights);
        int i = 0;
        foreach (var e in level.Entities)
        {
            switch (e.Kind)
            {
                case "player_start":
                    root.PlayerStart = LevelCoords.ToGodot(e.Pos);
                    root.PlayerStartYaw = LevelCoords.AngleToYaw(e.Props.TryGetValue("angle", out var a) ? System.Convert.ToDouble(a) : 0);
                    break;
                case "torch":
                case "light":
                {
                    var torch = new Torch { IsTorch = e.Kind == "torch", Index = i++ };
                    lights.AddChild(torch);
                    torch.Position = LevelCoords.ToGodot(e.Pos);
                    root.Lights.Add(torch.Light);
                    break;
                }
                case "exit" when e.Bounds != null:
                {
                    var (lo, hi) = e.Bounds.Value;
                    var p0 = LevelCoords.ToGodot(lo); var p1 = LevelCoords.ToGodot(hi);
                    var exit = new ExitTrigger();
                    root.AddChild(exit);
                    exit.Setup((p0 + p1) / 2, (p1 - p0).Abs());
                    break;
                }
            }
        }
    }

    static string SafeName(string s) => s.Replace(':', '_').Replace('/', '_').Replace('.', '_').Replace('@', '_');
}
