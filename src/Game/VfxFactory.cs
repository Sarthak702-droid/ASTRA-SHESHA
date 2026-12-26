using Godot;

namespace AstraShesha.Game;

/// <summary>
/// Builds natural Divyastra VFX nodes using the project's GDShaders, soft radial glow
/// sprites, GPUParticles3D, additive bursts, and dynamic point-light flashes.
/// </summary>
public static class VfxFactory
{
    private static Shader? _coreShader;
    private static Texture2D? _softGlowTex;

    private static Shader CoreShader =>
        _coreShader ??= GD.Load<Shader>("res://shaders/divyastra_core.gdshader");

    private static Texture2D? SoftGlowTex =>
        _softGlowTex ??= ResourceLoader.Exists("res://assets/textures/soft_glow.png")
            ? GD.Load<Texture2D>("res://assets/textures/soft_glow.png")
            : null;

    public static ShaderMaterial MakeDivyastraMaterial(Color core, Color aura, float energy = 3.2f)
    {
        var mat = new ShaderMaterial { Shader = CoreShader };
        mat.SetShaderParameter("core_color", core);
        mat.SetShaderParameter("aura_color", aura);
        mat.SetShaderParameter("energy_multiplier", energy);
        return mat;
    }

    public static MeshInstance3D CreateAuraOrb(Color color, float radius = 0.42f)
    {
        var orb = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = radius, Height = radius * 2f },
            MaterialOverride = MakeDivyastraMaterial(new Color("#FFF6E5"), color, 3.6f)
        };
        orb.AddChild(new OmniLight3D
        {
            LightColor = color,
            LightEnergy = 2.4f,
            OmniRange = 6.5f
        });
        return orb;
    }

    public static GpuParticles3D CreateBurstParticles(Color color, int amount = 28, float speed = 7.5f, float lifetime = 0.55f)
    {
        var mat = new ParticleProcessMaterial
        {
            Direction = Vector3.Up,
            Spread = 180.0f,
            InitialVelocityMin = speed * 0.4f,
            InitialVelocityMax = speed,
            Gravity = new Vector3(0, -4.5f, 0),
            ScaleMin = 0.14f,
            ScaleMax = 0.34f,
            Color = color
        };
        var meshMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoTexture = SoftGlowTex,
            AlbedoColor = color
        };
        var mesh = new QuadMesh { Size = new Vector2(0.28f, 0.28f), Material = meshMat };
        return new GpuParticles3D
        {
            Amount = amount,
            Lifetime = lifetime,
            OneShot = true,
            Explosiveness = 0.95f,
            ProcessMaterial = mat,
            DrawPass1 = mesh,
            Emitting = true
        };
    }

    public static GpuParticles3D CreateAmbientPetals(Color color, int amount = 90)
    {
        var mat = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(14f, 2.2f, 14f),
            Direction = new Vector3(0.22f, -0.7f, 0.12f),
            Spread = 42.0f,
            InitialVelocityMin = 0.6f,
            InitialVelocityMax = 1.9f,
            Gravity = new Vector3(0, -0.35f, 0),
            ScaleMin = 0.16f,
            ScaleMax = 0.38f,
            Color = color
        };
        var meshMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoTexture = SoftGlowTex,
            AlbedoColor = color
        };
        var mesh = new QuadMesh { Size = new Vector2(0.32f, 0.32f), Material = meshMat };
        return new GpuParticles3D
        {
            Amount = amount,
            Lifetime = 5.2f,
            ProcessMaterial = mat,
            DrawPass1 = mesh,
            Emitting = true
        };
    }

    public static MeshInstance3D CreateShockwaveRing(Color color, float innerR = 0.8f, float outerR = 1.15f)
    {
        return new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = innerR, OuterRadius = outerR, Rings = 28, RingSegments = 8 },
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(color.R, color.G, color.B, 0.88f)
            }
        };
    }

    public static void ApplyToonMaterialRecursive(Node node)
    {
        if (node is MeshInstance3D mi && mi.Mesh is not null)
        {
            int surfCount = mi.Mesh.GetSurfaceCount();
            for (int s = 0; s < surfCount; s++)
            {
                if (mi.GetActiveMaterial(s) is StandardMaterial3D sm)
                {
                    sm.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon;
                    sm.SpecularMode = BaseMaterial3D.SpecularModeEnum.Toon;
                }
            }
        }
        foreach (Node child in node.GetChildren())
            ApplyToonMaterialRecursive(child);
    }
}
