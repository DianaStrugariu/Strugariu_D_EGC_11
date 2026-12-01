// Varianta C: planeta
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 7, varianta C: o planeta desenata complet de fragment shader (planet.frag) pe o sfera.
/// C# calculeaza doar valori si le trimite ca uniforme:
///   uSeed (vec3, Tween)        - "samanta" zgomotului: Enter o duce lin spre o valoare aleatoare (planeta noua);
///   uCloudAmount (float, Tween)- Space ascunde / arata norii, lin;
///   uSeaLevel, uIceLatitude, uNoiseScale, uCloudSpeed (float) si uOctaves (int) - parametri reglabili cu sagetile.
/// </summary>
public sealed class PlanetScene : Scene
{
    private const string NewPlanet = "planeta: planeta noua";
    private const string ToggleClouds = "planeta: nori pornit / oprit";

    private Material _planet = null!;
    private Tween _seed = null!;
    private Tween _clouds = null!;
    private bool _cloudsOn = true;
    private int _generation = 1;
    private readonly Random _random = new(2026);

    public override string Name => "planeta";

    public override IEnumerable<string> ActionNames => new[] { NewPlanet, ToggleClouds };

    public override string Status => $"planeta #{_generation}, nori: {(_cloudsOn ? "da" : "nu")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 0.8f, 6.0f);
        CameraTarget = Vector3.Zero;

        input.Bind(NewPlanet, Keys.Enter);
        input.Bind(ToggleClouds, Keys.Space);

        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.0f, 96, 48));

        // Parametrii reglabili (nume, minim, maxim, valoare initiala).
        _planet = AddMaterial("planeta", "procedural.vert", "planet.frag")
            .Param("uSeaLevel", 0.30f, 0.70f, 0.48f)
            .Param("uIceLatitude", 0.50f, 1.00f, 0.85f)
            .Param("uNoiseScale", 1.0f, 6.0f, 2.5f)
            .Param("uCloudSpeed", 0.0f, 0.5f, 0.05f)
            .Param("uOctaves", 1, 6, 5);

        var seed0 = new Vector3(1.7f, -3.2f, 4.6f);
        _seed = new Tween(seed0, seed0, 2.5f, Easing.EaseInOut);
        _clouds = Tween.Float(1.0f, 1.0f, 1.0f, Easing.EaseInOut);
        _planet.Uniforms.Set("uSeed", seed0);
        _planet.Uniforms.Set("uCloudAmount", 1.0f);

        SceneObject planet = AddObject("planeta", sphere, _planet);
        planet.Transform.Scale = new Vector3(1.8f);
        planet.Transform.Rotation = new Vector3(0.0f, 0.0f, -23.0f);   // axa inclinata
        planet.Spin = new Vector3(0.0f, 12.0f, 0.0f);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Enter: o planeta noua = samanta trece lin spre o valoare aleatoare.
        if (input.WasPressed(NewPlanet))
        {
            _generation++;
            _seed.GoTo(RandomSeed(), 2.5f);
            ConsolePanel.PrintMessage($"planeta noua: #{_generation}");
        }

        // Space: norii apar / dispar lin.
        if (input.WasPressed(ToggleClouds))
        {
            _cloudsOn = !_cloudsOn;
            _clouds.GoTo(_cloudsOn ? 1.0f : 0.0f, 1.0f);
        }

        _seed.Update(dt);
        _clouds.Update(dt);
        _planet.Uniforms.Set("uSeed", _seed.Value);
        _planet.Uniforms.Set("uCloudAmount", _clouds.Scalar);
    }

    private Vector3 RandomSeed() => new(
        -8.0f + 16.0f * _random.NextSingle(),
        -8.0f + 16.0f * _random.NextSingle(),
        -8.0f + 16.0f * _random.NextSingle());

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        Vector3 s = _seed.Value;
        yield return $"Planeta        : #{_generation}, nori {(_cloudsOn ? "pornit" : "oprit")}";
        yield return $"Samanta (uSeed): ({s.X:0.##}, {s.Y:0.##}, {s.Z:0.##})";
    }
}
