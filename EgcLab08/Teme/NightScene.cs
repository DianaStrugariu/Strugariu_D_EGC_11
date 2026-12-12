// Varianta A: scena de noapte (piateta cu luna, felinare si lanterna)
using System;
using System.Linq;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinare: aprinse / stinse";
    private const string ToggleSpot = "lanterna: pornita / oprita";
    private const int LampCount = 4;       
    private const float LampDelay = 0.5f;  
    private static readonly Vector3 LampColor = new(1.0f, 0.75f, 0.4f);

    private Material _night = null!;

    private readonly Vector3[] _lampPos = new Vector3[LampCount];
    private readonly Tween[] _lampPower = new Tween[LampCount];
    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private readonly bool[] _started = new bool[LampCount];
    private bool _lampsOn;
    private float _switchTime;  

    private readonly Tween _spotPower = Tween.Float(0.0f, 0.0f, 0.5f, Easing.EaseInOut); 
    private bool _spotOn;

    public override string Name => "noapte";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleSpot };

    public override string Status =>
        $"felinare {(_lampsOn ? "aprinse" : "stinse")} | lanterna {(_spotOn ? "pornita" : "oprita")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 4.0f, 9.0f);
        CameraTarget = new Vector3(0.0f, 1.0f, 0.0f);

        input.Bind(ToggleLamps, Keys.L);
        input.Bind(ToggleSpot, Keys.Space);

        _night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uKs", 0.0f, 1.5f, 0.4f)
            .Param("uShininess", 1.0f, 128.0f, 24.0f)
            .Param("uSpotAngle", 5.0f, 60.0f, 20.0f);  
        _night.Uniforms.Set("uAmbient", new Vector3(0.03f, 0.04f, 0.07f));
        _night.Uniforms.Set("uMoonDir", Vector3.Normalize(new Vector3(-0.4f, -1.0f, -0.3f)));
        _night.Uniforms.Set("uMoonColor", new Vector3(0.35f, 0.45f, 0.8f));
        _night.Uniforms.Set("uMoonStrength", 0.8f);
        _night.Uniforms.Set("uLampColor", LampColor);

        Mesh floor = AddMesh(Shapes.Quad(30.0f, 20.0f));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh post = AddMesh(Shapes.Cylinder(0.06f, 2.2f, 12));
        Mesh bulb = AddMesh(Shapes.Sphere(0.12f, 16, 8));

        SceneObject ground = AddObject("podea", floor, _night);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);   
        ground.Tint = new Color4(0.35f, 0.33f, 0.3f, 1.0f);

        AddHouse(cube, new Vector3(-4.0f, 1.0f, -3.0f), new Vector3(3.0f, 2.0f, 2.5f), new Color4(0.7f, 0.5f, 0.4f, 1.0f));
        AddHouse(cube, new Vector3(0.0f, 1.5f, -3.5f), new Vector3(2.5f, 3.0f, 2.0f), new Color4(0.5f, 0.55f, 0.7f, 1.0f));
        AddHouse(cube, new Vector3(4.0f, 0.8f, -3.0f), new Vector3(3.0f, 1.6f, 2.5f), new Color4(0.6f, 0.7f, 0.5f, 1.0f));

        float[] xs = { -4.0f, -1.4f, 1.4f, 4.0f };
        for (int i = 0; i < LampCount; i++)
        {
            SceneObject pole = AddObject("stalp", post, _night);
            pole.Transform.Position = new Vector3(xs[i], 1.1f, 1.0f);
            pole.Tint = new Color4(0.2f, 0.2f, 0.22f, 1.0f);

            _lampPos[i] = new Vector3(xs[i], 2.3f, 1.0f);
            _lampPower[i] = Tween.Float(0.0f, 0.0f, 1.0f, Easing.EaseInOut); 
            _started[i] = true;

            _bulbs[i] = AddObject("bec", bulb);
            _bulbs[i].Transform.Position = _lampPos[i];
            _bulbs[i].ShowNormals = false;

            _night.Uniforms.Set($"uLampPos[{i}]", _lampPos[i]);
        }
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            _switchTime = 0.0f;
            Array.Fill(_started, false);
        }
        _switchTime += dt;

        for (int i = 0; i < LampCount; i++)
        {

            if (!_started[i] && _switchTime >= i * LampDelay)
            {
                _started[i] = true;
                _lampPower[i].GoTo(_lampsOn ? 1.0f : 0.0f, 1.0f);
            }
            _lampPower[i].Update(dt);
            float power = _lampPower[i].Scalar;

            _night.Uniforms.Set($"uLampPower[{i}]", power);

            Vector3 c = LampColor * (0.2f + 0.8f * power);
            _bulbs[i].Tint = new Color4(c.X, c.Y, c.Z, 1.0f);
        }

        if (input.WasPressed(ToggleSpot))
        {
            _spotOn = !_spotOn;
            _spotPower.GoTo(_spotOn ? 1.0f : 0.0f, 0.5f);
        }
        _spotPower.Update(dt);

        _night.Uniforms.Set("uSpotPos", Camera.Position);
        _night.Uniforms.Set("uSpotDir", Vector3.Normalize(Camera.Target - Camera.Position));
        _night.Uniforms.Set("uSpotPower", _spotPower.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Felinare       : {(_lampsOn ? "aprinse" : "stinse")}, intensitati " +
                     string.Join(" ", _lampPower.Select(p => p.Scalar.ToString("0.00")));
        yield return $"Lanterna       : {(_spotOn ? "pornita" : "oprita")}, putere {_spotPower.Scalar:0.00}";
    }

    private void AddHouse(Mesh cube, Vector3 position, Vector3 size, Color4 color)
    {
        SceneObject house = AddObject("casa", cube, _night);
        house.Transform.Position = position;
        house.Transform.Scale = size;
        house.Tint = color;
    }
}